using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>Operating-system fonts created at runtime: a monospace font keeps terminal columns aligned.</summary>
    public static class UiFonts
    {
        private static Font _mono, _sans, _display;

        public static Font Mono
        {
            get
            {
                if (_mono == null)
                    _mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Cascadia Mono", "Courier New", "Lucida Console", "DejaVu Sans Mono", "Menlo" }, 18);
                return _mono;
            }
        }

        /// <summary>Condensed, heavy headline face (Bahnschrift on Windows 10+, otherwise the nearest installed fallback).</summary>
        public static Font Display
        {
            get
            {
                if (_display == null)
                    _display = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Agency FB", "Arial Narrow", "Impact", "Segoe UI", "Arial", "Helvetica", "Liberation Sans" }, 32);
                return _display;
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
