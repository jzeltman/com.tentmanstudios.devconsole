using System;
using System.Collections.Generic;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Suggestions for the word under the caret, the range of the line they replace, and the
    /// command's signature with the parameter being typed.
    /// </summary>
    public sealed class SuggestionSet {
        public static readonly SuggestionSet Empty = new(Array.Empty<Suggestion>(), 0, 0, null, -1);

        public IReadOnlyList<Suggestion> Items { get; }
        public int ReplaceStart { get; }
        public int ReplaceEnd { get; }

        /// <summary>
        /// The command whose arguments are being typed, or null while typing the command name.
        /// </summary>
        public CommandInfo Command { get; }

        /// <summary>
        /// Index into Command.Parameters for the argument under the caret, or -1 when there is none
        /// (typing the name, or past the last parameter).
        /// </summary>
        public int ActiveParameter { get; }

        public SuggestionSet(IReadOnlyList<Suggestion> items, int replaceStart, int replaceEnd, CommandInfo command, int activeParameter) {
            Items = items;
            ReplaceStart = replaceStart;
            ReplaceEnd = replaceEnd;
            Command = command;
            ActiveParameter = activeParameter;
        }

        /// <summary>
        /// Writes the suggestion into the line in place of the word being typed. Adds a space when
        /// the word was at the end of the line, so the next argument can be typed straight away.
        /// </summary>
        public string Apply(string line, Suggestion suggestion, out int caret) {
            if (suggestion == null) throw new ArgumentNullException(nameof(suggestion));
            line ??= string.Empty;

            var before = line.Substring(0, ReplaceStart);
            var after = line.Substring(ReplaceEnd);
            var insert = suggestion.InsertText;
            if (after.Length == 0) insert += " ";

            caret = before.Length + insert.Length;
            return before + insert + after;
        }
    }
}
