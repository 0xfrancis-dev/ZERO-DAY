using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ZeroDay.Engine.Core
{
    /// <summary>A Python-style error raised inside the simulated interpreter.</summary>
    public sealed class PyException : Exception
    {
        public string Kind { get; }
        public int Line { get; set; }
        public PyException(string kind, string message, int line = 0) : base(message) { Kind = kind; Line = line; }
    }

    /// <summary>
    /// A tiny, SANDBOXED teaching subset of Python for the training lab. It never touches the host:
    /// there are no imports, no network, no processes and no writes. The only I/O is a read-only open() that goes
    /// through a callback into the simulated file system. Work is capped (steps, output, recursion, sizes) so a loop cannot hang the game.
    /// Supported: ints, floats, strings, f-strings, lists, tuples, dicts, if/elif/else, for, while, def/return, with open(...) as f,
    /// list comprehensions, slicing and the common string/list/dict methods. Keep each statement on one line.
    /// </summary>
    public static class MiniPython
    {
        public const int MaxSteps = 200000, MaxOutput = 20000, MaxDepth = 40, MaxItems = 100000;

        /// <summary>Runs source. Output is returned; on failure error is a Python-style traceback, otherwise null.</summary>
        public static string Run(string source, Func<string, string> readFile, out string error)
        {
            var it = new PyInterp { ReadFile = readFile };
            error = null;
            try
            {
                var lines = PyParser.Split(source ?? "");
                int idx = 0;
                var body = new PyParser(it).ParseBlock(lines, ref idx, 0);
                var frame = new PyFrame(it.Globals, it.Globals);
                PyParser.RunBlock(body, frame);
            }
            catch (PyException ex)
            {
                int at = ex.Line > 0 ? ex.Line : it.Line;
                error = "Traceback (most recent call last):\n  File \"<simulator>\", line " + Math.Max(at, 1) + "\n" + ex.Kind + ": " + ex.Message;
            }
            catch (InvalidCastException) { error = "Traceback (most recent call last):\n  File \"<simulator>\"\nTypeError: unsupported operand"; }
            catch (OverflowException) { error = "Traceback (most recent call last):\n  File \"<simulator>\"\nOverflowError: number too large"; }
            return it.Out.ToString();
        }
    }

    internal enum Flow { Next, Break, Continue, Return }

    internal sealed class PyFrame
    {
        public Dictionary<string, object> L, G;
        public object Ret;
        public PyFrame(Dictionary<string, object> l, Dictionary<string, object> g) { L = l; G = g; }
    }

    internal sealed class PyTuple { public List<object> Items; public PyTuple(List<object> i) { Items = i; } }
    internal sealed class PyFile { public string Content; }
    internal sealed class PyBuiltin { public string Name; public Func<List<object>, Dictionary<string, object>, object> Fn; }
    internal sealed class PyFunc { public string Name; public List<string> Params; public List<Func<PyFrame, Flow>> Body; public PyInterp It; }

    internal sealed class PyInterp
    {
        public StringBuilder Out = new StringBuilder();
        public Func<string, string> ReadFile;
        public Dictionary<string, object> Globals = new Dictionary<string, object>();
        public int Steps, Depth, Line;
        public Dictionary<string, PyBuiltin> Builtins;

        public PyInterp() { Builtins = PyLib.Create(this); }

        public void Tick()
        {
            if (++Steps > MiniPython.MaxSteps) throw new PyException("RuntimeError", "the simulator stopped this program: it ran too many steps (possible infinite loop)", Line);
        }

        public void Print(string s)
        {
            if (Out.Length + s.Length + 1 > MiniPython.MaxOutput)
                throw new PyException("RuntimeError", "the simulator stopped this program: too much output", Line);
            Out.Append(s).Append('\n');
        }
    }

    internal enum TT { Num, Str, FStr, Name, Op, End }
    internal sealed class Tok { public TT Type; public string Text; public object Val; }
    internal sealed class SrcLine { public int Indent, No; public List<Tok> Toks; }

    internal sealed class PyParser
    {
        private readonly PyInterp _it;
        private List<Tok> _t;
        private int _p, _lineNo;

        public PyParser(PyInterp it) { _it = it; }

        // ---------------- lexing ----------------

        public static List<SrcLine> Split(string source)
        {
            var res = new List<SrcLine>();
            var raw = source.Replace("\r", "").Split('\n');
            for (int i = 0; i < raw.Length; i++)
            {
                string line = raw[i];
                int indent = 0, k = 0;
                while (k < line.Length && (line[k] == ' ' || line[k] == '\t')) { indent += line[k] == '\t' ? 4 : 1; k++; }
                var toks = Lex(line.Substring(k), i + 1);
                if (toks.Count == 0) continue;
                string head = toks[0].Type == TT.Name ? toks[0].Text : "";
                bool compound = head == "if" || head == "elif" || head == "else" || head == "for" || head == "while" || head == "def" || head == "with";
                if (compound) { res.Add(new SrcLine { Indent = indent, No = i + 1, Toks = toks }); continue; }
                // 'a = 1; print(a)' becomes two statements on the same line number
                var cur = new List<Tok>(); int depth = 0;
                foreach (var t in toks)
                {
                    if (t.Type == TT.Op && (t.Text == "(" || t.Text == "[" || t.Text == "{")) depth++;
                    if (t.Type == TT.Op && (t.Text == ")" || t.Text == "]" || t.Text == "}")) depth--;
                    if (t.Type == TT.Op && t.Text == ";" && depth == 0)
                    { if (cur.Count > 0) res.Add(new SrcLine { Indent = indent, No = i + 1, Toks = cur }); cur = new List<Tok>(); }
                    else cur.Add(t);
                }
                if (cur.Count > 0) res.Add(new SrcLine { Indent = indent, No = i + 1, Toks = cur });
            }
            return res;
        }

        private static readonly string[] TwoChar = { "**", "//", "==", "!=", "<=", ">=", "+=", "-=", "*=", "/=" };

        private static List<Tok> Lex(string s, int lineNo)
        {
            var list = new List<Tok>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == ' ' || c == '\t') { i++; continue; }
                if (c == '#') break;
                bool prefixF = false, prefixR = false;
                int q = i;
                if ((c == 'f' || c == 'F' || c == 'r' || c == 'R') && i + 1 < s.Length && (s[i + 1] == '"' || s[i + 1] == '\''))
                { prefixF = c == 'f' || c == 'F'; prefixR = !prefixF; q = i + 1; }
                if (s[q] == '"' || s[q] == '\'')
                {
                    char quote = s[q];
                    if (q + 2 < s.Length && s[q + 1] == quote && s[q + 2] == quote)
                        throw new PyException("SyntaxError", "triple-quoted strings are not supported in the simulator", lineNo);
                    var sb = new StringBuilder();
                    int j = q + 1;
                    bool closed = false;
                    while (j < s.Length)
                    {
                        char d = s[j];
                        if (d == quote) { closed = true; j++; break; }
                        if (d == '\\' && j + 1 < s.Length && !prefixR)
                        {
                            char e = s[j + 1]; j += 2;
                            sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == '\\' ? '\\' : e == '\'' ? '\'' : e == '"' ? '"' : e == '0' ? '\0' : '\\');
                            if (e != 'n' && e != 't' && e != '\\' && e != '\'' && e != '"' && e != '0') sb.Append(e);
                            continue;
                        }
                        sb.Append(d); j++;
                    }
                    if (!closed) throw new PyException("SyntaxError", "unterminated string literal", lineNo);
                    list.Add(new Tok { Type = prefixF ? TT.FStr : TT.Str, Text = sb.ToString(), Val = sb.ToString() });
                    i = j; continue;
                }
                if (char.IsDigit(c))
                {
                    int j = i; bool dot = false;
                    while (j < s.Length && (char.IsDigit(s[j]) || (s[j] == '.' && !dot && j + 1 < s.Length && char.IsDigit(s[j + 1])))) { if (s[j] == '.') dot = true; j++; }
                    string num = s.Substring(i, j - i);
                    object v;
                    if (dot) v = double.Parse(num, CultureInfo.InvariantCulture);
                    else { long l; if (!long.TryParse(num, NumberStyles.None, CultureInfo.InvariantCulture, out l)) throw new PyException("SyntaxError", "number too large", lineNo); v = l; }
                    list.Add(new Tok { Type = TT.Num, Text = num, Val = v });
                    i = j; continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    int j = i;
                    while (j < s.Length && (char.IsLetterOrDigit(s[j]) || s[j] == '_')) j++;
                    list.Add(new Tok { Type = TT.Name, Text = s.Substring(i, j - i) });
                    i = j; continue;
                }
                string two = i + 1 < s.Length ? s.Substring(i, 2) : "";
                if (Array.IndexOf(TwoChar, two) >= 0) { list.Add(new Tok { Type = TT.Op, Text = two }); i += 2; continue; }
                if ("+-*/%<>=()[]{},:.;".IndexOf(c) >= 0) { list.Add(new Tok { Type = TT.Op, Text = c.ToString() }); i++; continue; }
                throw new PyException("SyntaxError", "unsupported character '" + c + "'", lineNo);
            }
            return list;
        }

        // ---------------- blocks and statements ----------------

        public List<Func<PyFrame, Flow>> ParseBlock(List<SrcLine> lines, ref int idx, int indent)
        {
            var body = new List<Func<PyFrame, Flow>>();
            while (idx < lines.Count)
            {
                var ln = lines[idx];
                if (ln.Indent < indent) break;
                if (ln.Indent > indent) throw new PyException("IndentationError", "unexpected indent", ln.No);
                idx++;
                body.Add(ParseStatement(ln, lines, ref idx));
            }
            return body;
        }

        public static Flow RunBlock(List<Func<PyFrame, Flow>> body, PyFrame f)
        {
            foreach (var st in body) { var fl = st(f); if (fl != Flow.Next) return fl; }
            return Flow.Next;
        }

        private List<Func<PyFrame, Flow>> Body(SrcLine header, List<Tok> inline, List<SrcLine> lines, ref int idx)
        {
            if (inline.Count > 0)
            {
                var one = new SrcLine { Indent = header.Indent + 1, No = header.No, Toks = inline };
                int dummy = 0;
                return new List<Func<PyFrame, Flow>> { ParseStatement(one, new List<SrcLine>(), ref dummy) };
            }
            if (idx >= lines.Count || lines[idx].Indent <= header.Indent)
                throw new PyException("IndentationError", "expected an indented block", header.No);
            return ParseBlock(lines, ref idx, lines[idx].Indent);
        }

        private static int ColonAt(List<Tok> t)
        {
            int depth = 0;
            for (int i = 0; i < t.Count; i++)
            {
                string x = t[i].Type == TT.Op ? t[i].Text : "";
                if (x == "(" || x == "[" || x == "{") depth++;
                else if (x == ")" || x == "]" || x == "}") depth--;
                else if (x == ":" && depth == 0) return i;
            }
            return -1;
        }

        private static bool IsKw(Tok t, string kw) { return t.Type == TT.Name && t.Text == kw; }

        private Func<PyFrame, Flow> ParseStatement(SrcLine ln, List<SrcLine> lines, ref int idx)
        {
            var t = ln.Toks;
            int no = ln.No;
            string first = t[0].Type == TT.Name ? t[0].Text : "";
            Func<PyFrame, Flow> stmt;

            switch (first)
            {
                case "import":
                case "from":
                    throw new PyException("ImportError", "imports are disabled in the training simulator: no modules are available, only built-in functions", no);
                case "pass": stmt = f => Flow.Next; break;
                case "break": stmt = f => Flow.Break; break;
                case "continue": stmt = f => Flow.Continue; break;
                case "return":
                {
                    var e = t.Count > 1 ? Expr(t.GetRange(1, t.Count - 1), no) : (f => null);
                    stmt = f => { f.Ret = e(f); return Flow.Return; };
                    break;
                }
                case "if":
                {
                    var branches = new List<KeyValuePair<Func<PyFrame, object>, List<Func<PyFrame, Flow>>>>();
                    List<Func<PyFrame, Flow>> orelse = null;
                    int c = ColonAt(t);
                    if (c < 0) throw new PyException("SyntaxError", "expected ':'", no);
                    var cond = Expr(t.GetRange(1, c - 1), no);
                    branches.Add(new KeyValuePair<Func<PyFrame, object>, List<Func<PyFrame, Flow>>>(cond, Body(ln, t.GetRange(c + 1, t.Count - c - 1), lines, ref idx)));
                    while (idx < lines.Count && lines[idx].Indent == ln.Indent && lines[idx].Toks[0].Type == TT.Name && (lines[idx].Toks[0].Text == "elif" || lines[idx].Toks[0].Text == "else"))
                    {
                        var nl = lines[idx++];
                        int c2 = ColonAt(nl.Toks);
                        if (c2 < 0) throw new PyException("SyntaxError", "expected ':'", nl.No);
                        var rest = nl.Toks.GetRange(c2 + 1, nl.Toks.Count - c2 - 1);
                        if (nl.Toks[0].Text == "elif")
                        {
                            var cd = Expr(nl.Toks.GetRange(1, c2 - 1), nl.No);
                            branches.Add(new KeyValuePair<Func<PyFrame, object>, List<Func<PyFrame, Flow>>>(cd, Body(nl, rest, lines, ref idx)));
                        }
                        else { orelse = Body(nl, rest, lines, ref idx); break; }
                    }
                    stmt = f =>
                    {
                        foreach (var b in branches) if (PyLib.Truthy(b.Key(f))) return RunBlock(b.Value, f);
                        return orelse != null ? RunBlock(orelse, f) : Flow.Next;
                    };
                    break;
                }
                case "while":
                {
                    int c = ColonAt(t);
                    if (c < 0) throw new PyException("SyntaxError", "expected ':'", no);
                    var cond = Expr(t.GetRange(1, c - 1), no);
                    var body = Body(ln, t.GetRange(c + 1, t.Count - c - 1), lines, ref idx);
                    stmt = f =>
                    {
                        while (PyLib.Truthy(cond(f)))
                        {
                            _it.Tick();
                            var fl = RunBlock(body, f);
                            if (fl == Flow.Break) break;
                            if (fl == Flow.Return) return fl;
                        }
                        return Flow.Next;
                    };
                    break;
                }
                case "for":
                {
                    int c = ColonAt(t);
                    int inAt = t.FindIndex(x => IsKw(x, "in"));
                    if (c < 0 || inAt < 0 || inAt > c) throw new PyException("SyntaxError", "invalid 'for' statement", no);
                    var names = Names(t.GetRange(1, inAt - 1), no);
                    var iter = Expr(t.GetRange(inAt + 1, c - inAt - 1), no);
                    var body = Body(ln, t.GetRange(c + 1, t.Count - c - 1), lines, ref idx);
                    stmt = f =>
                    {
                        foreach (var item in PyLib.Iter(iter(f)))
                        {
                            _it.Tick();
                            PyLib.Unpack(f, names, item);
                            var fl = RunBlock(body, f);
                            if (fl == Flow.Break) break;
                            if (fl == Flow.Return) return fl;
                        }
                        return Flow.Next;
                    };
                    break;
                }
                case "with":
                {
                    int c = ColonAt(t);
                    int asAt = t.FindIndex(x => IsKw(x, "as"));
                    if (c < 0 || asAt < 0 || asAt > c) throw new PyException("SyntaxError", "use: with open(\"file\") as f:", no);
                    var ctx = Expr(t.GetRange(1, asAt - 1), no);
                    var names = Names(t.GetRange(asAt + 1, c - asAt - 1), no);
                    var body = Body(ln, t.GetRange(c + 1, t.Count - c - 1), lines, ref idx);
                    stmt = f => { PyLib.Unpack(f, names, ctx(f)); return RunBlock(body, f); };
                    break;
                }
                case "def":
                {
                    if (t.Count < 5 || t[1].Type != TT.Name || t[2].Text != "(") throw new PyException("SyntaxError", "invalid function definition", no);
                    int c = ColonAt(t);
                    int close = t.FindIndex(x => x.Type == TT.Op && x.Text == ")");
                    if (c < 0 || close < 0) throw new PyException("SyntaxError", "invalid function definition", no);
                    var ps = new List<string>();
                    foreach (var pt in t.GetRange(3, close - 3)) if (pt.Type == TT.Name) ps.Add(pt.Text);
                    var fn = new PyFunc { Name = t[1].Text, Params = ps, It = _it };
                    fn.Body = Body(ln, t.GetRange(c + 1, t.Count - c - 1), lines, ref idx);
                    stmt = f => { f.L[fn.Name] = fn; if (!ReferenceEquals(f.L, f.G)) f.G[fn.Name] = fn; return Flow.Next; };
                    break;
                }
                default:
                    stmt = Simple(t, no);
                    break;
            }
            return f => { _it.Line = no; _it.Tick(); return stmt(f); };
        }

        private Func<PyFrame, Flow> Simple(List<Tok> t, int no)
        {
            // find top-level '=' or augmented operator
            int depth = 0, at = -1;
            for (int i = 0; i < t.Count; i++)
            {
                if (t[i].Type != TT.Op) continue;
                string x = t[i].Text;
                if (x == "(" || x == "[" || x == "{") depth++;
                else if (x == ")" || x == "]" || x == "}") depth--;
                else if (depth == 0 && (x == "=" || x == "+=" || x == "-=" || x == "*=" || x == "/=")) { at = i; break; }
            }
            if (at < 0)
            {
                var e = Expr(t, no);
                return f => { e(f); return Flow.Next; };
            }
            string op = t[at].Text;
            var rhs = Expr(t.GetRange(at + 1, t.Count - at - 1), no);
            var lhs = t.GetRange(0, at);

            // name[index] = value
            if (lhs.Count >= 4 && lhs[0].Type == TT.Name && lhs[1].Text == "[" && lhs[lhs.Count - 1].Text == "]")
            {
                string nm = lhs[0].Text;
                var idxE = Expr(lhs.GetRange(2, lhs.Count - 3), no);
                return f =>
                {
                    var target = PyLib.Lookup(_it, f, nm);
                    var key = idxE(f);
                    object val = rhs(f);
                    if (op != "=") val = PyLib.Binary(op.Substring(0, 1), PyLib.GetItem(target, key), val);
                    PyLib.SetItem(target, key, val);
                    return Flow.Next;
                };
            }
            var names = Names(lhs, no);
            if (op != "=" && names.Count != 1) throw new PyException("SyntaxError", "invalid augmented assignment", no);
            return f =>
            {
                object val = rhs(f);
                if (op != "=") val = PyLib.Binary(op.Substring(0, 1), PyLib.Lookup(_it, f, names[0]), val);
                PyLib.Unpack(f, names, val);
                return Flow.Next;
            };
        }

        private static List<string> Names(List<Tok> t, int no)
        {
            var n = new List<string>();
            foreach (var x in t)
            {
                if (x.Type == TT.Name) n.Add(x.Text);
                else if (x.Type == TT.Op && (x.Text == "," || x.Text == "(" || x.Text == ")")) continue;
                else throw new PyException("SyntaxError", "cannot assign to this expression", no);
            }
            if (n.Count == 0) throw new PyException("SyntaxError", "missing name", no);
            return n;
        }

        // ---------------- expressions ----------------

        private Func<PyFrame, object> Expr(List<Tok> toks, int no)
        {
            var saveT = _t; int saveP = _p, saveL = _lineNo;
            _t = toks; _p = 0; _lineNo = no;
            try
            {
                var e = Tuple();
                if (_p < _t.Count) throw new PyException("SyntaxError", "invalid syntax near '" + _t[_p].Text + "'", no);
                return e;
            }
            finally { _t = saveT; _p = saveP; _lineNo = saveL; }
        }

        private Tok Peek { get { return _p < _t.Count ? _t[_p] : null; } }
        private bool IsOp(string s) { var k = Peek; return k != null && k.Type == TT.Op && k.Text == s; }
        private bool IsWord(string s) { var k = Peek; return k != null && k.Type == TT.Name && k.Text == s; }
        private void Need(string s) { if (!IsOp(s)) throw new PyException("SyntaxError", "expected '" + s + "'", _lineNo); _p++; }

        private Func<PyFrame, object> Tuple()
        {
            var first = Ternary();
            if (!IsOp(",")) return first;
            var items = new List<Func<PyFrame, object>> { first };
            while (IsOp(",")) { _p++; if (Peek == null || IsOp(")")) break; items.Add(Ternary()); }
            return f => new PyTuple(items.Select(i => i(f)).ToList());
        }

        private Func<PyFrame, object> Ternary()
        {
            var a = Or();
            if (!IsWord("if")) return a;
            _p++;
            var c = Or();
            if (!IsWord("else")) throw new PyException("SyntaxError", "expected 'else'", _lineNo);
            _p++;
            var b = Ternary();
            return f => PyLib.Truthy(c(f)) ? a(f) : b(f);
        }

        private Func<PyFrame, object> Or()
        {
            var a = And();
            while (IsWord("or")) { _p++; var l = a; var r = And(); a = f => { var x = l(f); return PyLib.Truthy(x) ? x : r(f); }; }
            return a;
        }

        private Func<PyFrame, object> And()
        {
            var a = Not();
            while (IsWord("and")) { _p++; var l = a; var r = Not(); a = f => { var x = l(f); return !PyLib.Truthy(x) ? x : r(f); }; }
            return a;
        }

        private Func<PyFrame, object> Not()
        {
            if (IsWord("not")) { _p++; var e = Not(); return f => !PyLib.Truthy(e(f)); }
            return Compare();
        }

        private Func<PyFrame, object> Compare()
        {
            var left = Add();
            var ops = new List<string>(); var rights = new List<Func<PyFrame, object>>();
            while (true)
            {
                string op = null;
                var k = Peek;
                if (k == null) break;
                if (k.Type == TT.Op && (k.Text == "==" || k.Text == "!=" || k.Text == "<" || k.Text == ">" || k.Text == "<=" || k.Text == ">=")) { op = k.Text; _p++; }
                else if (IsWord("in")) { op = "in"; _p++; }
                else if (IsWord("not") && _p + 1 < _t.Count && IsKw(_t[_p + 1], "in")) { op = "not in"; _p += 2; }
                else if (IsWord("is")) { _p++; if (IsWord("not")) { _p++; op = "is not"; } else op = "is"; }
                else break;
                ops.Add(op); rights.Add(Add());
            }
            if (ops.Count == 0) return left;
            return f =>
            {
                object a = left(f);
                for (int i = 0; i < ops.Count; i++)
                {
                    object b = rights[i](f);
                    if (!PyLib.Compare(ops[i], a, b)) return false;
                    a = b;
                }
                return true;
            };
        }

        private Func<PyFrame, object> Add()
        {
            var a = Mul();
            while (IsOp("+") || IsOp("-")) { string op = Peek.Text; _p++; var l = a; var r = Mul(); a = f => PyLib.Binary(op, l(f), r(f)); }
            return a;
        }

        private Func<PyFrame, object> Mul()
        {
            var a = Unary();
            while (IsOp("*") || IsOp("/") || IsOp("//") || IsOp("%")) { string op = Peek.Text; _p++; var l = a; var r = Unary(); a = f => PyLib.Binary(op, l(f), r(f)); }
            return a;
        }

        private Func<PyFrame, object> Unary()
        {
            if (IsOp("-")) { _p++; var e = Unary(); return f => PyLib.Binary("-", 0L, e(f)); }
            if (IsOp("+")) { _p++; return Unary(); }
            return Power();
        }

        private Func<PyFrame, object> Power()
        {
            var a = Postfix();
            if (IsOp("**")) { _p++; var r = Unary(); var l = a; return f => PyLib.Binary("**", l(f), r(f)); }
            return a;
        }

        private Func<PyFrame, object> Postfix()
        {
            var e = Atom();
            while (true)
            {
                if (IsOp("("))
                {
                    _p++;
                    var args = new List<Func<PyFrame, object>>(); var kw = new List<KeyValuePair<string, Func<PyFrame, object>>>();
                    ParseArgs(args, kw);
                    var callee = e; int no = _lineNo;
                    e = f => PyLib.Call(_it, callee(f), args.Select(a => a(f)).ToList(), kw.ToDictionary(k => k.Key, k => k.Value(f)), no);
                }
                else if (IsOp("["))
                {
                    _p++;
                    var target = e; int no = _lineNo;
                    Func<PyFrame, object> lo = null, hi = null, st = null; bool slice = false;
                    if (!IsOp(":")) lo = Ternary();
                    if (IsOp(":"))
                    {
                        slice = true; _p++;
                        if (!IsOp("]") && !IsOp(":")) hi = Ternary();
                        if (IsOp(":")) { _p++; if (!IsOp("]")) st = Ternary(); }
                    }
                    Need("]");
                    if (slice) e = f => PyLib.Slice(target(f), lo == null ? null : lo(f), hi == null ? null : hi(f), st == null ? null : st(f));
                    else e = f => { try { return PyLib.GetItem(target(f), lo(f)); } catch (PyException ex) { if (ex.Line == 0) ex.Line = no; throw; } };
                }
                else if (IsOp("."))
                {
                    _p++;
                    var nameTok = Peek;
                    if (nameTok == null || nameTok.Type != TT.Name) throw new PyException("SyntaxError", "expected a method name after '.'", _lineNo);
                    _p++;
                    string name = nameTok.Text; var target = e; int no = _lineNo;
                    if (!IsOp("(")) throw new PyException("AttributeError", "attributes are not supported; call a method like ." + name + "()", no);
                    _p++;
                    var args = new List<Func<PyFrame, object>>(); var kw = new List<KeyValuePair<string, Func<PyFrame, object>>>();
                    ParseArgs(args, kw);
                    e = f => PyLib.CallMethod(_it, target(f), name, args.Select(a => a(f)).ToList(), kw.ToDictionary(k => k.Key, k => k.Value(f)), no);
                }
                else break;
            }
            return e;
        }

        private void ParseArgs(List<Func<PyFrame, object>> args, List<KeyValuePair<string, Func<PyFrame, object>>> kw)
        {
            while (!IsOp(")"))
            {
                if (Peek == null) throw new PyException("SyntaxError", "missing ')'", _lineNo);
                if (Peek.Type == TT.Name && _p + 1 < _t.Count && _t[_p + 1].Type == TT.Op && _t[_p + 1].Text == "=")
                { string k = Peek.Text; _p += 2; kw.Add(new KeyValuePair<string, Func<PyFrame, object>>(k, Ternary())); }
                else args.Add(Ternary());
                if (IsOp(",")) _p++; else break;
            }
            Need(")");
        }

        private Func<PyFrame, object> Atom()
        {
            var k = Peek;
            if (k == null) throw new PyException("SyntaxError", "unexpected end of line", _lineNo);
            int no = _lineNo;
            switch (k.Type)
            {
                case TT.Num: _p++; { object v = k.Val; return f => v; }
                case TT.Str: _p++; { object v = k.Val; return f => v; }
                case TT.FStr: _p++; return FString((string)k.Val, no);
                case TT.Name:
                    _p++;
                    switch (k.Text)
                    {
                        case "True": return f => true;
                        case "False": return f => false;
                        case "None": return f => null;
                    }
                    { string n = k.Text; return f => PyLib.Lookup(_it, f, n); }
                case TT.Op:
                    if (k.Text == "(")
                    {
                        _p++;
                        if (IsOp(")")) { _p++; return f => new PyTuple(new List<object>()); }
                        var inner = Tuple();
                        Need(")");
                        return inner;
                    }
                    if (k.Text == "[")
                    {
                        _p++;
                        if (IsOp("]")) { _p++; return f => new List<object>(); }
                        var first = Ternary();
                        if (IsWord("for"))
                        {
                            _p++;
                            var names = new List<string>();
                            while (Peek != null && Peek.Type == TT.Name && !IsWord("in")) { names.Add(Peek.Text); _p++; if (IsOp(",")) _p++; }
                            if (!IsWord("in")) throw new PyException("SyntaxError", "invalid comprehension", no);
                            _p++;
                            var iter = Or();
                            Func<PyFrame, object> cond = null;
                            if (IsWord("if")) { _p++; cond = Or(); }
                            Need("]");
                            return f =>
                            {
                                var res = new List<object>();
                                foreach (var item in PyLib.Iter(iter(f)))
                                {
                                    _it.Tick();
                                    PyLib.Unpack(f, names, item);
                                    if (cond == null || PyLib.Truthy(cond(f))) res.Add(first(f));
                                    if (res.Count > MiniPython.MaxItems) throw new PyException("MemoryError", "list too large", no);
                                }
                                return res;
                            };
                        }
                        var items = new List<Func<PyFrame, object>> { first };
                        while (IsOp(",")) { _p++; if (IsOp("]")) break; items.Add(Ternary()); }
                        Need("]");
                        return f => items.Select(i => i(f)).ToList();
                    }
                    if (k.Text == "{")
                    {
                        _p++;
                        var keys = new List<Func<PyFrame, object>>(); var vals = new List<Func<PyFrame, object>>();
                        while (!IsOp("}"))
                        {
                            if (Peek == null) throw new PyException("SyntaxError", "missing '}'", no);
                            keys.Add(Ternary()); Need(":"); vals.Add(Ternary());
                            if (IsOp(",")) _p++; else break;
                        }
                        Need("}");
                        return f => { var d = new Dictionary<object, object>(new PyKeyComparer()); for (int i = 0; i < keys.Count; i++) d[keys[i](f)] = vals[i](f); return d; };
                    }
                    break;
            }
            throw new PyException("SyntaxError", "invalid syntax near '" + k.Text + "'", no);
        }

        private Func<PyFrame, object> FString(string text, int no)
        {
            var parts = new List<Func<PyFrame, string>>();
            var lit = new StringBuilder();
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '{' && i + 1 < text.Length && text[i + 1] == '{') { lit.Append('{'); i += 2; continue; }
                if (c == '}' && i + 1 < text.Length && text[i + 1] == '}') { lit.Append('}'); i += 2; continue; }
                if (c == '{')
                {
                    int depth = 1, j = i + 1;
                    while (j < text.Length && depth > 0) { if (text[j] == '{') depth++; else if (text[j] == '}') depth--; j++; }
                    if (depth != 0) throw new PyException("SyntaxError", "f-string: expecting '}'", no);
                    string inner = text.Substring(i + 1, j - i - 2);
                    string spec = null;
                    int colon = inner.LastIndexOf(':');
                    if (colon > 0) { spec = inner.Substring(colon + 1); inner = inner.Substring(0, colon); }
                    if (lit.Length > 0) { string l = lit.ToString(); parts.Add(f => l); lit.Clear(); }
                    var e = Expr(Lex(inner, no), no);
                    string sp = spec;
                    parts.Add(f => PyLib.FormatValue(e(f), sp));
                    i = j; continue;
                }
                lit.Append(c); i++;
            }
            if (lit.Length > 0) { string l = lit.ToString(); parts.Add(f => l); }
            return f => string.Concat(parts.Select(p => p(f)));
        }
    }

    internal sealed class PyKeyComparer : IEqualityComparer<object>
    {
        public new bool Equals(object a, object b) { return PyLib.Eq(a, b); }
        public int GetHashCode(object o)
        {
            if (o == null) return 0;
            if (o is bool) return ((bool)o ? 1 : 0).GetHashCode();
            if (o is long) return ((long)o).GetHashCode();
            if (o is double) { double d = (double)o; return d == Math.Floor(d) && Math.Abs(d) < 9e15 ? ((long)d).GetHashCode() : d.GetHashCode(); }
            if (o is string) return o.GetHashCode();
            if (o is PyTuple) return ((PyTuple)o).Items.Aggregate(17, (h, x) => h * 31 + GetHashCode(x));
            return 1;
        }
    }
}
