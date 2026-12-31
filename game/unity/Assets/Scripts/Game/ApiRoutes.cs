namespace ZeroDay.Game
{
    /// <summary>
    /// Every server path the game uses, relative to /api/v1. Source of truth: Agent 1's website/docs/ROUTE-MAPPING.md (website branch).
    /// Career and attempt routes exist only when the server runs with ZERODAY_GAME_API_ENABLED=true; otherwise they return 404 and the game
    /// plays as local practice. Change paths HERE only.
    /// </summary>
    public static class ApiRoutes
    {
        public const string Register = "auth/register";
        public const string Login = "auth/login";
        public const string Logout = "auth/logout";
        public const string Me = "auth/me";
        public const string Career = "career";
        public const string Promote = "career/promote";
        public const string StartAttempt = "game/attempts";
        public static string SubmitAttempt(int attemptId) { return "game/attempts/" + attemptId + "/submit"; }
    }
}
