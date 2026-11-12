using System;
using System.Collections.Generic;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// One or more [Command] methods are declared wrongly. Lists every problem so they can all be fixed at once.
    /// </summary>
    public sealed class CommandDefinitionException : Exception {
        public IReadOnlyList<string> Problems { get; }

        public CommandDefinitionException(IReadOnlyList<string> problems)
            : base($"Dev Console found {problems.Count} invalid command declaration(s):\n- {string.Join("\n- ", problems)}") {
            Problems = problems;
        }
    }
}
