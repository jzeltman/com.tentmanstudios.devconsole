using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Works out what can be typed at the caret: command names first, then values for the
    /// parameter being filled (enums, bools, and [Suggest] sources).
    /// </summary>
    public sealed class SuggestionEngine {
        private const int NoMatch = int.MaxValue;
        private static readonly string[] BoolSuggestions = { "true", "false" };

        private readonly CommandRegistry registry;
        private readonly Dictionary<Type, ISuggestionSource> sources = new();

        public SuggestionEngine(CommandRegistry registry) {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public SuggestionSet Suggest(string line, int caret) {
            line ??= string.Empty;
            caret = Math.Max(0, Math.Min(caret, line.Length));

            var typedTokens = CommandTokenizer.TokenizePartial(line.Substring(0, caret));
            var startsNewWord = typedTokens.Count == 0 || typedTokens[^1].End < caret;
            var wordIndex = startsNewWord ? typedTokens.Count : typedTokens.Count - 1;

            string typed;
            int replaceStart;
            int replaceEnd;
            if (startsNewWord) {
                typed = string.Empty;
                replaceStart = caret;
                replaceEnd = caret;
            } else {
                var current = typedTokens[^1];
                if (current.IsBracketGroup) return SignatureOnly(typedTokens, wordIndex);

                typed = current.Text;
                replaceStart = current.Start;
                replaceEnd = WordEnd(line, current.Start, caret);
            }

            if (wordIndex == 0) {
                return new SuggestionSet(SuggestCommands(typed), replaceStart, replaceEnd, null, -1);
            }

            if (!registry.TryGet(typedTokens[0].Text, out var command)) return SuggestionSet.Empty;
            var argumentIndex = wordIndex - 1;
            if (!command.TryGetParameterForArgument(argumentIndex, out var parameter, out var valueType)) {
                return new SuggestionSet(Array.Empty<Suggestion>(), replaceStart, replaceEnd, command, -1);
            }

            var previous = typedTokens.Skip(1).Take(argumentIndex).ToList();
            var context = new SuggestionContext(command, parameter, previous, typed);
            var items = SuggestValues(context, valueType);
            return new SuggestionSet(items, replaceStart, replaceEnd, command, parameter.Position);
        }

        private SuggestionSet SignatureOnly(List<CommandToken> typedTokens, int wordIndex) {
            if (wordIndex == 0 || !registry.TryGet(typedTokens[0].Text, out var command)) return SuggestionSet.Empty;
            var active = command.TryGetParameterForArgument(wordIndex - 1, out var parameter, out _) ? parameter.Position : -1;
            return new SuggestionSet(Array.Empty<Suggestion>(), 0, 0, command, active);
        }

        private List<Suggestion> SuggestCommands(string typed) {
            var needle = typed.ToLowerInvariant();
            return registry.Commands
                .Select(c => (command: c, score: ScoreCommand(c.Name.ToLowerInvariant(), needle)))
                .Where(m => m.score != NoMatch)
                .OrderBy(m => m.score)
                .ThenBy(m => m.command.Name, StringComparer.OrdinalIgnoreCase)
                .Select(m => new Suggestion(m.command.Name, m.command.Name, m.command.Description ?? m.command.Usage, SuggestionKind.Command))
                .ToList();
        }

        private List<Suggestion> SuggestValues(SuggestionContext context, Type valueType) {
            var values = CandidateValues(context, valueType);
            var needle = context.Typed ?? string.Empty;
            var describer = DescriberFor(context);
            return values
                .Where(v => !string.IsNullOrEmpty(v))
                .Distinct(StringComparer.Ordinal)
                .Select((value, order) => (value, order, score: ScoreValue(value, needle)))
                .Where(m => m.score != NoMatch)
                .OrderBy(m => m.score)
                .ThenBy(m => m.order)
                .Select(m => new Suggestion(m.value, CommandTokenizer.Quote(m.value), Describe(describer, m.value, context), SuggestionKind.Value))
                .ToList();
        }

        private IDescribedSuggestionSource DescriberFor(SuggestionContext context) {
            var suggest = context.Parameter.GetCustomAttribute<SuggestAttribute>();
            if (suggest == null || !typeof(IDescribedSuggestionSource).IsAssignableFrom(suggest.SourceType)) return null;
            if (!sources.TryGetValue(suggest.SourceType, out var source)) {
                try {
                    source = (ISuggestionSource)Activator.CreateInstance(suggest.SourceType);
                    sources[suggest.SourceType] = source;
                } catch (Exception) {
                    return null;
                }
            }

            return source as IDescribedSuggestionSource;
        }

        private static string Describe(IDescribedSuggestionSource describer, string value, SuggestionContext context) {
            if (describer == null) return null;
            try {
                return describer.Describe(value, context);
            } catch (Exception e) {
                UnityEngine.Debug.LogException(e);
                return null;
            }
        }

        private IEnumerable<string> CandidateValues(SuggestionContext context, Type valueType) {
            var suggest = context.Parameter.GetCustomAttribute<SuggestAttribute>();
            if (suggest != null) return FromSource(suggest.SourceType, context);
            if (valueType.IsEnum) return Enum.GetNames(valueType);
            if (valueType == typeof(bool)) return BoolSuggestions;
            return Array.Empty<string>();
        }

        private IEnumerable<string> FromSource(Type sourceType, SuggestionContext context) {
            try {
                if (!sources.TryGetValue(sourceType, out var source)) {
                    source = (ISuggestionSource)Activator.CreateInstance(sourceType);
                    sources[sourceType] = source;
                }

                // Materialise here so a lazy source fails inside this try, not later in the UI.
                return source.GetSuggestions(context)?.ToList() ?? new List<string>();
            } catch (Exception e) {
                UnityEngine.Debug.LogException(e);
                return Array.Empty<string>();
            }
        }

        /// <summary>
        /// Lower is better: prefix, then start of a dotted/hyphenated part, then substring, then letters in order.
        /// </summary>
        private static int ScoreCommand(string name, string needle) {
            if (needle.Length == 0) return 0;
            if (name.StartsWith(needle, StringComparison.Ordinal)) return 0;
            if (StartsAtWordBoundary(name, needle, ".-_")) return 1;
            if (name.Contains(needle)) return 2;
            if (needle.Length >= 2 && IsSubsequence(needle, name)) return 3;
            return NoMatch;
        }

        private static int ScoreValue(string value, string needle) {
            if (needle.Length == 0) return 0;
            var lower = value.ToLowerInvariant();
            var lowerNeedle = needle.ToLowerInvariant();
            if (lower.StartsWith(lowerNeedle, StringComparison.Ordinal)) return 0;

            var normalizedNeedle = ArgumentParser.NormalizeName(needle);
            var normalizedValue = ArgumentParser.NormalizeName(value);
            if (normalizedNeedle.Length > 0 && normalizedValue.StartsWith(normalizedNeedle, StringComparison.Ordinal)) return 0;
            if (StartsAtWordBoundary(lower, lowerNeedle, " .-_") || StartsAtCapital(value, needle)) return 1;
            if (normalizedNeedle.Length > 0 && normalizedValue.Contains(normalizedNeedle)) return 2;
            return NoMatch;
        }

        private static bool StartsAtWordBoundary(string text, string needle, string separators) {
            for (var i = 1; i < text.Length; i++) {
                if (separators.IndexOf(text[i - 1]) >= 0 && string.CompareOrdinal(text, i, needle, 0, needle.Length) == 0) return true;
            }

            return false;
        }

        /// <summary>
        /// "house" matches "FullHouse" at the capital H.
        /// </summary>
        private static bool StartsAtCapital(string value, string needle) {
            for (var i = 1; i < value.Length; i++) {
                if (char.IsUpper(value[i]) && char.IsLower(value[i - 1])
                    && string.Compare(value, i, needle, 0, needle.Length, StringComparison.OrdinalIgnoreCase) == 0) {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSubsequence(string needle, string text) {
            var n = 0;
            for (var i = 0; i < text.Length && n < needle.Length; i++) {
                if (text[i] == needle[n]) n++;
            }

            return n == needle.Length;
        }

        /// <summary>
        /// End of the word that starts at wordStart, so accepting a suggestion with the caret
        /// mid-word replaces the whole word rather than leaving its tail behind.
        /// </summary>
        private static int WordEnd(string line, int wordStart, int caret) {
            foreach (var token in CommandTokenizer.TokenizePartial(line)) {
                if (token.Start == wordStart) return Math.Max(token.End, caret);
            }

            return caret;
        }
    }
}
