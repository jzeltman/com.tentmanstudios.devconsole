using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TentmanStudios.DevConsole.Editor {
    /// <summary>
    /// Ships the settings asset only in console builds, and fails any build whose console contents
    /// disagree with its DEV_CONSOLE define.
    /// </summary>
    public sealed class DevConsoleBuildProcessor : IPreprocessBuildWithReport, IFilterBuildAssemblies, IPostprocessBuildWithReport {
        private static bool buildInProgress;
        private static bool expectConsole;
        private static bool consoleAssemblyIncluded;
        private static DevConsoleSettings preloadedSettings;

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) {
            consoleAssemblyIncluded = false;
            buildInProgress = true;
            EditorApplication.delayCall += () => buildInProgress = false;
            expectConsole = DevConsoleBuildRules.ShouldIncludeConsole(BuildDefines(report.summary.platformGroup));
            if (!expectConsole) {
                RemoveFromPreloadedAssets(DevConsoleSettings.Find());
                return;
            }

            var settings = DevConsoleSettings.Find();
            if (settings == null) {
                throw new BuildFailedException($"Dev Console: this build defines {DevConsoleDefines.Symbol} but no settings asset is registered. Register one in Tools > Dev Console > Build Config.");
            }

            var problems = settings.Validate();
            if (problems.Count > 0) {
                throw new BuildFailedException($"Dev Console: '{settings.name}' is incomplete:\n- {string.Join("\n- ", problems)}");
            }

            AddToPreloadedAssets(settings);
            // Removed on the next editor tick, which also covers builds that fail before postprocessing.
            EditorApplication.delayCall += RemoveAddedSettings;
        }

        public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies) {
            if (!buildInProgress) return assemblies;

            consoleAssemblyIncluded = DevConsoleBuildRules.ContainsConsoleAssembly(assemblies);
            if (consoleAssemblyIncluded != expectConsole) {
                var problems = DevConsoleBuildRules.Verify(expectConsole, consoleAssemblyIncluded, null, null);
                throw new BuildFailedException("Dev Console: " + string.Join(" ", problems));
            }

            return assemblies;
        }

        public void OnPostprocessBuild(BuildReport report) {
            buildInProgress = false;
            var settingsPath = AssetDatabase.GetAssetPath(DevConsoleSettings.Find());
            var packed = report.packedAssets.SelectMany(p => p.contents).Select(c => c.sourceAssetPath);
            var problems = DevConsoleBuildRules.Verify(expectConsole, consoleAssemblyIncluded, packed, settingsPath);
            RemoveAddedSettings();
            if (problems.Count > 0) throw new BuildFailedException("Dev Console:\n- " + string.Join("\n- ", problems));

            Debug.Log(expectConsole
                ? "Dev Console: included in this build."
                : "Dev Console: checked; this build contains no console code or assets.");
        }

        /// <summary>
        /// Defines for the player being built: the platform's Player Settings plus the active build profile's own.
        /// </summary>
        private static IEnumerable<string> BuildDefines(BuildTargetGroup group) {
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(group), out var platformDefines);
            var profile = BuildProfile.GetActiveBuildProfile();
            var profileDefines = profile != null ? profile.scriptingDefines : null;
            return (platformDefines ?? new string[0]).Concat(profileDefines ?? new string[0]);
        }

        private static void AddToPreloadedAssets(DevConsoleSettings settings) {
            var preloaded = PlayerSettings.GetPreloadedAssets().ToList();
            if (preloaded.Contains(settings)) return;

            preloaded.Add(settings);
            PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
            preloadedSettings = settings;
        }

        private static void RemoveAddedSettings() {
            if (preloadedSettings == null) return;
            RemoveFromPreloadedAssets(preloadedSettings);
            preloadedSettings = null;
        }

        private static void RemoveFromPreloadedAssets(DevConsoleSettings settings) {
            if (settings == null) return;
            var preloaded = PlayerSettings.GetPreloadedAssets().ToList();
            if (preloaded.RemoveAll(a => a == settings) > 0) PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
        }
    }
}
