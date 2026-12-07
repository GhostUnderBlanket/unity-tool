namespace BlanketGhost.Prefs
{
    /// <summary>
    /// Uses one empty scope everywhere. Every instance on the machine shares the same data,
    /// the same as plain <see cref="UnityEngine.PlayerPrefs"/>.
    /// </summary>
    public class DefaultScopeService : IScopeService
    {
        /// <inheritdoc />
        public string GetScope() => string.Empty;

        /// <inheritdoc />
        public string GetLegacyScope() => null;
    }
}
