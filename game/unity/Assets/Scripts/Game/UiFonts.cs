using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>Operating-system fonts created at runtime: a monospace font keeps terminal columns aligned.</summary>
    public static class UiFonts
    {
        private static Font _mono, _sans;

        public static Font Mono
        {
            get
            {
                if (_mono == null)
                    _mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Cascadia Mono", "Courier New", "Lucida Console", "DejaVu Sans Mono", "Menlo" }, 18);
                return _mono;
            }
        }

        public static Font Sans
        {
            get
            {
                if (_sans == null)
                    _sans = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica", "Liberation Sans" }, 18);
                return _sans;
            }
        }
    }
}
