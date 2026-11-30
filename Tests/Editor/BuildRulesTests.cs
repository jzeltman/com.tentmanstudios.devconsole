using NUnit.Framework;
using TentmanStudios.DevConsole.Editor;

namespace TentmanStudios.DevConsole.Tests {
    public class BuildRulesTests {
        private const string SettingsPath = "Assets/Settings/DevConsole Settings.asset";

        [Test]
        public void ShouldIncludeConsole_FollowsTheDefine() {
            Assert.That(DevConsoleBuildRules.ShouldIncludeConsole(new[] { "FOO", "DEV_CONSOLE" }), Is.True);
            Assert.That(DevConsoleBuildRules.ShouldIncludeConsole(new[] { "FOO", "QC_DISABLED" }), Is.False);
            Assert.That(DevConsoleBuildRules.ShouldIncludeConsole(null), Is.False);
        }

        [Test]
        public void ContainsConsoleAssembly_MatchesFileNameOnly() {
            Assert.That(DevConsoleBuildRules.ContainsConsoleAssembly(new[] { "Library/PlayerScriptAssemblies/TentmanStudios.DevConsole.dll" }), Is.True);
            Assert.That(DevConsoleBuildRules.ContainsConsoleAssembly(new[] { "Library/PlayerScriptAssemblies/TentmanStudios.DevConsole.Attributes.dll" }), Is.False);
        }

        [Test]
        public void Verify_ConsistentBuilds_HaveNoProblems() {
            Assert.That(DevConsoleBuildRules.Verify(true, true, new[] { "Packages/com.tentmanstudios.devconsole/Runtime/UI/DevConsole.uxml", SettingsPath }, SettingsPath), Is.Empty);
            Assert.That(DevConsoleBuildRules.Verify(false, false, new[] { "Assets/Scenes/Hub.unity" }, SettingsPath), Is.Empty);
        }

        [Test]
        public void Verify_AttributeScriptsInBuildWithoutConsole_AreAllowed() {
            var problems = DevConsoleBuildRules.Verify(false, false, new[] {
                "Packages/com.tentmanstudios.devconsole/Attributes/CommandAttribute.cs",
                "Packages/com.tentmanstudios.devconsole/Attributes/SuggestAttribute.cs",
                "Packages/com.tentmanstudios.devconsole/Attributes/DevConsoleDefines.cs"
            }, SettingsPath);

            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void Verify_ConsoleAssetBesideAttributeScripts_IsStillAProblem() {
            var problems = DevConsoleBuildRules.Verify(false, false, new[] {
                "Packages/com.tentmanstudios.devconsole/Attributes/CommandAttribute.cs",
                "Packages/com.tentmanstudios.devconsole/Runtime/DevConsole.cs"
            }, SettingsPath);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("Runtime/DevConsole.cs").And.Not.Contain("CommandAttribute.cs"));
        }

        [Test]
        public void Verify_AssemblyDisagreeingWithDefine_IsAProblem() {
            Assert.That(DevConsoleBuildRules.Verify(true, false, null, SettingsPath), Has.Count.EqualTo(1));
            Assert.That(DevConsoleBuildRules.Verify(false, true, null, SettingsPath), Has.Count.EqualTo(1));
        }

        [Test]
        public void Verify_ConsoleAssetsInBuildWithoutConsole_AreListed() {
            var problems = DevConsoleBuildRules.Verify(false, false, new[] {
                "Assets/Scenes/Hub.unity",
                "Packages/com.tentmanstudios.devconsole/Runtime/UI/DevConsole.uss",
                SettingsPath
            }, SettingsPath);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("DevConsole.uss").And.Contain(SettingsPath).And.Not.Contain("Hub.unity"));
        }
    }
}
