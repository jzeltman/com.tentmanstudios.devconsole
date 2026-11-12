using System.Collections;
using UnityEngine;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Default coroutine host: refuses outside Play mode, where coroutines would never advance.
    /// </summary>
    public sealed class PlayModeCoroutineHost : ICoroutineHost {
        public void Run(IEnumerator routine) {
            if (!Application.isPlaying) throw new CommandInputException("Coroutine commands only run in Play mode.");
            DevConsoleCoroutineRunner.GetOrCreate().Run(routine);
        }
    }
}
