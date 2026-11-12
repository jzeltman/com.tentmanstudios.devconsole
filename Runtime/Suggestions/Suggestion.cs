namespace TentmanStudios.DevConsole {
    public enum SuggestionKind {
        Command,
        Value
    }

    /// <summary>
    /// One entry in the suggestion popup.
    /// </summary>
    public sealed class Suggestion {
        /// <summary>
        /// Shown in the popup.
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// Written into the line when accepted, quoted if needed.
        /// </summary>
        public string InsertText { get; }

        /// <summary>
        /// Usage or description shown beside the label. May be null.
        /// </summary>
        public string Detail { get; }

        public SuggestionKind Kind { get; }

        public Suggestion(string label, string insertText, string detail, SuggestionKind kind) {
            Label = label;
            InsertText = insertText;
            Detail = detail;
            Kind = kind;
        }

        public override string ToString() => Label;
    }
}
