namespace ZeroDay.Game
{
    /// <summary>
    /// Build-time switches. Nothing secret lives here (the game ships no API keys).
    /// CloudSaveApproved stays false until the owner approves a cloud-save route in /shared/API_CONTRACT.md
    /// and Agent 1 implements it. See docs/PROPOSED-CLOUD-SAVE-API.md.
    /// </summary>
    public static class GameConfig
    {
        public static readonly bool CloudSaveApproved = false;
        /// <summary>PROPOSED path under /api/v1 (not yet in the shared contract). Only used when CloudSaveApproved is true.</summary>
        public const string CloudSavePath = "game/cloud-save";
    }
}
