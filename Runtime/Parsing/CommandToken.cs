namespace TentmanStudios.DevConsole {
    /// <summary>
    /// One word of typed input. Quoted tokens hold their unescaped text; bracket groups keep their brackets.
    /// Start and End are character offsets in the original line (End is exclusive).
    /// </summary>
    public readonly struct CommandToken {
        public string Text { get; }
        public bool IsQuoted { get; }
        public int Start { get; }
        public int End { get; }

        public CommandToken(string text, bool isQuoted, int start, int end) {
            Text = text;
            IsQuoted = isQuoted;
            Start = start;
            End = end;
        }

        public bool IsBracketGroup => !IsQuoted && Text.Length >= 2 && (Text[0] == '[' || Text[0] == '(');

        public override string ToString() => Text;
    }
}
