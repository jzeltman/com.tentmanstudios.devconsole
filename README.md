# Dev Console

A UI Toolkit debug console for Unity.

- Add commands by putting an attribute on a method.
- Get argument suggestions as you type, including your own data-driven ones.
- Keep a strip of favourite buttons for the commands you run all the time.
- The console only compiles in the Editor and in player builds that define `DEV_CONSOLE`. Builds without it carry no console code or assets.

## Requirements

- Unity 6000.0 or newer.
- Input System (`com.unity.inputsystem` 1.11.0+). Unity installs it with the package if it is missing.

## Install

### From git (recommended)

1. In the Unity project, open `Packages/manifest.json`.
2. Add this line to `dependencies`:

   ```json
   "com.tentmanstudios.devconsole": "https://github.com/jzeltman/com.tentmanstudios.devconsole.git"
   ```

   - To pin a version, add a tag or commit to the end: `...devconsole.git#v0.1.0`.
   - You can also use **Window > Package Manager > + > Install package from git URL** with the same URL.
3. The repository is private, so the machine needs git access to GitHub, for example through Git Credential Manager or an SSH key. If you use SSH, use `git@github.com:jzeltman/com.tentmanstudios.devconsole.git` as the URL instead.

Unity pins the commit it installed in `Packages/packages-lock.json`. To update, run **Update** in the Package Manager or delete the package's entry from `packages-lock.json`.

### From a local clone

Use this when you are changing the console itself.

- Clone this repository anywhere, then point the manifest at it:

  ```json
  "com.tentmanstudios.devconsole": "file:D:/path/to/com.tentmanstudios.devconsole"
  ```

- Or clone it straight into the project's `Packages/` folder as an embedded package.

## Set up

1. Create a settings asset with **Create > Tentman Studios > Dev Console > Settings**. Keep it out of any `Resources` folder.
2. Fill in the settings asset:
   - **Visual Tree:** `DevConsole.uxml` from this package's `Runtime/UI`.
   - **Style Sheet:** `DevConsole.uss` from `Runtime/UI`.
   - **Panel Settings:** `DevConsole Panel Settings.asset` from `Runtime/UI`.
   - **Toggle Action:** an action from your project's Input Actions asset, such as backquote. Put it in its own action map so it stays enabled while gameplay input is blocked.
3. Open **Tools > Dev Console > Build Config** and register the settings asset there.
4. Enter Play Mode and press the toggle key.

If the settings asset is missing or incomplete, the console logs an error at startup that names what to fix, and stays off.

## Choose which builds include the console

- The Editor always includes it.
- In **Tools > Dev Console > Build Config**, turn the console on per build profile. This adds or removes the `DEV_CONSOLE` scripting define.
- A build fails if its contents don't match its define, so console code can't leak into a production build by accident.

## Write commands

Put `[Command]` on a method:

```csharp
using TentmanStudios.DevConsole;

public static class PlayerCommands {
    [Command("player.heal", "Restores the player's health.")]
    public static void Heal(int amount = 100) {
        // ...
    }
}
```

- Name commands `group.name`. Names are case-insensitive.
- Static methods are easiest. A command on an instance method runs on the first active component of that type in the loaded scenes. To find targets another way, register an `ITargetResolver` with `DevConsole.AddTargetResolver`.
- Commands can return a value (it's printed), an `IEnumerator` (run as a coroutine) or a `Task`.
- Parameters can be primitives, strings, enums, arrays and `params` arrays. Enum names match loosely: `full house`, `full-house` and `FullHouse` are all the same. Unsupported parameter types fail at startup, not when you type the command.

### Put commands in their own assembly

Keep debug commands in a separate assembly so they are stripped along with the console:

- Reference `TentmanStudios.DevConsole.Attributes` (for `[Command]` and `[Suggest]`), and `TentmanStudios.DevConsole` if you use its runtime API.
- Add `UNITY_EDITOR || DEV_CONSOLE` to **Define Constraints**.

Code in `Assembly-CSharp` (no asmdef) picks up the references automatically.

### Suggest argument values

```csharp
public sealed class LevelNameSuggestions : ISuggestionSource {
    public IEnumerable<string> GetSuggestions(SuggestionContext context) {
        return LevelDatabase.AllNames;
    }
}

[Command("level.load", "Loads a level by name.")]
public static void Load([Suggest(typeof(LevelNameSuggestions))] string name) { }
```

- Return every valid value. The console filters them against what's been typed.
- `context.PreviousArguments` lets one argument narrow the suggestions for the next.
- Implement `IDescribedSuggestionSource` instead to add a short detail beside each value in the popup, such as its range or default: `string Describe(string value, SuggestionContext context)`.

## Runtime API

`DevConsole` (static) lets code, tools and test harnesses use the console without the UI:

- `Execute(line)` and `Suggest(line, caret)`.
- `Open()`, `Close()` and `IsOpen`.
- `Opened` and `Closed` events. Use them to pause gameplay input while the console is open:

  ```csharp
  DevConsole.Opened += () => playerInput.DeactivateInput();
  DevConsole.Closed += () => playerInput.ActivateInput();
  ```

- `Output` for results from coroutine and Task commands.

## Built-in commands

- `help <command>` and `commands [filter]`.
- `clear` and `copy-log`.
- `fav.add`, `fav.remove`, `fav.list` and `fav.run`. Adding and removing favourites only works in the Editor, because it saves the settings asset.

## Tests

To run the package's Edit Mode tests in a project, add it to `testables` in that project's `Packages/manifest.json`:

```json
"testables": ["com.tentmanstudios.devconsole"]
```
