using System.Collections.Generic;
using System.Reflection;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// What a suggestion source knows about the argument being typed.
    /// </summary>
    public sealed class SuggestionContext {
        public CommandInfo Command { get; }
        public ParameterInfo Parameter { get; }

        /// <summary>
        /// Arguments typed before this one, as raw tokens. Earlier values can narrow later suggestions.
        /// </summary>
        public IReadOnlyList<CommandToken> PreviousArguments { get; }

        /// <summary>
        /// The partial text of this argument, unquoted.
        /// </summary>
        public string Typed { get; }

        public SuggestionContext(CommandInfo command, ParameterInfo parameter, IReadOnlyList<CommandToken> previousArguments, string typed) {
            Command = command;
            Parameter = parameter;
            PreviousArguments = previousArguments;
            Typed = typed;
        }
    }
}
