using UnityEngine;

namespace TentmanStudios.DevConsole {
    internal static class ConsoleViewCommands {
        [Command("clear", "Clears the console log.")]
        private static void Clear() {
            RequireView().Clear();
        }

        [Command("copy-log", "Copies the whole console log to the clipboard.")]
        private static string CopyLog() {
            var view = RequireView();
            GUIUtility.systemCopyBuffer = view.CopyText();
            return $"Copied {view.Lines.Count} lines.";
        }

        private static DevConsoleView RequireView() {
            var host = DevConsoleHost.Instance;
            if (host == null || host.View == null) throw new CommandInputException("The console UI isn't running.");
            return host.View;
        }
    }
}
