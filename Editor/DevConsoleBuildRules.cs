using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TentmanStudios.DevConsole.Editor {
    /// <summary>
    /// Decisions and checks for whether a player build carries the console. Pure, so they can be tested without building.
    /// </summary>
    public static class DevConsoleBuildRules {
        public const string ConsoleAssemblyFile = "TentmanStudios.DevConsole.dll";
        public const string PackagePath = "Packages/com.tentmanstudios.devconsole/";

        /// <summary>
        /// The attributes assembly has no define constraint, so game code can use [Command] in any build.
        /// Its scripts are expected in builds without the console.
        /// </summary>
        public const string AttributesPath = PackagePath + "Attributes/";

        public static bool ShouldIncludeConsole(IEnumerable<string> buildDefines) {
            return ScriptingDefineList.Contains(buildDefines, DevConsoleDefines.Symbol);
        }

        public static bool ContainsConsoleAssembly(IEnumerable<string> assemblyPaths) {
            return assemblyPaths != null && assemblyPaths.Any(p => string.Equals(Path.GetFileName(p), ConsoleAssemblyFile, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Problems that should fail the build: the console assembly's presence disagrees with the
        /// build's defines, or a build without the console packed console assets.
        /// </summary>
        public static List<string> Verify(bool expectConsole, bool consoleAssemblyIncluded, IEnumerable<string> packedAssetPaths, string settingsAssetPath) {
            var problems = new List<string>();
            if (expectConsole && !consoleAssemblyIncluded) {
                problems.Add($"The build defines {DevConsoleDefines.Symbol} but {ConsoleAssemblyFile} was not compiled into it.");
            }

            if (!expectConsole && consoleAssemblyIncluded) {
                problems.Add($"{ConsoleAssemblyFile} is in a build without {DevConsoleDefines.Symbol}. Check the console assembly's define constraints.");
            }

            if (!expectConsole && packedAssetPaths != null) {
                var leaked = packedAssetPaths
                    .Where(p => !string.IsNullOrEmpty(p))
                    .Where(p => IsConsoleAsset(p) || (!string.IsNullOrEmpty(settingsAssetPath) && p == settingsAssetPath))
                    .Distinct()
                    .ToList();
                if (leaked.Count > 0) problems.Add($"Console assets were packed into a build without {DevConsoleDefines.Symbol}: {string.Join(", ", leaked)}");
            }

            return problems;
        }

        private static bool IsConsoleAsset(string path) {
            return path.StartsWith(PackagePath, StringComparison.OrdinalIgnoreCase)
                && !path.StartsWith(AttributesPath, StringComparison.OrdinalIgnoreCase);
        }
    }
}
