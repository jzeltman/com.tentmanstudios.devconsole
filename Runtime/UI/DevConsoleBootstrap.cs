using UnityEngine;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Creates the console when the game starts. No scene or prefab is involved, so a build without
    /// the console has nothing to load.
    /// </summary>
    internal static class DevConsoleBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start() {
            if (DevConsoleHost.Instance != null) return;

            var settings = DevConsoleSettings.Find();
            if (settings == null) {
                Debug.LogError("Dev Console: no settings asset is registered, so the console is off. Register one in Tools > Dev Console > Build Config.");
                return;
            }

            var problems = settings.Validate();
            if (problems.Count > 0) {
                Debug.LogError($"Dev Console: '{settings.name}' is incomplete, so the console is off:\n- {string.Join("\n- ", problems)}", settings);
                return;
            }

            DevConsoleHost.Create(settings);
        }
    }
}
