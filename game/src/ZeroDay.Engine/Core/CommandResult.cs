namespace ZeroDay.Engine.Core
{
    public sealed class CommandResult
    {
        public string Stdout { get; set; } = "";
        public string Stderr { get; set; } = "";
        public int ExitCode { get; set; }
        public bool ClearScreen { get; set; }

        public static CommandResult Ok(string stdout = "") { return new CommandResult { Stdout = stdout }; }
        public static CommandResult Fail(string stderr, int exitCode = 1) { return new CommandResult { Stderr = stderr, ExitCode = exitCode }; }
    }
}
