# Scoped PlayerPrefs

When you test multiplayer with editor clones (ParrelSync, or Unity's Multiplayer Play Mode), every
editor on the machine reads and writes the same `PlayerPrefs`. Log in on a clone and the main editor's
saved account, settings or progress are overwritten.

`ScopedPlayerPrefs` has the same calls as `PlayerPrefs`, but stores every key under a scope
(`{scope}:{key}`). Give each instance its own scope and their data stays apart. `DeleteAll` only
clears the current scope.

## Install

In **Window > Package Manager**, click **+ > Add package from git URL** and enter:

```
https://github.com/GhostUnderBlanket/unity-tool.git?path=/ScopedPlayerPrefs
```

Or add it to `Packages/manifest.json`:

```json
"com.blanket-ghost.scoped-playerprefs": "https://github.com/GhostUnderBlanket/unity-tool.git?path=/ScopedPlayerPrefs"
```

## Usage

Call `Init` once before anything else reads or writes prefs, then use it like `PlayerPrefs`:

```csharp
using BlanketGhost.Prefs;

ScopedPlayerPrefs.Init(new EditorProjectScopeService());
ScopedPlayerPrefs.SetInt("HighScore", 120);
int highScore = ScopedPlayerPrefs.GetInt("HighScore");
ScopedPlayerPrefs.Save();
```

A convenient place for `Init` is a method marked
`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`.
Any other call before `Init` throws an `InvalidOperationException`.

Supported types: `int`, `float`, `string`, `bool` and enums (`SetEnum` / `GetEnum`). `GetEnum`
returns the default value if the stored name no longer exists in the enum.

## Choosing a scope

The scope comes from an `IScopeService`. Two are included:

| Service | Scope |
| --- | --- |
| `DefaultScopeService` | Always empty. Behaves like plain `PlayerPrefs`. |
| `EditorProjectScopeService` | In the editor, the project folder name. Each ParrelSync clone and each Multiplayer Play Mode virtual player opens its own copy of the project folder, so each gets its own data. In builds, empty. |

To plug in your own, implement the two methods:

```csharp
public class ParrelSyncScopeService : IScopeService
{
    public string GetScope()
    {
#if UNITY_EDITOR
        // Give each clone a unique argument in the ParrelSync Clones Manager.
        if (ParrelSync.ClonesManager.IsClone())
            return "clone_" + ParrelSync.ClonesManager.GetArgument();
#endif
        return string.Empty;
    }

    public string GetLegacyScope() => null;
}
```

This example keeps the main editor on the empty scope, so its existing data stays where it is. It
has to live in an assembly that can reference ParrelSync (for example a script without an asmdef).

A scope must not contain `:`.

## Upgrading from the version without a separator

Versions before 1.0 stored keys as `{scope}{key}`, so scope `"1"` with key `"0x"` and scope `"10"`
with key `"x"` were the same key. 1.0 stores `{scope}:{key}` instead. Old values are moved
automatically:

- The first time a key is read, a value at the old `{scope}{key}` is copied to `{scope}:{key}` and the
  old key is deleted.
- If `GetLegacyScope()` returns a prefix, values at `{legacyScope}{key}` are moved the same way.
  Return `null` for none, or `""` to adopt plain, unscoped `PlayerPrefs` keys.
- On `Init`, the old comma-separated key list (`{scope}ScopedPlayerPrefsKeys`) is converted to the new
  index and deleted, so `DeleteAll` also removes old values that were never read after the upgrade.

The key `__ScopedPlayerPrefs.Index` is reserved inside every scope for that index.

## Tests

The package has EditMode tests. To run them in your project, add the package to `testables` in
`Packages/manifest.json`:

```json
"testables": ["com.blanket-ghost.scoped-playerprefs"]
```

The tests write to and clean up the project's real editor `PlayerPrefs`, using scopes named
`ScopedPlayerPrefsTests_*`, `1` and `10`.
