using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlanketGhost.Prefs
{
    /// <summary>
    /// A wrapper around <see cref="PlayerPrefs"/> that stores every key under a scope, so several game
    /// instances on one machine (for example editor clones used for multiplayer testing) keep separate data.
    /// </summary>
    /// <remarks>
    /// Call <see cref="Init"/> before any other member. Keys are stored as <c>{scope}:{key}</c>.
    /// A value saved in the pre-1.0 format (<c>{scope}{key}</c>) or under the service's legacy scope
    /// is moved to the new key the first time it is read.
    /// </remarks>
    public static class ScopedPlayerPrefs
    {
        private const string SCOPE_SEPARATOR = ":";
        // Reserved key inside each scope that lists the keys set in that scope, so DeleteAll can find them.
        private const string INDEX_KEY = "__ScopedPlayerPrefs.Index";
        // Where pre-1.0 versions kept a comma-separated key list: {scope}ScopedPlayerPrefsKeys.
        private const string OLD_INDEX_KEY = "ScopedPlayerPrefsKeys";

        private static string _scope;
        private static string _legacyScope;
        private static HashSet<string> _keys;

        [Serializable]
        private class KeyIndex
        {
            public List<string> keys = new List<string>();
        }

        private static string IndexPrefsKey => $"{_scope}{SCOPE_SEPARATOR}{INDEX_KEY}";

        /// <summary>
        /// Sets the scope used by every other member and loads that scope's key index.
        /// Call it again to switch scopes.
        /// </summary>
        /// <param name="scopeService">Provides the current and legacy scope.</param>
        /// <exception cref="ArgumentNullException"><paramref name="scopeService"/> is null.</exception>
        /// <exception cref="ArgumentException">The scope contains <c>':'</c>.</exception>
        public static void Init(IScopeService scopeService)
        {
            if (scopeService == null)
            {
                throw new ArgumentNullException(nameof(scopeService));
            }

            string scope = scopeService.GetScope() ?? string.Empty;
            if (scope.Contains(SCOPE_SEPARATOR))
            {
                throw new ArgumentException($"Scope \"{scope}\" must not contain '{SCOPE_SEPARATOR}'.", nameof(scopeService));
            }

            _scope = scope;
            _legacyScope = scopeService.GetLegacyScope();
            LoadIndex();
        }

        /// <summary>Stores an int under <paramref name="key"/> in the current scope.</summary>
        public static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(GetScopedKey(key), value);
            AddToIndex(key);
        }

        /// <summary>Returns the int stored under <paramref name="key"/>, or <paramref name="defaultValue"/> if there is none.</summary>
        public static int GetInt(string key, int defaultValue = 0)
        {
            MigrateLegacyValue(key, (source, target) => PlayerPrefs.SetInt(target, PlayerPrefs.GetInt(source)));
            return PlayerPrefs.GetInt(GetScopedKey(key), defaultValue);
        }

        /// <summary>Stores a float under <paramref name="key"/> in the current scope.</summary>
        public static void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(GetScopedKey(key), value);
            AddToIndex(key);
        }

        /// <summary>Returns the float stored under <paramref name="key"/>, or <paramref name="defaultValue"/> if there is none.</summary>
        public static float GetFloat(string key, float defaultValue = 0f)
        {
            MigrateLegacyValue(key, (source, target) => PlayerPrefs.SetFloat(target, PlayerPrefs.GetFloat(source)));
            return PlayerPrefs.GetFloat(GetScopedKey(key), defaultValue);
        }

        /// <summary>Stores a string under <paramref name="key"/> in the current scope.</summary>
        public static void SetString(string key, string value)
        {
            PlayerPrefs.SetString(GetScopedKey(key), value);
            AddToIndex(key);
        }

        /// <summary>Returns the string stored under <paramref name="key"/>, or <paramref name="defaultValue"/> if there is none.</summary>
        public static string GetString(string key, string defaultValue = "")
        {
            MigrateLegacyValue(key, (source, target) => PlayerPrefs.SetString(target, PlayerPrefs.GetString(source)));
            return PlayerPrefs.GetString(GetScopedKey(key), defaultValue);
        }

        /// <summary>Stores a bool (as int 1 or 0) under <paramref name="key"/> in the current scope.</summary>
        public static void SetBool(string key, bool value)
        {
            SetInt(key, value ? 1 : 0);
        }

        /// <summary>Returns the bool stored under <paramref name="key"/>, or <paramref name="defaultValue"/> if there is none.</summary>
        public static bool GetBool(string key, bool defaultValue = false)
        {
            return GetInt(key, defaultValue ? 1 : 0) == 1;
        }

        /// <summary>Stores an enum value by name under <paramref name="key"/> in the current scope.</summary>
        public static void SetEnum<T>(string key, T value) where T : struct, Enum
        {
            SetString(key, value.ToString());
        }

        /// <summary>
        /// Returns the enum value stored under <paramref name="key"/>, or <paramref name="defaultValue"/>
        /// if there is none or the stored name no longer exists in <typeparamref name="T"/>.
        /// </summary>
        public static T GetEnum<T>(string key, T defaultValue = default) where T : struct, Enum
        {
            return Enum.TryParse(GetString(key, defaultValue.ToString()), out T value) ? value : defaultValue;
        }

        /// <summary>Returns true if <paramref name="key"/> has a value in the current scope, including a not yet migrated legacy value.</summary>
        public static bool HasKey(string key)
        {
            if (PlayerPrefs.HasKey(GetScopedKey(key)))
            {
                return true;
            }

            foreach (string legacyKey in GetLegacyKeys(key))
            {
                if (PlayerPrefs.HasKey(legacyKey))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Removes <paramref name="key"/> and any legacy copy of it from the current scope.</summary>
        public static void DeleteKey(string key)
        {
            PlayerPrefs.DeleteKey(GetScopedKey(key));
            DeleteLegacyKeys(key);

            if (_keys.Remove(key))
            {
                SaveIndex();
            }
        }

        /// <summary>Removes every key of the current scope, their legacy copies and the scope's key index. Other scopes are untouched.</summary>
        public static void DeleteAll()
        {
            EnsureInitialized();

            foreach (string key in _keys)
            {
                PlayerPrefs.DeleteKey(GetScopedKey(key));
                DeleteLegacyKeys(key);
            }

            _keys.Clear();
            PlayerPrefs.DeleteKey(IndexPrefsKey);
        }

        /// <summary>Writes all modified preferences to disk. Same as <see cref="PlayerPrefs.Save"/>.</summary>
        public static void Save()
        {
            PlayerPrefs.Save();
        }

        private static void EnsureInitialized()
        {
            if (_keys == null)
            {
                throw new InvalidOperationException(
                    $"Call {nameof(ScopedPlayerPrefs)}.{nameof(Init)} before using it, for example with a {nameof(DefaultScopeService)}.");
            }
        }

        private static string GetScopedKey(string key)
        {
            EnsureInitialized();

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("Key must not be null or empty.", nameof(key));
            }

            if (key == INDEX_KEY)
            {
                throw new ArgumentException($"\"{INDEX_KEY}\" is reserved.", nameof(key));
            }

            return $"{_scope}{SCOPE_SEPARATOR}{key}";
        }

        // Keys an older save may hold this value under, in the order they are checked.
        private static IEnumerable<string> GetLegacyKeys(string key)
        {
            yield return $"{_scope}{key}"; // pre-1.0 format, no separator

            if (_legacyScope != null && _legacyScope != _scope)
            {
                yield return $"{_legacyScope}{key}";
            }
        }

        private static void DeleteLegacyKeys(string key)
        {
            foreach (string legacyKey in GetLegacyKeys(key))
            {
                PlayerPrefs.DeleteKey(legacyKey);
            }
        }

        // Moves a value from an older save to the current key once. The caller passes the typed copy,
        // because PlayerPrefs cannot tell which type a key holds.
        private static void MigrateLegacyValue(string key, Action<string, string> copy)
        {
            string scopedKey = GetScopedKey(key);
            if (PlayerPrefs.HasKey(scopedKey))
            {
                return;
            }

            foreach (string legacyKey in GetLegacyKeys(key))
            {
                if (PlayerPrefs.HasKey(legacyKey))
                {
                    copy(legacyKey, scopedKey);
                    AddToIndex(key);
                    DeleteLegacyKeys(key);
                    return;
                }
            }
        }

        private static void AddToIndex(string key)
        {
            if (_keys.Add(key))
            {
                SaveIndex();
            }
        }

        private static void SaveIndex()
        {
            PlayerPrefs.SetString(IndexPrefsKey, JsonUtility.ToJson(new KeyIndex { keys = new List<string>(_keys) }));
        }

        private static void LoadIndex()
        {
            // PlayerPrefs keys are case-sensitive.
            var keys = new HashSet<string>(StringComparer.Ordinal);

            string json = PlayerPrefs.GetString(IndexPrefsKey, string.Empty);
            if (json.Length > 0)
            {
                keys.UnionWith(JsonUtility.FromJson<KeyIndex>(json).keys);
            }

            _keys = keys;

            // Adopt the pre-1.0 index so DeleteAll also removes values saved before the upgrade and not read since.
            string oldIndexKey = $"{_scope}{OLD_INDEX_KEY}";
            if (PlayerPrefs.HasKey(oldIndexKey))
            {
                foreach (string oldKey in PlayerPrefs.GetString(oldIndexKey).Split(','))
                {
                    if (oldKey.Length > _scope.Length && oldKey.StartsWith(_scope, StringComparison.Ordinal))
                    {
                        _keys.Add(oldKey.Substring(_scope.Length));
                    }
                }

                SaveIndex();
                PlayerPrefs.DeleteKey(oldIndexKey);
            }
        }
    }
}
