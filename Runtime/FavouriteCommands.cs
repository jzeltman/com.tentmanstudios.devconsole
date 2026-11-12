using System;
using System.Linq;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Console and harness access to the favourites strip. Changes save to the settings asset, so
    /// they are shared through version control; builds can list and run but not change them.
    /// </summary>
    internal static class FavouriteCommands {
        private const string FavouritePrefix = "fav.";

        [Command("fav.add", "Adds or replaces a favourite button, e.g. fav.add \"Full house\" \"dice.force-hand FullHouse\". Editor only.")]
        private static string Add(string label, string command) {
            if (command.TrimStart().StartsWith(FavouritePrefix, StringComparison.OrdinalIgnoreCase)) {
                throw new CommandInputException("A favourite can't run another fav command.");
            }

            var name = command.Trim().Split(' ')[0];
            if (!DevConsole.Registry.TryGet(name, out _)) {
                throw new CommandInputException($"Unknown command '{name}'. Run 'commands' to list them.");
            }

            RequireEditableSettings().SetFavourite(label, command);
            return $"Saved favourite '{label.Trim()}'.";
        }

        [Command("fav.remove", "Removes a favourite button. Editor only.")]
        private static string Remove([Suggest(typeof(FavouriteLabelSuggestions))] string label) {
            if (!RequireEditableSettings().RemoveFavourite(label)) throw new CommandInputException($"No favourite is labelled '{label}'.");
            return $"Removed favourite '{label}'.";
        }

        [Command("fav.list", "Lists favourite labels and their commands.")]
        private static string List() {
            var favourites = RequireSettings().Favourites.Where(f => f != null).ToList();
            if (favourites.Count == 0) return "No favourites yet. Add one with fav.add.";
            return string.Join("\n", favourites.Select(f => $"{f.Label}: {f.Command}"));
        }

        [Command("fav.run", "Runs a favourite by label, as clicking its button does.")]
        private static string Run([Suggest(typeof(FavouriteLabelSuggestions))] string label) {
            var favourite = RequireSettings().Favourites.FirstOrDefault(f => f != null && f.Label == label)
                ?? throw new CommandInputException($"No favourite is labelled '{label}'.");

            var result = DevConsole.Execute(favourite.Command);
            if (!result.Success) throw new CommandInputException(result.Message);
            return result.Message ?? $"Ran '{label}'.";
        }

        private static DevConsoleSettings RequireSettings() {
            return DevConsoleSettings.Find() ?? throw new CommandInputException("No Dev Console settings asset is registered.");
        }

        private static DevConsoleSettings RequireEditableSettings() {
#if UNITY_EDITOR
            return RequireSettings();
#else
            throw new CommandInputException("Favourites can only be changed in the Editor.");
#endif
        }
    }
}
