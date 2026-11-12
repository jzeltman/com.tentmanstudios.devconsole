using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Per-project console configuration. Keep it outside Resources: the Editor finds it through
    /// EditorBuildSettings, and console builds receive it as a preloaded asset, so builds
    /// without the console never contain it.
    /// </summary>
    [CreateAssetMenu(fileName = "DevConsole Settings", menuName = "Tentman Studios/Dev Console/Settings")]
    public sealed class DevConsoleSettings : ScriptableObject {
        public const string ConfigKey = "com.tentmanstudios.devconsole.settings";

        [Header("UI")]
        [SerializeField] private VisualTreeAsset visualTree;
        [SerializeField] private StyleSheet styleSheet;
        [SerializeField] private PanelSettings panelSettings;

        [Header("Input")]
        [Tooltip("Action that opens and closes the console. Keep it in its own action map so it stays enabled while gameplay input is blocked.")]
        [SerializeField] private InputActionReference toggleAction;

        [Header("Behaviour")]
        [SerializeField] private OpenOnLogLevel openOnLog = OpenOnLogLevel.Never;
        [Tooltip("Oldest lines are dropped once the log holds this many.")]
        [SerializeField, Min(50)] private int maxLogLines = 1000;

        [Header("Favourites")]
        [SerializeField] private List<FavouriteCommand> favourites = new();

        private static DevConsoleSettings loadedInstance;

        public VisualTreeAsset VisualTree => visualTree;
        public StyleSheet StyleSheet => styleSheet;
        public PanelSettings PanelSettings => panelSettings;
        public InputActionReference ToggleAction => toggleAction;
        public OpenOnLogLevel OpenOnLog => openOnLog;
        public int MaxLogLines => maxLogLines;
        public IReadOnlyList<FavouriteCommand> Favourites => favourites;

        /// <summary>
        /// Raised after a favourite is added or removed, so the strip can rebuild.
        /// </summary>
        public event System.Action FavouritesChanged;

        /// <summary>
        /// Adds or replaces a favourite and saves the asset. Editor only: builds keep the list read-only.
        /// </summary>
        public void SetFavourite(string label, string command) {
            RequireEditor();
            if (string.IsNullOrWhiteSpace(label)) throw new System.ArgumentException("A favourite needs a label.", nameof(label));
            if (string.IsNullOrWhiteSpace(command)) throw new System.ArgumentException("A favourite needs a command.", nameof(command));

            var index = favourites.FindIndex(f => f != null && f.Label == label);
            var favourite = new FavouriteCommand(label.Trim(), command.Trim());
            if (index >= 0) {
                favourites[index] = favourite;
            } else {
                favourites.Add(favourite);
            }

            SaveFavourites();
        }

        /// <summary>
        /// Removes a favourite by label and saves the asset. Returns false when there was none. Editor only.
        /// </summary>
        public bool RemoveFavourite(string label) {
            RequireEditor();
            var removed = favourites.RemoveAll(f => f != null && f.Label == label) > 0;
            if (removed) SaveFavourites();
            return removed;
        }

        private void SaveFavourites() {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
#endif
            FavouritesChanged?.Invoke();
        }

        private static void RequireEditor() {
#if !UNITY_EDITOR
            throw new System.InvalidOperationException("Favourites can only be changed in the Editor.");
#endif
        }

        /// <summary>
        /// Finds the project's settings asset, or returns null when none is registered.
        /// </summary>
        public static DevConsoleSettings Find() {
#if UNITY_EDITOR
            UnityEditor.EditorBuildSettings.TryGetConfigObject(ConfigKey, out DevConsoleSettings registered);
            return registered;
#else
            return loadedInstance;
#endif
        }

        /// <summary>
        /// Lists every missing or invalid field, so the console can refuse to start with a clear error.
        /// </summary>
        public List<string> Validate() {
            var problems = new List<string>();
            if (visualTree == null) problems.Add("Visual Tree is not assigned.");
            if (styleSheet == null) problems.Add("Style Sheet is not assigned.");
            if (panelSettings == null) problems.Add("Panel Settings is not assigned.");
            if (toggleAction == null || toggleAction.action == null) problems.Add("Toggle Action is not assigned.");

            var labels = new HashSet<string>();
            for (var i = 0; i < favourites.Count; i++) {
                var favourite = favourites[i];
                if (favourite == null || string.IsNullOrWhiteSpace(favourite.Label)) {
                    problems.Add($"Favourite {i + 1} has no label.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(favourite.Command)) problems.Add($"Favourite '{favourite.Label}' has no command.");
                if (!labels.Add(favourite.Label)) problems.Add($"Favourite label '{favourite.Label}' is used more than once.");
            }

            return problems;
        }

        private void OnEnable() {
            // Preloaded assets are enabled at player startup; this is how a build finds the asset.
            loadedInstance = this;
        }

        private void OnDisable() {
            if (loadedInstance == this) loadedInstance = null;
        }
    }
}
