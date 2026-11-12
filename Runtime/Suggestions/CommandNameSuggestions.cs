using System.Collections.Generic;
using System.Linq;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Suggests every registered command name, e.g. for help.
    /// </summary>
    public sealed class CommandNameSuggestions : ISuggestionSource {
        public IEnumerable<string> GetSuggestions(SuggestionContext context) {
            return DevConsole.Registry.Commands.Select(c => c.Name);
        }
    }
}
