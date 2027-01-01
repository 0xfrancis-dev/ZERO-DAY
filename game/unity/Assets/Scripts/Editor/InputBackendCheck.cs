using UnityEditor;
using UnityEngine;

namespace ZeroDay.EditorTools
{
    /// <summary>Warns loudly when the Input System package is not the active input backend, which is the most common first-open problem.</summary>
    [InitializeOnLoad]
    internal static class InputBackendCheck
    {
        static InputBackendCheck()
        {
#if !ENABLE_INPUT_SYSTEM
            Debug.LogError("ZERO//DAY: set Edit > Project Settings > Player > Other Settings > Active Input Handling to 'Input System Package (New)' (or 'Both'), then restart the editor. The game's controls need it.");
#endif
        }
    }
}
