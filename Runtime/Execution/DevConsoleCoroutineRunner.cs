using System.Collections;
using UnityEngine;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Hidden DontDestroyOnLoad object that runs coroutine commands in Play mode.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class DevConsoleCoroutineRunner : MonoBehaviour, ICoroutineHost {
        private static DevConsoleCoroutineRunner instance;

        public static DevConsoleCoroutineRunner GetOrCreate() {
            if (instance != null) return instance;

            var go = new GameObject("[Dev Console Runner]") { hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DevConsoleCoroutineRunner>();
            return instance;
        }

        public void Run(IEnumerator routine) {
            StartCoroutine(routine);
        }

        private void OnDestroy() {
            if (instance == this) instance = null;
        }
    }
}
