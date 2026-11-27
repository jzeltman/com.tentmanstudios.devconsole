namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Optional companion to <see cref="ISuggestionSource"/>: gives each suggested value a short
    /// description (a range, a default, what it does) shown beside it in the popup.
    /// </summary>
    public interface IDescribedSuggestionSource : ISuggestionSource {
        /// <summary>The detail shown beside <paramref name="value"/>, or null for none.</summary>
        string Describe(string value, SuggestionContext context);
    }
}
