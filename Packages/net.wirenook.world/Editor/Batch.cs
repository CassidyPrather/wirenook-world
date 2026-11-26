using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The one method scripts/unity-batch.sh hands to Unity. It finds the static method the script
    /// named, calls it with the script's string arguments, and leaves a result, the messages logged
    /// meanwhile and a status behind for the script to print. The script's header is the contract.
    /// </summary>
    public static class Batch
    {
        public const int Ok = 0;
        public const int Threw = 3;
        public const int LoggedErrors = 4;
        public const int NotFound = 5;

        /// <summary>
        /// Errors that are not ours and not news. Each is recognised by a frame of its stack trace,
        /// listed among the messages as "ignored", and does not fail the run.
        ///
        /// SceneTemplateAsset.CreatePipeline: the Worlds SDK ships a scene template whose pipeline
        /// script (VRCDefaultWorldSceneTemplatePipeline.cs) holds a class of another name, so Unity
        /// finds no class in it and throws ArgumentNullException after every scene save. The scene
        /// is saved by then.
        ///
        /// LightVolumeShaderFeatureConfig:AttachBuildApi: when a build is requested, VRC Light
        /// Volumes asks the SDK's control panel to tell it when the build is over, and the SDK
        /// logs "Cannot get builder, SDK window is not open". It never is here, on purpose
        /// (WorldChecks.Build). The package only wanted to put its shader settings back
        /// afterwards, and this world asks it not to change them (WorldBuild.Volumes).
        /// </summary>
        private static readonly string[] Noise =
        {
            "UnityEditor.SceneTemplate.SceneTemplateAsset.CreatePipeline",
            "VRCLightVolumes.LightVolumeShaderFeatureConfig:AttachBuildApi",
        };

        private static string _directory;
        private static readonly List<string> Messages = new List<string>();
        private static int _errors;

        public static void Invoke()
        {
            _directory = Environment.GetEnvironmentVariable("WIRENOOK_BATCH_DIR");
            string name = Environment.GetEnvironmentVariable("WIRENOOK_BATCH_METHOD");
            if (string.IsNullOrEmpty(_directory) || string.IsNullOrEmpty(name))
            {
                Debug.LogError("Batch.Invoke is the entry point of scripts/unity-batch.sh; run that instead.");
                EditorApplication.Exit(NotFound);
                return;
            }

            Application.logMessageReceivedThreaded += Collect;
            object returned;
            try
            {
                string[] arguments = ReadArguments();
                MethodInfo method = Find(name, arguments.Length, out object[] parameters, arguments);
                if (method == null)
                {
                    Finish(NotFound, $"no static method {name} taking {arguments.Length} string(s)", null);
                    return;
                }

                bool quits = Environment.GetCommandLineArgs().Contains("-quit");
                if (typeof(Task).IsAssignableFrom(method.ReturnType) && quits)
                {
                    Finish(NotFound, $"{name} returns a Task; run it with unity-batch.sh --async", null);
                    return;
                }

                returned = method.Invoke(null, parameters);
            }
            catch (TargetInvocationException thrown)
            {
                Finish(Threw, Describe(thrown.InnerException ?? thrown), null);
                return;
            }
            catch (Exception thrown)
            {
                Finish(Threw, Describe(thrown), null);
                return;
            }

            if (returned is Task task)
            {
                // The editor has to keep ticking for the task to make progress; leave when it is done.
                EditorApplication.update += () => { if (task.IsCompleted) Complete(task); };
                return;
            }

            Finish(Ok, null, returned as string);
        }

        private static bool _completed;

        private static void Complete(Task task)
        {
            if (_completed) return;
            _completed = true;

            if (task.IsFaulted || task.IsCanceled)
            {
                Exception thrown = task.Exception?.GetBaseException();
                Finish(Threw, thrown == null ? "the task was cancelled" : Describe(thrown), null);
                return;
            }

            PropertyInfo result = task.GetType().GetProperty("Result");
            Finish(Ok, null, result != null && result.PropertyType == typeof(string) ? (string)result.GetValue(task) : null);
        }

        private static void Finish(int code, string failure, string result)
        {
            Application.logMessageReceivedThreaded -= Collect;

            bool tolerant = Environment.GetEnvironmentVariable("WIRENOOK_BATCH_ALLOW_ERRORS") == "1";
            if (code == Ok && _errors > 0 && !tolerant)
            {
                code = LoggedErrors;
                failure = $"{_errors} error(s) were logged while the method ran";
            }

            try
            {
                lock (Messages)
                    File.WriteAllLines(Path.Combine(_directory, "messages.txt"), Messages, new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(_directory, "result.txt"), result ?? "", new UTF8Encoding(false));
                // Written last: the script takes a missing status to mean Unity never got this far.
                File.WriteAllText(Path.Combine(_directory, "status.txt"), code == Ok ? "ok" : failure, new UTF8Encoding(false));
            }
            catch (Exception thrown)
            {
                Debug.LogException(thrown);
                code = code == Ok ? Threw : code;
            }

            EditorApplication.Exit(code);
        }

        private static void Collect(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log) return;

            bool error = type != LogType.Warning;
            bool noise = error && stackTrace != null && Noise.Any(stackTrace.Contains);
            // The first line is enough to recognise a message; the full text and trace are in unity.log.
            string line = (condition ?? "").Split('\n')[0].TrimEnd('\r');
            lock (Messages)
            {
                if (error && !noise) _errors++;
                Messages.Add((noise ? "ignored: " : error ? "error: " : "warning: ") + line);
            }
        }

        private static string[] ReadArguments()
        {
            string path = Path.Combine(_directory, "args.txt");
            if (!File.Exists(path)) return new string[0];

            // A count, then one argument per line: an empty file and one empty argument stay distinct.
            string[] lines = File.ReadAllText(path).Replace("\r\n", "\n").Split('\n');
            int count = int.Parse(lines[0]);
            return lines.Skip(1).Take(count).ToArray();
        }

        private static MethodInfo Find(string name, int count, out object[] parameters, string[] arguments)
        {
            parameters = null;
            int dot = name.LastIndexOf('.');
            if (dot < 0) return null;
            string typeName = name.Substring(0, dot), methodName = name.Substring(dot + 1);

            Type type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(typeName, false))
                .FirstOrDefault(found => found != null);
            if (type == null) return null;

            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (MethodInfo method in type.GetMethods(flags).Where(candidate => candidate.Name == methodName))
            {
                ParameterInfo[] wanted = method.GetParameters();
                if (wanted.Length == count && wanted.All(parameter => parameter.ParameterType == typeof(string)))
                {
                    parameters = arguments.Cast<object>().ToArray();
                    return method;
                }
                if (wanted.Length == 1 && wanted[0].ParameterType == typeof(string[]))
                {
                    parameters = new object[] { arguments };
                    return method;
                }
            }
            return null;
        }

        private static string Describe(Exception thrown)
        {
            Debug.LogException(thrown);
            return $"{thrown.GetType().Name}: {thrown.Message}";
        }

        /// <summary>Proves the pipeline: reaching this means every assembly in the project compiled.</summary>
        public static string Ping()
        {
            return $"Unity {Application.unityVersion}, {EditorUserBuildSettings.activeBuildTarget}, " +
                   $"{CompiledAssemblies()} script assemblies";
        }

        /// <summary>The same after half a second of the editor's own time: proves --async.</summary>
        public static async Task<string> PingLater()
        {
            await Task.Delay(500);
            return "later: " + Ping();
        }

        private static int CompiledAssemblies()
        {
            return UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Length;
        }
    }
}
