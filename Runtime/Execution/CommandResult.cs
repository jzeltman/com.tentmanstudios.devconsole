namespace TentmanStudios.DevConsole {
    /// <summary>
    /// What happened when a line was run. Pending results belong to coroutine or Task commands
    /// that are still running; their outcome arrives later through DevConsole.Output.
    /// </summary>
    public readonly struct CommandResult {
        public bool Success { get; }
        public bool IsPending { get; }

        /// <summary>
        /// Formatted return value, a status line, or the error message. Null when a void command succeeds.
        /// </summary>
        public string Message { get; }

        private CommandResult(bool success, bool isPending, string message) {
            Success = success;
            IsPending = isPending;
            Message = message;
        }

        public static CommandResult Ok(string message) => new(true, false, message);
        public static CommandResult Pending(string message) => new(true, true, message);
        public static CommandResult Fail(string message) => new(false, false, message);

        public override string ToString() {
            var state = Success ? (IsPending ? "pending" : "ok") : "failed";
            return Message == null ? state : $"{state}: {Message}";
        }
    }
}
