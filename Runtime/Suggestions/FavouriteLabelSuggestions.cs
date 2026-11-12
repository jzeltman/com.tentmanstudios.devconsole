using System;
using System.Collections.Generic;
using System.Linq;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Suggests the labels of saved favourites.
    /// </summary>
    public sealed class FavouriteLabelSuggestions : ISuggestionSource {
        public IEnumerable<string> GetSuggestions(SuggestionContext context) {
            var settings = DevConsoleSettings.Find();
            return settings == null ? Array.Empty<string>() : settings.Favourites.Where(f => f != null).Select(f => f.Label);
        }
    }
}
