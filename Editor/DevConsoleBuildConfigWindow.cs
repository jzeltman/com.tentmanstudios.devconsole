using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TentmanStudios.DevConsole.Editor {
    /// <summary>
    /// Chooses which builds include the console by toggling the DEV_CONSOLE define per build profile,
    /// and registers the project's settings asset.
    /// </summary>
    public sealed class DevConsoleBuildConfigWindow : EditorWindow {
        private VisualElement profileList;
        private VisualElement platformList;
        private VisualElement settingsProblems;

        [MenuItem("Tools/Dev Console/Build Config")]
        public static void Open() {
            var window = GetWindow<DevConsoleBuildConfigWindow>();
            window.titleContent = new GUIContent("Dev Console Builds");
            window.minSize = new Vector2(420f, 320f);
        }

        public void CreateGUI() {
            var scroll = new ScrollView();
            scroll.style.paddingLeft = scroll.style.paddingRight = 8f;
            scroll.style.paddingTop = 6f;
            rootVisualElement.Add(scroll);

            scroll.Add(Heading("Settings asset"));
            var settingsField = new ObjectField("Settings") {
                objectType = typeof(DevConsoleSettings),
                allowSceneObjects = false,
                value = DevConsoleSettings.Find()
            };
            settingsField.RegisterValueChangedCallback(evt => {
                RegisterSettings(evt.newValue as DevConsoleSettings);
                RefreshSettingsProblems();
            });
            scroll.Add(settingsField);

            var createButton = new Button(() => {
                var created = CreateSettingsAsset();
                if (created != null) settingsField.value = created;
            }) { text = "Create settings asset" };
            scroll.Add(createButton);

            settingsProblems = new VisualElement();
            scroll.Add(settingsProblems);

            scroll.Add(Heading("Build profiles"));
            scroll.Add(Note($"Ticked profiles define {DevConsoleDefines.Symbol} and include the console. The Editor always includes it."));
            profileList = new VisualElement();
            scroll.Add(profileList);

            scroll.Add(Heading("Platform defaults"));
            scroll.Add(Note("Player Settings defines apply to every build profile on that platform. Leave these off and choose per profile."));
            platformList = new VisualElement();
            scroll.Add(platformList);

            var refresh = new Button(Refresh) { text = "Refresh" };
            refresh.style.marginTop = 8f;
            scroll.Add(refresh);

            Refresh();
        }

        private void OnFocus() {
            if (profileList != null) Refresh();
        }

        private void Refresh() {
            Fill(profileList, DevConsoleBuildTargets.FindBuildProfiles(), "No build profiles found.");
            Fill(platformList, DevConsoleBuildTargets.FindPlatformDefaults(), "No supported platforms found.");
            RefreshSettingsProblems();
        }

        private static void Fill(VisualElement list, List<DevConsoleBuildTarget> targets, string emptyText) {
            list.Clear();
            if (targets.Count == 0) {
                list.Add(Note(emptyText));
                return;
            }

            foreach (var target in targets) {
                var toggle = new Toggle { text = target.Label, value = target.IncludesConsole, tooltip = target.Detail };
                if (target.IsPlatformDefault && target.IncludesConsole) {
                    toggle.text = $"{target.Label}  (applies to all {target.Label} profiles)";
                }

                toggle.RegisterValueChangedCallback(evt => {
                    target.SetIncludesConsole(evt.newValue);
                    Debug.Log($"Dev Console: {(evt.newValue ? "included in" : "removed from")} {target.Label} ({target.Detail}).");
                });
                list.Add(toggle);
            }
        }

        private void RefreshSettingsProblems() {
            settingsProblems.Clear();
            var settings = DevConsoleSettings.Find();
            if (settings == null) {
                settingsProblems.Add(new HelpBox("No settings asset is registered. The console won't start until one is.", HelpBoxMessageType.Warning));
                return;
            }

            foreach (var problem in settings.Validate()) {
                settingsProblems.Add(new HelpBox(problem, HelpBoxMessageType.Warning));
            }
        }

        private static DevConsoleSettings CreateSettingsAsset() {
            var path = EditorUtility.SaveFilePanelInProject("Create Dev Console settings", "DevConsole Settings", "asset", "Choose where to save the settings asset. Keep it out of Resources folders.");
            if (string.IsNullOrEmpty(path)) return null;

            var settings = CreateInstance<DevConsoleSettings>();
            AssetDatabase.CreateAsset(settings, path);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static void RegisterSettings(DevConsoleSettings settings) {
            if (settings == null) {
                EditorBuildSettings.RemoveConfigObject(DevConsoleSettings.ConfigKey);
                AssetDatabase.SaveAssets();
                return;
            }

            var path = AssetDatabase.GetAssetPath(settings);
            if (path.Contains("/Resources/")) {
                Debug.LogError($"Dev Console: '{path}' is inside a Resources folder, so it would ship in every build. Move it out and register it again.", settings);
                return;
            }

            EditorBuildSettings.AddConfigObject(DevConsoleSettings.ConfigKey, settings, true);
            // Config objects live in ProjectSettings/EditorBuildSettings.asset, which is only written on save.
            AssetDatabase.SaveAssets();
        }

        private static Label Heading(string text) {
            var label = new Label(text);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginTop = 10f;
            label.style.marginBottom = 4f;
            return label;
        }

        private static Label Note(string text) {
            var label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.opacity = 0.7f;
            label.style.marginBottom = 4f;
            return label;
        }
    }
}
