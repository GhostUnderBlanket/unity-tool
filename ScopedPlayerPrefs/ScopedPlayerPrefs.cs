using System.Collections.Generic;
using UnityEngine;

namespace Nanuq.PlayerPrefsService
{
    public static class ScopedPlayerPrefs
    {
        private static string _scope;
        private static string _legacyScope;
        
        private const char SEPARATOR = ',';
        private const string SCOPED_KEYS_KEY = "ScopedPlayerPrefsKeys";
        
        private static HashSet<string> _scopedKeys;

        public static void Init(IScopeService scopeService)
        {
            _scope = scopeService.GetScoped();
            _legacyScope = scopeService.GetLegacyScoped();
            
            LoadScopedKeys();
        }

        private static string GetScopedKey(string key)
        {
            return $"{_scope}{key}";
        }
        
        private static string GetLegacyScopedKey(string key)
        {
            return $"{_legacyScope}{key}";
        }

        private static void AddScopedKey(string scopedKey)
        {
            if (_scopedKeys.Add(scopedKey))
            {
                PlayerPrefs.SetString(GetScopedKey(SCOPED_KEYS_KEY), string.Join(SEPARATOR, _scopedKeys));
            }
        }

        private static void LoadScopedKeys()
        {
            if (_scopedKeys == null)
            {
                var keys = PlayerPrefs.GetString(GetScopedKey(SCOPED_KEYS_KEY), string.Empty);
                _scopedKeys = new HashSet<string>(keys.Split(new[] { SEPARATOR },
                    System.StringSplitOptions.RemoveEmptyEntries),
                    System.StringComparer.OrdinalIgnoreCase);
            }
        }

        public static void SetInt(string key, int value)
        {
            var scopedKey = GetScopedKey(key);
            AddScopedKey(scopedKey);
            PlayerPrefs.SetInt(scopedKey, value);
        }

        public static int GetInt(string key, int defaultValue = 0)
        {
            string legacyScopedKey = GetLegacyScopedKey(key);
            string scopedKey = GetScopedKey(key);
            
            if (PlayerPrefs.HasKey(legacyScopedKey) && !PlayerPrefs.HasKey(scopedKey))
            {
                // If the legacy key exists but the new scoped key does not, migrate the value
                // from the legacy key to the new scoped key.
                int compatibleValue = PlayerPrefs.GetInt(legacyScopedKey, defaultValue);
                SetInt(key, compatibleValue);
                PlayerPrefs.DeleteKey(legacyScopedKey);
            }
            
            return PlayerPrefs.GetInt(scopedKey, defaultValue);
        }

        public static void SetFloat(string key, float value)
        {
            var scopedKey = GetScopedKey(key);
            AddScopedKey(scopedKey);
            PlayerPrefs.SetFloat(scopedKey, value);
        }

        public static float GetFloat(string key, float defaultValue = 0f)
        {
            string legacyScopedKey = GetLegacyScopedKey(key);
            string scopedKey = GetScopedKey(key);
            
            if (PlayerPrefs.HasKey(legacyScopedKey) && !PlayerPrefs.HasKey(scopedKey))
            {
                // If the legacy key exists but the new scoped key does not, migrate the value
                // from the legacy key to the new scoped key.
                float compatibleValue = PlayerPrefs.GetFloat(legacyScopedKey, defaultValue);
                SetFloat(key, compatibleValue);
                PlayerPrefs.DeleteKey(legacyScopedKey);
            }
            
            return PlayerPrefs.GetFloat(scopedKey, defaultValue);
        }

        public static void SetString(string key, string value)
        {
            var scopedKey = GetScopedKey(key);
            AddScopedKey(scopedKey);
            PlayerPrefs.SetString(scopedKey, value);
        }

