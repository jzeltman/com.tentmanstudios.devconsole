using System.Collections.Generic;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Supplies argument values for a parameter marked [Suggest(typeof(YourSource))].
    /// Implementations need a public parameterless constructor and are created once per type.
    /// Return every valid value; the console filters them against what has been typed.
    /// </summary>
    public interface ISuggestionSource {
        IEnumerable<string> GetSuggestions(SuggestionContext context);
    }
}
