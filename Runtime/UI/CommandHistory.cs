using System;
using System.Collections.Generic;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// The most recent command lines run, newest first, with shell-style Up/Down browsing.
    /// Browsing starts below the newest entry; stepping back down past it restores the line
    /// that was being typed when browsing began.
    /// </summary>
    public sealed class CommandHistory {
        private readonly List<string> entries = new();
        private readonly int capacity;

        // -1 means not browsing; otherwise an index into entries (0 = newest).
        private int position = -1;
        private string draft = string.Empty;

        public CommandHistory(int capacity) {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "History needs room for at least one command.");
            this.capacity = capacity;
        }

        public IReadOnlyList<string> Entries => entries;
        public bool IsBrowsing => position >= 0;

        /// <summary>
        /// Records a run line and ends browsing. Blank lines and a repeat of the newest line are not added.
        /// </summary>
        public void Add(string line) {
            ResetBrowsing();
            if (string.IsNullOrWhiteSpace(line)) return;

            line = line.Trim();
            if (entries.Count > 0 && entries[0] == line) return;

            entries.Insert(0, line);
            if (entries.Count > capacity) entries.RemoveAt(entries.Count - 1);
        }

        /// <summary>
        /// Steps to the next older line. Returns false when there is nothing older.
        /// </summary>
        public bool TryOlder(string currentText, out string line) {
            line = null;
            if (position + 1 >= entries.Count) return false;

            if (position < 0) draft = currentText ?? string.Empty;
            position++;
            line = entries[position];
            return true;
        }

        /// <summary>
        /// Steps to the next newer line, or back to the draft past the newest. Returns false when not browsing.
        /// </summary>
        public bool TryNewer(out string line) {
            line = null;
            if (position < 0) return false;

            position--;
            line = position < 0 ? draft : entries[position];
            return true;
        }

        /// <summary>
        /// Stops browsing, e.g. once the user edits the recalled line.
        /// </summary>
        public void ResetBrowsing() {
            position = -1;
            draft = string.Empty;
        }
    }
}
