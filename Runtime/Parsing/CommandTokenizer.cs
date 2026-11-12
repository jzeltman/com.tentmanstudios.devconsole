using System.Collections.Generic;
using System.Text;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Splits a command line on whitespace. "Double quotes" keep spaces together (\" and \\ escape),
    /// and [..] or (..) groups stay one token so arrays and vectors can contain spaces.
    /// </summary>
    public static class CommandTokenizer {
        public static List<CommandToken> Tokenize(string line) {
            return Tokenize(line, false, false);
        }

        /// <summary>
        /// Like Tokenize, but an unclosed quote or bracket becomes a token running to the end of
        /// the line instead of an error. Used while the user is still typing.
        /// </summary>
        public static List<CommandToken> TokenizePartial(string line) {
            return Tokenize(line, false, true);
        }

        /// <summary>
        /// Splits the inside of a bracket group into elements separated by commas and/or whitespace.
        /// </summary>
        public static List<CommandToken> SplitGroup(CommandToken group) {
            var inner = group.Text.Substring(1, group.Text.Length - 2);
            var elements = Tokenize(inner, true, false);
            for (var i = 0; i < elements.Count; i++) {
                var e = elements[i];
                elements[i] = new CommandToken(e.Text, e.IsQuoted, group.Start + 1 + e.Start, group.Start + 1 + e.End);
            }

            return elements;
        }

        private static List<CommandToken> Tokenize(string line, bool commaSeparates, bool lenient) {
            var tokens = new List<CommandToken>();
            if (string.IsNullOrEmpty(line)) return tokens;

            var i = 0;
            while (i < line.Length) {
                if (IsSeparator(line[i], commaSeparates)) {
                    i++;
                    continue;
                }

                var start = i;
                if (line[i] == '"') {
                    tokens.Add(ReadQuoted(line, ref i, start, lenient));
                } else if (line[i] == '[' || line[i] == '(') {
                    tokens.Add(ReadGroup(line, ref i, start, lenient));
                } else {
                    while (i < line.Length && !IsSeparator(line[i], commaSeparates)) i++;
                    tokens.Add(new CommandToken(line.Substring(start, i - start), false, start, i));
                }
            }

            return tokens;
        }

        private static bool IsSeparator(char c, bool commaSeparates) {
            return char.IsWhiteSpace(c) || (commaSeparates && c == ',');
        }

        /// <summary>
        /// Quotes a value for insertion into a command line when it would otherwise split or be misread.
        /// </summary>
        public static string Quote(string value) {
            if (value == null) return "\"\"";
            var needsQuotes = value.Length == 0;
            foreach (var c in value) {
                if (char.IsWhiteSpace(c) || c == '"' || c == '[' || c == '(' || c == '\\') {
                    needsQuotes = true;
                    break;
                }
            }

            if (!needsQuotes) return value;
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private static CommandToken ReadQuoted(string line, ref int i, int start, bool lenient) {
            var text = new StringBuilder();
            i++;
            while (i < line.Length) {
                var c = line[i];
                if (c == '\\' && i + 1 < line.Length && (line[i + 1] == '"' || line[i + 1] == '\\')) {
                    text.Append(line[i + 1]);
                    i += 2;
                    continue;
                }

                if (c == '"') {
                    i++;
                    return new CommandToken(text.ToString(), true, start, i);
                }

                text.Append(c);
                i++;
            }

            if (lenient) return new CommandToken(text.ToString(), true, start, i);
            throw new CommandInputException($"Missing closing quote for the text starting at character {start + 1}.");
        }

        private static CommandToken ReadGroup(string line, ref int i, int start, bool lenient) {
            var depth = 0;
            var inQuotes = false;
            while (i < line.Length) {
                var c = line[i];
                if (inQuotes) {
                    if (c == '\\' && i + 1 < line.Length) {
                        i += 2;
                        continue;
                    }

                    if (c == '"') inQuotes = false;
                } else if (c == '"') {
                    inQuotes = true;
                } else if (c == '[' || c == '(') {
                    depth++;
                } else if (c == ']' || c == ')') {
                    depth--;
                    if (depth == 0) {
                        i++;
                        return new CommandToken(line.Substring(start, i - start), false, start, i);
                    }
                }

                i++;
            }

            if (lenient) return new CommandToken(line.Substring(start, i - start), false, start, i);
            throw new CommandInputException($"Missing closing bracket for the group starting at character {start + 1}.");
        }
    }
}