        public static string GetString(string key, string defaultValue = "")
        {
            string legacyScopedKey = GetLegacyScopedKey(key);
            string scopedKey = GetScopedKey(key);
            
            if (PlayerPrefs.HasKey(legacyScopedKey) && !PlayerPrefs.HasKey(scopedKey))
            {
                // If the legacy key exists but the new scoped key does not, migrate the value
                // from the legacy key to the new scoped key.
                string compatibleValue = PlayerPrefs.GetString(legacyScopedKey, defaultValue);
                SetString(key, compatibleValue);
                PlayerPrefs.DeleteKey(legacyScopedKey);
            }
            
            return PlayerPrefs.GetString(scopedKey, defaultValue);
        }
        
        public static void SetBool(string key, bool value)
        {
            var scopedKey = GetScopedKey(key);
            AddScopedKey(scopedKey);
            PlayerPrefs.SetInt(scopedKey, value ? 1 : 0);
        }

        public static bool GetBool(string key, bool defaultValue = false)
        {
            string legacyScopedKey = GetLegacyScopedKey(key);
            string scopedKey = GetScopedKey(key);
            
            if (PlayerPrefs.HasKey(legacyScopedKey) && !PlayerPrefs.HasKey(scopedKey))
            {
                // If the legacy key exists but the new scoped key does not, migrate the value
                // from the legacy key to the new scoped key.
                bool compatibleValue = PlayerPrefs.GetInt(legacyScopedKey, defaultValue ? 1 : 0) == 1;
                SetBool(key, compatibleValue);
                PlayerPrefs.DeleteKey(legacyScopedKey);
            }
            
            return PlayerPrefs.GetInt(scopedKey, defaultValue ? 1 : 0) == 1;
        }
        
        public static void SetEnum<T>(string key, T value) where T : System.Enum
        {
            SetString(key, value.ToString());
        }

        public static T GetEnum<T>(string key, T defaultValue = default) where T : System.Enum
        {
            string legacyScopedKey = GetLegacyScopedKey(key);
            string scopedKey = GetScopedKey(key);
            
            if (PlayerPrefs.HasKey(legacyScopedKey) && !PlayerPrefs.HasKey(scopedKey))
            {
                // If the legacy key exists but the new scoped key does not, migrate the value
                // from the legacy key to the new scoped key.
                string compatibleValue = PlayerPrefs.GetString(legacyScopedKey, defaultValue.ToString());
                SetEnum(key, (T)System.Enum.Parse(typeof(T), compatibleValue));
                PlayerPrefs.DeleteKey(legacyScopedKey);
            }
            
            return (T)System.Enum.Parse(typeof(T), PlayerPrefs.GetString(scopedKey, defaultValue.ToString()));
        }

        public static bool HasKey(string key)
        {
            string scopedKey = GetScopedKey(key);
            if (PlayerPrefs.HasKey(scopedKey))
            {
                return true;
            }

            // Check for backward compatibility
            string legacyScopedKey = GetLegacyScopedKey(key);
            return PlayerPrefs.HasKey(legacyScopedKey);
        }

        public static void DeleteKey(string key)
        {
            string scopedKey = GetScopedKey(key);
            if (PlayerPrefs.HasKey(scopedKey))
            {
                PlayerPrefs.DeleteKey(scopedKey);
                _scopedKeys.Remove(scopedKey);
                PlayerPrefs.SetString(SCOPED_KEYS_KEY, string.Join(SEPARATOR, _scopedKeys));
            }

            // Also check for backward compatibility
            string legacyScopedKey = GetLegacyScopedKey(key);
            if (PlayerPrefs.HasKey(legacyScopedKey))
            {
                PlayerPrefs.DeleteKey(legacyScopedKey);
            }
        }

        public static void DeleteAll()
        {
            var keysToDelete = new List<string>();
            foreach (var scopedKey in _scopedKeys)
            {
                if (scopedKey.StartsWith(_scope))
                {
                    PlayerPrefs.DeleteKey(scopedKey);
                    keysToDelete.Add(scopedKey);
                }
            }

            foreach (var key in keysToDelete)
            {
                _scopedKeys.Remove(key);
            }

            PlayerPrefs.SetString(SCOPED_KEYS_KEY, string.Join(SEPARATOR, _scopedKeys));
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }
    }
}