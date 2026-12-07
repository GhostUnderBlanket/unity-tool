using NUnit.Framework;
using UnityEngine;

namespace BlanketGhost.Prefs.Tests
{
    public class ScopedPlayerPrefsTests
    {
        private const string SCOPE_A = "ScopedPlayerPrefsTests_A";
        private const string SCOPE_B = "ScopedPlayerPrefsTests_B";

        private class FixedScopeService : IScopeService
        {
            private readonly string _scope;

            public FixedScopeService(string scope) => _scope = scope;

            public string GetScope() => _scope;

            public string GetLegacyScope() => null;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string scope in new[] { SCOPE_A, SCOPE_B, "1", "10" })
            {
                ScopedPlayerPrefs.Init(new FixedScopeService(scope));
                ScopedPlayerPrefs.DeleteAll();
            }
        }

        [Test]
        public void SetGetAndDeleteAll_AreIsolatedBetweenScopes()
        {
            ScopedPlayerPrefs.Init(new FixedScopeService(SCOPE_A));
            ScopedPlayerPrefs.SetInt("score", 1);

            ScopedPlayerPrefs.Init(new FixedScopeService(SCOPE_B));
            Assert.IsFalse(ScopedPlayerPrefs.HasKey("score"));
            ScopedPlayerPrefs.SetInt("score", 2);
            Assert.AreEqual(2, ScopedPlayerPrefs.GetInt("score"));
            ScopedPlayerPrefs.DeleteAll();
            Assert.IsFalse(ScopedPlayerPrefs.HasKey("score"));

            ScopedPlayerPrefs.Init(new FixedScopeService(SCOPE_A));
            Assert.AreEqual(1, ScopedPlayerPrefs.GetInt("score"));
        }

        [Test]
        public void ScopesThatShareAPrefix_DoNotCollide()
        {
            ScopedPlayerPrefs.Init(new FixedScopeService("1"));
            ScopedPlayerPrefs.SetString("0x", "scope 1");

            ScopedPlayerPrefs.Init(new FixedScopeService("10"));
            Assert.IsFalse(ScopedPlayerPrefs.HasKey("x"));
        }

        [Test]
        public void PreOneZeroValue_IsMigratedOnRead()
        {
            PlayerPrefs.SetInt(SCOPE_A + "level", 7); // pre-1.0 format: {scope}{key}

            ScopedPlayerPrefs.Init(new FixedScopeService(SCOPE_A));
            Assert.AreEqual(7, ScopedPlayerPrefs.GetInt("level"));
            Assert.IsFalse(PlayerPrefs.HasKey(SCOPE_A + "level"));

            ScopedPlayerPrefs.DeleteAll();
            Assert.IsFalse(ScopedPlayerPrefs.HasKey("level"));
        }
    }
}
