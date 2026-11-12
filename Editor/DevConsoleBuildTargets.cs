using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;

namespace TentmanStudios.DevConsole.Editor {
    /// <summary>
    /// A place that can carry the console define: a build profile, or a platform's Player Settings.
    /// </summary>
    public sealed class DevConsoleBuildTarget {
        private readonly Func<string[]> readDefines;
        private readonly Action<string[]> writeDefines;

        public string Label { get; }
        public string Detail { get; }
        public bool IsPlatformDefault { get; }

        public DevConsoleBuildTarget(string label, string detail, bool isPlatformDefault, Func<string[]> readDefines, Action<string[]> writeDefines) {
            Label = label;
            Detail = detail;
            IsPlatformDefault = isPlatformDefault;
            this.readDefines = readDefines;
            this.writeDefines = writeDefines;
        }

        public bool IncludesConsole => ScriptingDefineList.Contains(readDefines(), DevConsoleDefines.Symbol);

        public void SetIncludesConsole(bool include) {
            if (include == IncludesConsole) return;
            writeDefines(ScriptingDefineList.Set(readDefines(), DevConsoleDefines.Symbol, include));
        }
    }

    public static class DevConsoleBuildTargets {
        private static readonly (NamedBuildTarget named, BuildTargetGroup group, BuildTarget target, string label)[] Platforms = {
            (NamedBuildTarget.Standalone, BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, "Standalone"),
            (NamedBuildTarget.WebGL, BuildTargetGroup.WebGL, BuildTarget.WebGL, "Web"),
            (NamedBuildTarget.Android, BuildTargetGroup.Android, BuildTarget.Android, "Android"),
            (NamedBuildTarget.iOS, BuildTargetGroup.iOS, BuildTarget.iOS, "iOS")
        };

        public static List<DevConsoleBuildTarget> FindBuildProfiles() {
            var targets = new List<DevConsoleBuildTarget>();
            foreach (var guid in AssetDatabase.FindAssets("t:BuildProfile")) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
                if (profile == null) continue;

                targets.Add(new DevConsoleBuildTarget(
                    profile.name,
                    path,
                    false,
                    () => profile.scriptingDefines,
                    defines => {
                        profile.scriptingDefines = defines;
                        EditorUtility.SetDirty(profile);
                        AssetDatabase.SaveAssetIfDirty(profile);
                    }
                ));
            }

            targets.Sort((a, b) => string.CompareOrdinal(a.Label, b.Label));
            return targets;
        }

        public static List<DevConsoleBuildTarget> FindPlatformDefaults() {
            var targets = new List<DevConsoleBuildTarget>();
            foreach (var platform in Platforms) {
                if (!BuildPipeline.IsBuildTargetSupported(platform.group, platform.target)) continue;

                var named = platform.named;
                targets.Add(new DevConsoleBuildTarget(
                    platform.label,
                    "Player Settings scripting defines",
                    true,
                    () => {
                        PlayerSettings.GetScriptingDefineSymbols(named, out var defines);
                        return defines;
                    },
                    defines => PlayerSettings.SetScriptingDefineSymbols(named, defines)
                ));
            }

            return targets;
        }
    }
}
