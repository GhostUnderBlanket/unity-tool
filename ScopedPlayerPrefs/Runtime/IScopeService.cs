namespace BlanketGhost.Prefs
{
    /// <summary>
    /// Tells <see cref="ScopedPlayerPrefs"/> which scope the running game instance stores its keys under.
    /// </summary>
    public interface IScopeService
    {
        /// <summary>
        /// Returns the scope of the running instance, for example <c>""</c> for the main game and
        /// <c>"clone_1"</c> for an editor clone. It must not contain <c>':'</c>.
        /// </summary>
        string GetScope();

        /// <summary>
        /// Returns the prefix that older saves used, in the pre-1.0 format <c>{legacyScope}{key}</c>.
        /// A value found there is moved to the current scope the first time it is read.
        /// Return <c>null</c> when there is no legacy scope, or <c>""</c> to adopt plain, unscoped PlayerPrefs keys.
        /// </summary>
        string GetLegacyScope();
    }
}
