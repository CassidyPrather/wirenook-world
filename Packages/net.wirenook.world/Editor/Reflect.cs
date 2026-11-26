using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// Describes loaded types to scripts/unity-batch.sh. The VRChat SDK ships as compiled assemblies
    /// with thin documentation, so the reliable answer to "what is this field called" or "can Udon
    /// call this" is to ask the editor:
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.Reflect.Describe VRC.Dynamics.ContactReceiver
    /// </summary>
    public static class Reflect
    {
        /// <summary>Fields, properties, methods and nested types a type declares itself.</summary>
        public static string Describe(string typeName)
        {
            Type type = Find(typeName);
            if (type == null) return "type not found: " + typeName;

            const BindingFlags flags =
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly;
            var text = new StringBuilder();
            string interfaces = string.Join(", ", type.GetInterfaces().Select(Name));
            text.AppendLine(type.FullName + " : " + type.BaseType?.FullName +
                            (interfaces.Length > 0 ? " (" + interfaces + ")" : "") +
                            "  [" + type.Assembly.GetName().Name + "]");

            if (type.IsEnum)
            {
                foreach (string name in Enum.GetNames(type))
                    text.AppendLine("  " + name + " = " + Convert.ToInt64(Enum.Parse(type, name)));
                return text.ToString();
            }

            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (field.Name.Contains("k__BackingField")) continue;
                string access = field.IsPublic ? "public" : "private";
                string serialized = !field.IsStatic && !field.IsNotSerialized &&
                                    (field.IsPublic || field.GetCustomAttribute<SerializeField>() != null)
                    ? " [serialized]"
                    : "";
                text.AppendLine("  field " + access + (field.IsStatic ? " static " : " ") + Name(field.FieldType) + " " +
                                field.Name + serialized);
            }

            foreach (PropertyInfo property in type.GetProperties(flags))
            {
                text.AppendLine("  prop " + Name(property.PropertyType) + " " + property.Name +
                                (property.CanWrite ? " { get; set; }" : " { get; }"));
            }

            foreach (MethodInfo method in type.GetMethods(flags).Where(m => !m.IsSpecialName && (m.IsPublic || m.IsAssembly || m.IsFamily)))
            {
                string parameters = string.Join(", ", method.GetParameters().Select(p => Name(p.ParameterType) + " " + p.Name));
                string access = method.IsPublic ? "public" : method.IsFamily ? "protected" : "internal";
                text.AppendLine("  method " + access + (method.IsStatic ? " static " : " ") +
                                Name(method.ReturnType) + " " + method.Name + "(" + parameters + ")");
            }

            foreach (Type nested in type.GetNestedTypes(flags))
                text.AppendLine("  nested " + (nested.IsEnum ? "enum " : "type ") + nested.FullName);

            return text.ToString();
        }

        /// <summary>Loaded types whose full name contains the given text.</summary>
        public static string Search(string fragment)
        {
            IEnumerable<string> hits = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(SafeTypes)
                .Where(t => t.FullName != null && t.FullName.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(t => !t.FullName.Contains("<"))
                .Select(t => t.FullName + "  [" + t.Assembly.GetName().Name + "]")
                .OrderBy(n => n)
                .Take(200);
            return string.Join("\n", hits);
        }

        /// <summary>
        /// Everything about one subject in a single editor start: every type in the VRChat SDK's
        /// assemblies whose name contains one of the fragments, described, then the Udon nodes
        /// that mention it.
        /// </summary>
        public static string Survey(string[] fragments)
        {
            var text = new StringBuilder();
            foreach (string fragment in fragments)
            {
                IEnumerable<Type> types = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(assembly => assembly.GetName().Name.StartsWith("VRC", StringComparison.Ordinal))
                    .SelectMany(SafeTypes)
                    .Where(t => t.FullName != null && !t.FullName.Contains("<") &&
                                t.FullName.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(t => t.FullName, StringComparer.Ordinal);
                foreach (Type type in types)
                    text.AppendLine(Describe(type.FullName));

                text.AppendLine("Udon nodes containing \"" + fragment + "\":");
                text.AppendLine(Udon(fragment));
                text.AppendLine();
            }

            return text.ToString();
        }

        /// <summary>
        /// A component type's serialized properties with their default values: the names
        /// SerializedObject uses, which are what ends up in the scene file.
        /// </summary>
        public static string Serialized(string typeName)
        {
            Type type = Find(typeName);
            if (type == null) return "type not found: " + typeName;

            var holder = new GameObject("Reflect") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                Component component = holder.AddComponent(type);
                var text = new StringBuilder();
                SerializedProperty property = new SerializedObject(component).GetIterator();
                bool enterChildren = true;
                while (property.NextVisible(enterChildren))
                {
                    enterChildren = property.propertyType == SerializedPropertyType.Generic && property.depth < 1;
                    string value = "";
                    switch (property.propertyType)
                    {
                        case SerializedPropertyType.Boolean: value = property.boolValue.ToString(); break;
                        case SerializedPropertyType.Integer: value = property.intValue.ToString(); break;
                        case SerializedPropertyType.Float: value = property.floatValue.ToString(); break;
                        case SerializedPropertyType.String: value = "\"" + property.stringValue + "\""; break;
                        case SerializedPropertyType.Enum:
                            value = property.enumValueIndex + " of [" + string.Join(", ", property.enumNames) + "]";
                            break;
                        case SerializedPropertyType.Vector3: value = property.vector3Value.ToString(); break;
                    }

                    text.AppendLine(new string(' ', property.depth * 2) + property.propertyPath + " : " +
                                    property.propertyType + " " + value);
                }

                return text.ToString();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(holder);
            }
        }

        /// <summary>The value of a static field or property, for constants the SDK does not document.</summary>
        public static string Static(string typeName, string member)
        {
            Type type = Find(typeName);
            if (type == null) return "type not found: " + typeName;

            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(member, flags);
            if (field != null) return field.GetValue(null)?.ToString();
            PropertyInfo property = type.GetProperty(member, flags);
            return property != null ? property.GetValue(null)?.ToString() : "no static member " + member;
        }

        /// <summary>
        /// What Udon can call: the node definitions whose name contains the given text. A method that
        /// exists in C# but has no node here does not compile in UdonSharp.
        /// </summary>
        public static string Udon(string fragment)
        {
            IEnumerable<string> names = VRC.Udon.Editor.UdonEditorManager.Instance.GetNodeDefinitions()
                .Select(definition => definition.fullName)
                .Where(name => name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(name => name, StringComparer.Ordinal);
            return string.Join("\n", names);
        }

        internal static Type Find(string typeName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(typeName, false))
                .FirstOrDefault(t => t != null);
        }

        private static Type[] SafeTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null).ToArray();
            }
        }

        private static string Name(Type type)
        {
            if (!type.IsGenericType) return type.Name;
            string arguments = string.Join(", ", type.GetGenericArguments().Select(Name));
            return type.Name.Split('`')[0] + "<" + arguments + ">";
        }
    }
}
