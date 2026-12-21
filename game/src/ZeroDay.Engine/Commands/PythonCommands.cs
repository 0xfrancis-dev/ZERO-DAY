using System;
using System.Text;
using ZeroDay.Engine.Core;

namespace ZeroDay.Engine.Commands
{
    /// <summary>
    /// 'python' for the training lab and investigations. It runs MiniPython, a sandboxed teaching subset: no imports, no network,
    /// no processes, read-only access to the SIMULATED files only. It never runs anything on the player's computer.
    /// </summary>
    public static class PythonCommands
    {
        private const string Cat = "Scripting";

        public static void Register(CommandRegistry r)
        {
            string help = "Runs a small Python program inside the simulator. Use python -c \"print(2 + 2)\" for one line, or python script.py to run a file. " +
                          "Programs can read simulated files with open(\"file\").read() and use loops, lists, dictionaries and f-strings. " +
                          "Imports, the network and writing files are switched off, so it is safe to experiment.";
            r.Register(new DelegateCommand("python", Cat, "Run a Python program (sandboxed teaching subset)", "python -c \"code\" | python <script.py>", help, Run));
            r.Register(new DelegateCommand("python3", Cat, "Same as python", "python3 -c \"code\" | python3 <script.py>", help, Run));
        }

        /// <summary>Lets learners write several lines inside python -c "..." by typing \n between statements. A \n inside a Python string literal is left alone.</summary>
        internal static string ExpandNewlines(string code)
        {
            var sb = new StringBuilder();
            char quote = '\0';
            for (int i = 0; i < code.Length; i++)
            {
                char c = code[i];
                if (quote != '\0')
                {
                    sb.Append(c);
                    if (c == '\\' && i + 1 < code.Length) { sb.Append(code[++i]); continue; }
                    if (c == quote) quote = '\0';
                }
                else if (c == '\'' || c == '"') { quote = c; sb.Append(c); }
                else if (c == '\\' && i + 1 < code.Length && code[i + 1] == 'n') { sb.Append('\n'); i++; }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static CommandResult Run(CommandContext c, string[] args)
        {
            string source;
            string label;
            if (args.Length >= 2 && args[0] == "-c") { source = ExpandNewlines(string.Join(" ", args, 1, args.Length - 1)); label = "-c"; }
            else if (args.Length == 1 && !args[0].StartsWith("-"))
            {
                string reason;
                if (!c.Session.TryReadFile(args[0], out source, out reason)) return CommandResult.Fail("python: can't open file '" + args[0] + "': " + reason, 2);
                label = args[0];
            }
            else if (args.Length == 0 && c.Stdin != null) { source = c.Stdin; label = "stdin"; }
            else return CommandResult.Fail("python: usage: python -c \"code\" | python <script.py>\nThe interactive prompt is not available in the simulator.", 2);

            Func<string, string> reader = path =>
            {
                string content, why;
                if (c.Session.TryReadFile(path, out content, out why)) return content;
                throw new PyException(why == "Permission denied" ? "PermissionError" : "FileNotFoundError", "[Errno] " + why + ": '" + path + "'");
            };
            string error;
            string output = MiniPython.Run(source, reader, out error);
            c.Session.State.RecordEvent("python:run");
            if (error != null) return new CommandResult { Stdout = output.TrimEnd('\n'), Stderr = error, ExitCode = 1 };
            return CommandResult.Ok(output.TrimEnd('\n'));
        }
    }
}
