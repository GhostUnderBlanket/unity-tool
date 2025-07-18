namespace Nanuq.PlayerPrefsService
{
    public class DefaultScopeService : IScopeService
    {
        public string GetScoped()
        {
            // The Default implementation returns a fixed scope.
            return "";
        }
        
        public string GetLegacyScoped()
        {
            // The Default implementation returns a fixed scope.
            return "";
        }
    }
}