namespace TentmanStudios.DevConsole {
    public enum ConsoleMessageType {
        Info,
        Result,
        Warning,
        Error
    }

    /// <summary>
    /// A line the console prints that did not come from Unity's log, such as a command's result.
    /// </summary>
    public readonly struct ConsoleMessage {
        public string Text { get; }
        public ConsoleMessageType Type { get; }

        public ConsoleMessage(string text, ConsoleMessageType type) {
            Text = text;
            Type = type;
        }

        public override string ToString() => $"[{Type}] {Text}";
    }
}
