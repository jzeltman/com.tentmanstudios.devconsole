using NUnit.Framework;

namespace TentmanStudios.DevConsole.Tests {
    public class CommandHistoryTests {
        [Test]
        public void Older_StartsWithTheLastCommandRun() {
            var history = new CommandHistory(10);
            history.Add("first");
            history.Add("second");

            Assert.That(history.TryOlder("", out var line), Is.True);
            Assert.That(line, Is.EqualTo("second"));
            Assert.That(history.TryOlder("", out line), Is.True);
            Assert.That(line, Is.EqualTo("first"));
            Assert.That(history.TryOlder("", out _), Is.False);
        }

        [Test]
        public void KeepsOnlyTheNewestCapacityLines() {
            var history = new CommandHistory(10);
            for (var i = 1; i <= 12; i++) history.Add($"cmd {i}");

            Assert.That(history.Entries.Count, Is.EqualTo(10));
            Assert.That(history.Entries[0], Is.EqualTo("cmd 12"));
            Assert.That(history.Entries[9], Is.EqualTo("cmd 3"));
        }

        [Test]
        public void Newer_ReturnsToTheDraftPastTheNewest() {
            var history = new CommandHistory(10);
            history.Add("first");
            history.Add("second");

            history.TryOlder("half typed", out _);
            history.TryOlder("second", out _);

            Assert.That(history.TryNewer(out var line), Is.True);
            Assert.That(line, Is.EqualTo("second"));
            Assert.That(history.TryNewer(out line), Is.True);
            Assert.That(line, Is.EqualTo("half typed"));
            Assert.That(history.IsBrowsing, Is.False);
            Assert.That(history.TryNewer(out _), Is.False);
        }

        [Test]
        public void Add_SkipsBlankLinesAndImmediateRepeats() {
            var history = new CommandHistory(10);
            history.Add("  ");
            history.Add("help");
            history.Add("help ");
            history.Add("commands");
            history.Add("help");

            Assert.That(history.Entries, Is.EqualTo(new[] { "help", "commands", "help" }));
        }

        [Test]
        public void Add_EndsBrowsing() {
            var history = new CommandHistory(10);
            history.Add("first");
            history.TryOlder("", out _);

            history.Add("second");

            Assert.That(history.IsBrowsing, Is.False);
            Assert.That(history.TryOlder("", out var line), Is.True);
            Assert.That(line, Is.EqualTo("second"));
        }

        [Test]
        public void ResetBrowsing_StartsAgainFromTheNewest() {
            var history = new CommandHistory(10);
            history.Add("first");
            history.Add("second");
            history.TryOlder("", out _);
            history.TryOlder("", out _);

            history.ResetBrowsing();

            Assert.That(history.TryOlder("", out var line), Is.True);
            Assert.That(line, Is.EqualTo("second"));
        }

        [Test]
        public void Older_WithNoHistory_DoesNothing() {
            var history = new CommandHistory(10);
            Assert.That(history.TryOlder("typed", out _), Is.False);
            Assert.That(history.IsBrowsing, Is.False);
        }
    }
}
