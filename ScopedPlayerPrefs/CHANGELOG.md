# Changelog

## [1.0.0] - 2026-12-07

First release as a UPM package.

### Changed
- Namespace is now `BlanketGhost.Prefs`.
- `IScopeService` methods renamed to `GetScope()` and `GetLegacyScope()`.
- Keys are stored as `{scope}:{key}`. Values in the old `{scope}{key}` format are moved on first read.
- The key index is stored as JSON and compares keys case-sensitively, like `PlayerPrefs`.
- `GetEnum` returns the default value instead of throwing when the stored name is unknown.
- `DefaultScopeService.GetLegacyScope()` returns `null` (no legacy scope).

### Fixed
- `DeleteKey` and `DeleteAll` wrote the key index under an unscoped key, so the index drifted and
  leaked between scopes.
- Calling `Init` again with another scope kept the previous scope's index.
- `DeleteAll` left the index and legacy keys behind.
- Any call before `Init` failed with a `NullReferenceException`. It now throws an
  `InvalidOperationException` that says to call `Init`.

### Added
- `EditorProjectScopeService`, which gives each editor clone its own scope.
- `package.json`, assembly definitions, EditMode tests and XML documentation.
