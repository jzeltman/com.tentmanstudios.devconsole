using System.Collections;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Runs coroutine commands. Throws CommandInputException when coroutines can't run, e.g. outside Play mode.
    /// </summary>
    public interface ICoroutineHost {
        void Run(IEnumerator routine);
    }
}
