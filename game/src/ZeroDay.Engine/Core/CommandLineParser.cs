using System;
using System.Collections.Generic;
using System.Text;

namespace ZeroDay.Engine.Core
{
    public sealed class ParsedStage
    {
        public List<string> Tokens = new List<string>();
        public string RedirectPath;
        public bool Append;
    }

    public sealed class ParsedLine
    {
        public List<ParsedStage> Stages = new List<ParsedStage>();
        public string Error;
    }

    /// <summary>
    /// Tokenises a command line: quotes, escapes, $VAR expansion, ~ expansion,
    /// globbing (* and ?), pipes (|) and redirection (> and >>).
    /// </summary>
    public static class CommandLineParser
    {
        public static ParsedLine Parse(string line, Func<string, string> env, Func<string, List<string>> glob)
        {
            var result = new ParsedLine();
            var stage = new ParsedStage();
            var sb = new StringBuilder();
            bool inTok = false, globby = false, pendingRedirect = false, pendingAppend = false;

            Action flush = () =>
            {
                if (!inTok) return;
                string t = sb.ToString();
                sb.Clear(); inTok = false;
                if (pendingRedirect) { stage.RedirectPath = t; stage.Append = pendingAppend; pendingRedirect = false; }
                else if (globby)
                {
                    var m = glob(t);
                    if (m != null && m.Count > 0) stage.Tokens.AddRange(m); else stage.Tokens.Add(t);
                }
                else stage.Tokens.Add(t);
                globby = false;
            };

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\'')
                {
                    int end = line.IndexOf('\'', i + 1);
                    if (end < 0) { result.Error = "unterminated quote"; return result; }
                    sb.Append(line, i + 1, end - i - 1); inTok = true; i = end;
                }
                else if (c == '"')
                {
                    i++; bool closed = false;
                    for (; i < line.Length; i++)
                    {
                        char d = line[i];
                        if (d == '"') { closed = true; break; }
                        if (d == '\\' && i + 1 < line.Length && (line[i + 1] == '"' || line[i + 1] == '\\' || line[i + 1] == '$')) { sb.Append(line[++i]); }
                        else if (d == '$') i = Expand(line, i, sb, env);
                        else sb.Append(d);
                    }
                    if (!closed) { result.Error = "unterminated quote"; return result; }
                    inTok = true;
                }
                else if (c == '\\' && i + 1 < line.Length) { sb.Append(line[++i]); inTok = true; }
                else if (char.IsWhiteSpace(c)) flush();
                else if (c == '|')
                {
                    flush();
                    if (stage.Tokens.Count == 0 || pendingRedirect) { result.Error = "syntax error near '|'"; return result; }
                    result.Stages.Add(stage); stage = new ParsedStage();
                }
                else if (c == '>')
                {
                    flush();
                    if (pendingRedirect) { result.Error = "syntax error near '>'"; return result; }
                    pendingAppend = i + 1 < line.Length && line[i + 1] == '>';
                    if (pendingAppend) i++;
                    pendingRedirect = true;
                }
                else if (c == '$') { i = Expand(line, i, sb, env); inTok = true; }
                else if (c == '~' && !inTok && (i + 1 >= line.Length || line[i + 1] == '/' || char.IsWhiteSpace(line[i + 1])))
                { sb.Append(env("HOME")); inTok = true; }
                else
                {
                    if (c == '*' || c == '?') globby = true;
                    sb.Append(c); inTok = true;
                }
            }
            flush();
            if (pendingRedirect) { result.Error = "syntax error: expected a file name after '>'"; return result; }
            if (stage.Tokens.Count == 0)
            {
                if (result.Stages.Count > 0) result.Error = "syntax error: command expected after '|'";
                return result;
            }
            result.Stages.Add(stage);
            return result;
        }

        private static int Expand(string line, int i, StringBuilder sb, Func<string, string> env)
        {
            int j = i + 1;
            if (j < line.Length && line[j] == '?') { sb.Append(env("?")); return j; }
            int start = j;
            while (j < line.Length && (char.IsLetterOrDigit(line[j]) || line[j] == '_')) j++;
            if (j == start) { sb.Append('$'); return i; }
            sb.Append(env(line.Substring(start, j - start)));
            return j - 1;
        }
    }
}
