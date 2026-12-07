using System.IO;
using UnityEngine;

namespace BlanketGhost.Prefs
{
    /// <summary>
    /// In the editor, uses the project folder name as the scope, so each editor clone used for
    /// multiplayer testing (a ParrelSync clone or a Multiplayer Play Mode virtual player) keeps its own data.
    /// In builds the scope is empty, the same as <see cref="DefaultScopeService"/>.
    /// </summary>
    /// <remarks>
    /// Every editor on a machine reads the same PlayerPrefs store, but each clone opens its own copy
    /// of the project folder, so the folder name tells them apart without depending on either tool.
    /// </remarks>
    public class EditorProjectScopeService : IScopeService
    {
        /// <inheritdoc />
        public string GetScope()
        {
#if UNITY_EDITOR
            string projectFolder = Path.GetFileName(Path.GetDirectoryName(Application.dataPath));
            return projectFolder.Replace(':', '_');
#else
            return string.Empty;
#endif
        }

        /// <inheritdoc />
        public string GetLegacyScope() => null;
    }
}
