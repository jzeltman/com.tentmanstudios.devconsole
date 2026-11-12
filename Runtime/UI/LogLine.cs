namespace TentmanStudios.DevConsole {
    public enum LogLineType {
        Log,
        Command,
        Result,
        Warning,
        Error,
        Trace
    }

    /// <summary>
    /// One row of the console log.
    /// </summary>
    public readonly struct LogLine {
        public string Text { get; }
        public LogLineType Type { get; }

        /// <summary>
        /// False for text that must show literally, such as typed commands and usage lines with &lt;angle brackets&gt;.
        /// </summary>
        public bool RichText { get; }

        public LogLine(string text, LogLineType type, bool richText) {
            Text = text;
            Type = type;
            RichText = richText;
        }
    }
}
