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

        /// <summary>
        /// What a method of a compiled assembly does, as far as its calls and string constants tell:
        /// each method it calls, each delegate target it loads and each string it mentions, in order.
        /// For a static field holding a delegate, name the field: the method it points at is read.
        /// Enough to learn whether an SDK entry point asks for credentials before running it.
        /// </summary>
        public static string Calls(string typeName, string member)
        {
            Type type = Find(typeName);
            if (type == null) return "type not found: " + typeName;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                                       BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var text = new StringBuilder();
            var methods = new List<MethodBase>(type.GetMember(member, flags).OfType<MethodBase>());

            FieldInfo field = type.GetField(member, flags);
            if (field != null && field.IsStatic && field.GetValue(null) is Delegate held)
            {
                foreach (Delegate target in held.GetInvocationList())
                {
                    text.AppendLine($"{typeName}.{member} holds {target.Method.DeclaringType?.FullName}.{target.Method.Name}");
                    methods.Add(target.Method);
                }
            }
            else if (field != null)
            {
                text.AppendLine($"{typeName}.{member} is a field" +
                                (field.IsStatic ? " holding " + (field.GetValue(null) ?? "null") : " of an instance"));
            }

            if (methods.Count == 0 && field == null) return $"no method or field {member} on {typeName}";

            foreach (MethodBase method in methods)
            {
                text.AppendLine($"{method.DeclaringType?.FullName}.{method.Name}:");
                foreach (string line in Instructions(method)) text.AppendLine("  " + line);
            }

            return text.ToString();
        }

        /// <summary><see cref="Calls"/> for several members in one editor start, each given as Namespace.Type.Member.</summary>
        public static string Trace(string[] members)
        {
            var text = new StringBuilder();
            foreach (string member in members)
            {
                int dot = member.LastIndexOf('.');
                text.AppendLine(dot < 0 ? "not Namespace.Type.Member: " + member : Calls(member.Substring(0, dot), member.Substring(dot + 1)));
            }
            return text.ToString();
        }

        private static Dictionary<short, System.Reflection.Emit.OpCode> _opCodes;

        private static IEnumerable<string> Instructions(MethodBase method)
        {
            byte[] code = method.GetMethodBody()?.GetILAsByteArray();
            if (code == null)
            {
                yield return "(no body)";
                yield break;
            }

            if (_opCodes == null)
            {
                _opCodes = typeof(System.Reflection.Emit.OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
                    .Select(f => (System.Reflection.Emit.OpCode)f.GetValue(null))
                    .ToDictionary(op => op.Value);
            }

            Type[] typeArguments = method.DeclaringType != null && method.DeclaringType.IsGenericType
                ? method.DeclaringType.GetGenericArguments()
                : null;
            Type[] methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;

            int position = 0;
            while (position < code.Length)
            {
                short value = code[position++];
                if (value == 0xFE) value = (short)(0xFE00 | code[position++]);
                if (!_opCodes.TryGetValue(value, out System.Reflection.Emit.OpCode op)) yield break;

                int size;
                switch (op.OperandType)
                {
                    case System.Reflection.Emit.OperandType.InlineNone: size = 0; break;
                    case System.Reflection.Emit.OperandType.ShortInlineBrTarget:
                    case System.Reflection.Emit.OperandType.ShortInlineI:
                    case System.Reflection.Emit.OperandType.ShortInlineVar: size = 1; break;
                    case System.Reflection.Emit.OperandType.InlineVar: size = 2; break;
                    case System.Reflection.Emit.OperandType.InlineI8:
                    case System.Reflection.Emit.OperandType.InlineR: size = 8; break;
                    case System.Reflection.Emit.OperandType.InlineSwitch:
                        size = 4 + 4 * BitConverter.ToInt32(code, position);
                        break;
                    default: size = 4; break;
                }

                string line = null;
                try
                {
                    if (op.OperandType == System.Reflection.Emit.OperandType.InlineMethod)
                    {
                        MethodBase called = method.Module.ResolveMethod(BitConverter.ToInt32(code, position), typeArguments, methodArguments);
                        line = (op.Name == "ldftn" || op.Name == "ldvirtftn" ? "delegate to " : "") +
                               called.DeclaringType?.FullName + "." + called.Name;
                    }
                    else if (op.OperandType == System.Reflection.Emit.OperandType.InlineString)
                    {
                        line = "\"" + method.Module.ResolveString(BitConverter.ToInt32(code, position)) + "\"";
                    }
                }
                catch (Exception)
                {
                    line = "(unresolved " + op.Name + ")";
                }

                position += size;
                if (line != null) yield return line;
            }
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
