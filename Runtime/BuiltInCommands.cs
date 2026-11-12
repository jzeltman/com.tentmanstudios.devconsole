using System.Linq;
using System.Text;

namespace TentmanStudios.DevConsole {
    internal static class BuiltInCommands {
        [Command("help", "Shows a command's usage and description.")]
        private static string Help([Suggest(typeof(CommandNameSuggestions))] string command) {
            if (!DevConsole.Registry.TryGet(command, out var info)) {
                throw new CommandInputException($"Unknown command '{command}'. Run 'commands' to list them.");
            }

            return info.Description == null ? info.Usage : $"{info.Usage}\n{info.Description}";
        }

        [Command("commands", "Lists commands whose name contains the filter, or all of them.")]
        private static string List(string filter = "") {
            var matches = DevConsole.Registry.Commands
                .Where(c => string.IsNullOrEmpty(filter) || c.Name.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            if (matches.Count == 0) return $"No commands match '{filter}'.";

            var text = new StringBuilder();
            foreach (var command in matches) {
                if (text.Length > 0) text.Append('\n');
                text.Append(command.Usage);
                if (command.Description != null) text.Append("  — ").Append(command.Description);
            }

            return text.ToString();
        }
    }
}
