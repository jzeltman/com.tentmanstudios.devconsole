using System;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Typed input could not be turned into a command call. The message is shown to the user as-is.
    /// </summary>
    public sealed class CommandInputException : Exception {
        public CommandInputException(string message) : base(message) {
        }
    }
}
