using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ZeroDay.Engine.Core
{
    /// <summary>Runtime support for MiniPython: values, operators, built-in functions and methods.</summary>
    internal static class PyLib
    {
        private static PyException Err(string kind, string msg) { return new PyException(kind, msg); }

        // ---------------- truth, equality, ordering ----------------

        public static bool Truthy(object o)
        {
            if (o == null) return false;
            if (o is bool) return (bool)o;
            if (o is long) return (long)o != 0;
            if (o is double) return (double)o != 0;
            if (o is string) return ((string)o).Length > 0;
            var l = o as List<object>; if (l != null) return l.Count > 0;
            var t = o as PyTuple; if (t != null) return t.Items.Count > 0;
            var d = o as Dictionary<object, object>; if (d != null) return d.Count > 0;
            return true;
        }

        private static bool IsNum(object o) { return o is long || o is double || o is bool; }
        private static double D(object o) { return o is bool ? ((bool)o ? 1 : 0) : o is long ? (long)o : (double)o; }
        private static bool IsInt(object o) { return o is long || o is bool; }
        private static long I(object o) { return o is bool ? ((bool)o ? 1L : 0L) : (long)o; }

        public static bool Eq(object a, object b)
        {
            if (a == null || b == null) return a == null && b == null;
            if (IsNum(a) && IsNum(b)) return IsInt(a) && IsInt(b) ? I(a) == I(b) : D(a) == D(b);
            var sa = a as string; if (sa != null) return b is string && sa == (string)b;
            var la = AsSeq(a); var lb = AsSeq(b);
            if (la != null && lb != null && (a is PyTuple) == (b is PyTuple))
            {
                if (la.Count != lb.Count) return false;
                for (int i = 0; i < la.Count; i++) if (!Eq(la[i], lb[i])) return false;
                return true;
            }
            var da = a as Dictionary<object, object>; var db = b as Dictionary<object, object>;
            if (da != null && db != null)
            {
                if (da.Count != db.Count) return false;
                foreach (var kv in da) { object v; if (!db.TryGetValue(kv.Key, out v) || !Eq(kv.Value, v)) return false; }
                return true;
            }
            return ReferenceEquals(a, b);
        }

        private static int Order(object a, object b)
        {
            if (IsNum(a) && IsNum(b)) return IsInt(a) && IsInt(b) ? I(a).CompareTo(I(b)) : D(a).CompareTo(D(b));
            if (a is string && b is string) return string.CompareOrdinal((string)a, (string)b);
            var la = AsSeq(a); var lb = AsSeq(b);
            if (la != null && lb != null)
            {
                for (int i = 0; i < Math.Min(la.Count, lb.Count); i++) { int c = Order(la[i], lb[i]); if (c != 0) return c; }
                return la.Count.CompareTo(lb.Count);
            }
            throw Err("TypeError", "'<' not supported between instances of '" + TypeName(a) + "' and '" + TypeName(b) + "'");
        }

        public static bool Compare(string op, object a, object b)
        {
            switch (op)
            {
                case "==": return Eq(a, b);
                case "!=": return !Eq(a, b);
                case "<": return Order(a, b) < 0;
                case ">": return Order(a, b) > 0;
                case "<=": return Order(a, b) <= 0;
                case ">=": return Order(a, b) >= 0;
                case "is": return a == null ? b == null : (b != null && (ReferenceEquals(a, b) || (a is bool && b is bool && (bool)a == (bool)b)));
                case "is not": return !Compare("is", a, b);
                case "in": return Contains(b, a);
                case "not in": return !Contains(b, a);
            }
            throw Err("SyntaxError", "unknown operator " + op);
        }

        private static bool Contains(object container, object item)
        {
            var s = container as string;
            if (s != null) { if (!(item is string)) throw Err("TypeError", "'in <string>' requires string as left operand"); return s.IndexOf((string)item, StringComparison.Ordinal) >= 0; }
            var d = container as Dictionary<object, object>;
            if (d != null) return d.ContainsKey(item);
            var seq = AsSeq(container);
            if (seq != null) return seq.Any(x => Eq(x, item));
            throw Err("TypeError", "argument of type '" + TypeName(container) + "' is not iterable");
        }

        // ---------------- names, iteration, unpacking ----------------

        public static object Lookup(PyInterp it, PyFrame f, string name)
        {
            object v;
            if (f.L.TryGetValue(name, out v)) return v;
            if (f.G.TryGetValue(name, out v)) return v;
            PyBuiltin b;
            if (it.Builtins.TryGetValue(name, out b)) return b;
            throw new PyException("NameError", "name '" + name + "' is not defined", it.Line);
        }

        public static List<object> AsSeq(object o)
        {
            var l = o as List<object>; if (l != null) return l;
            var t = o as PyTuple; return t != null ? t.Items : null;
        }

        public static IEnumerable<object> Iter(object o)
        {
            var s = o as string;
            if (s != null) return s.Select(c => (object)c.ToString());
            var seq = AsSeq(o); if (seq != null) return seq.ToList();
            var d = o as Dictionary<object, object>; if (d != null) return d.Keys.ToList();
            var file = o as PyFile; if (file != null) return TextUtil.Lines(file.Content).Select(x => (object)(x + "\n")).ToList();
            throw Err("TypeError", "'" + TypeName(o) + "' object is not iterable");
        }

        public static void Unpack(PyFrame f, List<string> names, object value)
        {
            if (names.Count == 1) { f.L[names[0]] = value; return; }
            var items = Iter(value).ToList();
            if (items.Count != names.Count) throw Err("ValueError", "cannot unpack " + items.Count + " values into " + names.Count + " names");
            for (int i = 0; i < names.Count; i++) f.L[names[i]] = items[i];
        }

        // ---------------- arithmetic ----------------

        public static object Binary(string op, object a, object b)
        {
            try
            {
                if (op == "+")
                {
                    if (a is string && b is string) return Cap((string)a + (string)b);
                    var la = a as List<object>; var lb = b as List<object>;
                    if (la != null && lb != null) return la.Concat(lb).ToList();
                    var ta = a as PyTuple; var tb = b as PyTuple;
                    if (ta != null && tb != null) return new PyTuple(ta.Items.Concat(tb.Items).ToList());
                }
                if (op == "*")
                {
                    if (a is string && IsInt(b)) return Rep((string)a, I(b));
                    if (b is string && IsInt(a)) return Rep((string)b, I(a));
                    var la = a as List<object>;
                    if (la != null && IsInt(b)) { var r = new List<object>(); for (long i = 0; i < I(b); i++) { r.AddRange(la); if (r.Count > MiniPython.MaxItems) throw Err("MemoryError", "list too large"); } return r; }
                }
                if (op == "%" && a is string) throw Err("TypeError", "string formatting with % is not supported; use an f-string");
                if (!IsNum(a) || !IsNum(b))
                    throw Err("TypeError", "unsupported operand type(s) for " + op + ": '" + TypeName(a) + "' and '" + TypeName(b) + "'");
                bool ints = IsInt(a) && IsInt(b);
                switch (op)
                {
                    case "+": return ints ? (object)checked(I(a) + I(b)) : D(a) + D(b);
                    case "-": return ints ? (object)checked(I(a) - I(b)) : D(a) - D(b);
                    case "*": return ints ? (object)checked(I(a) * I(b)) : D(a) * D(b);
                    case "/": if (D(b) == 0) throw Err("ZeroDivisionError", "division by zero"); return D(a) / D(b);
                    case "//":
                        if (D(b) == 0) throw Err("ZeroDivisionError", "integer division or modulo by zero");
                        if (ints) { long x = I(a), y = I(b), q = x / y; if ((x % y != 0) && ((x < 0) != (y < 0))) q--; return q; }
                        return Math.Floor(D(a) / D(b));
                    case "%":
                        if (D(b) == 0) throw Err("ZeroDivisionError", "integer division or modulo by zero");
                        if (ints) { long x = I(a), y = I(b), m = x % y; if (m != 0 && ((m < 0) != (y < 0))) m += y; return m; }
                        { double x = D(a), y = D(b), m = x % y; if (m != 0 && ((m < 0) != (y < 0))) m += y; return m; }
                    case "**":
                        if (ints && I(b) >= 0)
                        {
                            long r = 1, bs = I(a);
                            for (long i = 0; i < I(b); i++) { r = checked(r * bs); if (i > 200) throw Err("OverflowError", "exponent too large"); }
                            return r;
                        }
                        return Math.Pow(D(a), D(b));
                }
            }
            catch (OverflowException) { throw Err("OverflowError", "integer result too large for the simulator"); }
            throw Err("SyntaxError", "unknown operator " + op);
        }

        private static string Cap(string s)
        {
            if (s.Length > MiniPython.MaxItems) throw Err("MemoryError", "string too large");
            return s;
        }

        private static string Rep(string s, long n)
        {
            if (n <= 0) return "";
            if ((long)s.Length * n > MiniPython.MaxItems) throw Err("MemoryError", "string too large");
            var sb = new StringBuilder(); for (long i = 0; i < n; i++) sb.Append(s); return sb.ToString();
        }

        // ---------------- indexing ----------------

        public static object GetItem(object target, object key)
        {
            var d = target as Dictionary<object, object>;
            if (d != null)
            {
                object v; if (d.TryGetValue(key, out v)) return v;
                throw Err("KeyError", Repr(key));
            }
            if (!IsInt(key)) throw Err("TypeError", "indices must be integers, not " + TypeName(key));
            long i = I(key);
            var s = target as string;
            if (s != null) { if (i < 0) i += s.Length; if (i < 0 || i >= s.Length) throw Err("IndexError", "string index out of range"); return s[(int)i].ToString(); }
            var seq = AsSeq(target);
            if (seq != null) { if (i < 0) i += seq.Count; if (i < 0 || i >= seq.Count) throw Err("IndexError", "list index out of range"); return seq[(int)i]; }
            throw Err("TypeError", "'" + TypeName(target) + "' object is not subscriptable");
        }

        public static void SetItem(object target, object key, object value)
        {
            var d = target as Dictionary<object, object>;
            if (d != null) { d[key] = value; return; }
            var l = target as List<object>;
            if (l != null)
            {
                if (!IsInt(key)) throw Err("TypeError", "list indices must be integers");
                long i = I(key); if (i < 0) i += l.Count;
                if (i < 0 || i >= l.Count) throw Err("IndexError", "list assignment index out of range");
                l[(int)i] = value; return;
            }
            throw Err("TypeError", "'" + TypeName(target) + "' object does not support item assignment");
        }

        public static object Slice(object target, object lo, object hi, object step)
        {
            long st = step == null ? 1 : I(step);
            if (st == 0) throw Err("ValueError", "slice step cannot be zero");
            var s = target as string; var seq = AsSeq(target);
            int n = s != null ? s.Length : seq != null ? seq.Count : -1;
            if (n < 0) throw Err("TypeError", "'" + TypeName(target) + "' object is not subscriptable");
            long a, b;
            if (st > 0)
            {
                a = lo == null ? 0 : Clamp(I(lo), n, 0, n); b = hi == null ? n : Clamp(I(hi), n, 0, n);
            }
            else
            {
                a = lo == null ? n - 1 : Clamp(I(lo), n, -1, n - 1); b = hi == null ? -1 : Clamp(I(hi), n, -1, n - 1);
            }
            var idx = new List<int>();
            for (long i = a; st > 0 ? i < b : i > b; i += st) idx.Add((int)i);
            if (s != null) return new string(idx.Select(i => s[i]).ToArray());
            var items = idx.Select(i => seq[i]).ToList();
            return target is PyTuple ? (object)new PyTuple(items) : items;
        }

        private static long Clamp(long i, int n, long min, long max) { if (i < 0) i += n; return Math.Max(min, Math.Min(max, i)); }

        // ---------------- display ----------------

        public static string TypeName(object o)
        {
            if (o == null) return "NoneType";
            if (o is bool) return "bool"; if (o is long) return "int"; if (o is double) return "float"; if (o is string) return "str";
            if (o is List<object>) return "list"; if (o is PyTuple) return "tuple"; if (o is Dictionary<object, object>) return "dict";
            if (o is PyFile) return "file"; return "function";
        }

        public static string Str(object o)
        {
            if (o == null) return "None";
            if (o is bool) return (bool)o ? "True" : "False";
            if (o is long) return ((long)o).ToString(CultureInfo.InvariantCulture);
            if (o is double) return DoubleStr((double)o);
            var s = o as string; if (s != null) return s;
            return Repr(o);
        }

        public static string DoubleStr(double d)
        {
            if (double.IsNaN(d)) return "nan";
            if (double.IsInfinity(d)) return d > 0 ? "inf" : "-inf";
            if (d == Math.Floor(d) && Math.Abs(d) < 1e16) return d.ToString("0.0", CultureInfo.InvariantCulture);
            return d.ToString("R", CultureInfo.InvariantCulture);
        }

        public static string Repr(object o)
        {
            var s = o as string;
            if (s != null) return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\n", "\\n").Replace("\t", "\\t") + "'";
            var l = o as List<object>; if (l != null) return "[" + string.Join(", ", l.Select(Repr)) + "]";
            var t = o as PyTuple; if (t != null) return "(" + string.Join(", ", t.Items.Select(Repr)) + (t.Items.Count == 1 ? ",)" : ")");
            var d = o as Dictionary<object, object>; if (d != null) return "{" + string.Join(", ", d.Select(kv => Repr(kv.Key) + ": " + Repr(kv.Value))) + "}";
            if (o is PyFile) return "<file>"; if (o is PyFunc) return "<function " + ((PyFunc)o).Name + ">"; if (o is PyBuiltin) return "<built-in function " + ((PyBuiltin)o).Name + ">";
            return Str(o);
        }

        /// <summary>f-string format spec: width/alignment, .Nf, d, and a thousands comma. Unknown specs are an error, never ignored.</summary>
        public static string FormatValue(object v, string spec)
        {
            if (string.IsNullOrEmpty(spec)) return Str(v);
            char align = v is string ? '<' : '>', fill = ' ';
            int p = 0;
            if (spec.Length >= 2 && (spec[1] == '<' || spec[1] == '>' || spec[1] == '^')) { fill = spec[0]; align = spec[1]; p = 2; }
            else if (spec[0] == '<' || spec[0] == '>' || spec[0] == '^') { align = spec[0]; p = 1; }
            bool zero = false;
            if (p < spec.Length && spec[p] == '0' && p + 1 < spec.Length) { zero = true; p++; }
            int width = 0; while (p < spec.Length && char.IsDigit(spec[p])) width = width * 10 + (spec[p++] - '0');
            bool comma = p < spec.Length && spec[p] == ','; if (comma) p++;
            int prec = -1;
            if (p < spec.Length && spec[p] == '.') { p++; prec = 0; while (p < spec.Length && char.IsDigit(spec[p])) prec = prec * 10 + (spec[p++] - '0'); }
            string type = p < spec.Length ? spec.Substring(p) : "";
            string body;
            if (type == "f") { if (!IsNum(v)) throw Err("ValueError", "format 'f' needs a number"); body = D(v).ToString((comma ? "N" : "F") + (prec < 0 ? 6 : prec), CultureInfo.InvariantCulture); }
            else if (type == "d") { if (!IsInt(v)) throw Err("ValueError", "format 'd' needs an integer"); body = comma ? I(v).ToString("N0", CultureInfo.InvariantCulture) : I(v).ToString(CultureInfo.InvariantCulture); }
            else if (type == "" || type == "s") body = comma && IsInt(v) ? I(v).ToString("N0", CultureInfo.InvariantCulture) : Str(v);
            else throw Err("ValueError", "unsupported format spec '" + spec + "'");
            if (zero && IsNum(v)) { fill = '0'; align = '>'; }
            if (body.Length >= width) return body;
            int pad = width - body.Length;
            if (align == '<') return body + new string(fill, pad);
            if (align == '^') return new string(fill, pad / 2) + body + new string(fill, pad - pad / 2);
            return new string(fill, pad) + body;
        }

        // ---------------- calling ----------------

        public static object Call(PyInterp it, object callee, List<object> args, Dictionary<string, object> kw, int line)
        {
            it.Line = line;
            var b = callee as PyBuiltin;
            if (b != null) return b.Fn(args, kw);
            var fn = callee as PyFunc;
            if (fn != null)
            {
                if (args.Count != fn.Params.Count) throw new PyException("TypeError", fn.Name + "() takes " + fn.Params.Count + " argument(s) but " + args.Count + " were given", line);
                if (++it.Depth > MiniPython.MaxDepth) { it.Depth--; throw new PyException("RecursionError", "maximum recursion depth exceeded", line); }
                try
                {
                    var locals = new Dictionary<string, object>();
                    for (int i = 0; i < args.Count; i++) locals[fn.Params[i]] = args[i];
                    var frame = new PyFrame(locals, it.Globals);
                    PyParser.RunBlock(fn.Body, frame);
                    return frame.Ret;
                }
                finally { it.Depth--; }
            }
            throw new PyException("TypeError", "'" + TypeName(callee) + "' object is not callable", line);
        }

        private static void Arity(string name, List<object> a, int min, int max)
        {
            if (a.Count < min || a.Count > max)
                throw Err("TypeError", name + "() takes " + (min == max ? min.ToString() : min + " to " + max) + " argument(s) but " + a.Count + " were given");
        }

        private static string S(object o, string what) { var s = o as string; if (s == null) throw Err("TypeError", what + " must be str, not " + TypeName(o)); return s; }

        public static Dictionary<string, PyBuiltin> Create(PyInterp it)
        {
            var m = new Dictionary<string, PyBuiltin>();
            Action<string, Func<List<object>, Dictionary<string, object>, object>> add = (n, fn) => m[n] = new PyBuiltin { Name = n, Fn = fn };

            add("print", (a, k) =>
            {
                string sep = k.ContainsKey("sep") ? Str(k["sep"]) : " ", end = k.ContainsKey("end") ? Str(k["end"]) : "\n";
                string text = string.Join(sep, a.Select(Str));
                if (end == "\n") it.Print(text);
                else { if (it.Out.Length + text.Length + end.Length > MiniPython.MaxOutput) throw Err("RuntimeError", "the simulator stopped this program: too much output"); it.Out.Append(text).Append(end); }
                return null;
            });
            add("len", (a, k) =>
            {
                Arity("len", a, 1, 1);
                var s = a[0] as string; if (s != null) return (long)s.Length;
                var q = AsSeq(a[0]); if (q != null) return (long)q.Count;
                var d = a[0] as Dictionary<object, object>; if (d != null) return (long)d.Count;
                throw Err("TypeError", "object of type '" + TypeName(a[0]) + "' has no len()");
            });
            add("range", (a, k) =>
            {
                Arity("range", a, 1, 3);
                foreach (var x in a) if (!IsInt(x)) throw Err("TypeError", "range() arguments must be integers");
                long start = a.Count == 1 ? 0 : I(a[0]), stop = a.Count == 1 ? I(a[0]) : I(a[1]), step = a.Count == 3 ? I(a[2]) : 1;
                if (step == 0) throw Err("ValueError", "range() step must not be zero");
                var r = new List<object>();
                for (long i = start; step > 0 ? i < stop : i > stop; i += step) { r.Add(i); if (r.Count > MiniPython.MaxItems) throw Err("MemoryError", "range too large for the simulator"); }
                return r;
            });
            add("str", (a, k) => { Arity("str", a, 0, 1); return a.Count == 0 ? "" : Str(a[0]); });
            add("repr", (a, k) => { Arity("repr", a, 1, 1); return Repr(a[0]); });
            add("int", (a, k) =>
            {
                Arity("int", a, 1, 1);
                var s = a[0] as string;
                if (s != null) { long v; if (long.TryParse(s.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) return v; throw Err("ValueError", "invalid literal for int() with base 10: " + Repr(s)); }
                if (a[0] is double) return (long)Math.Truncate((double)a[0]);
                if (IsInt(a[0])) return I(a[0]);
                throw Err("TypeError", "int() argument must be a string or a number, not '" + TypeName(a[0]) + "'");
            });
            add("float", (a, k) =>
            {
                Arity("float", a, 1, 1);
                var s = a[0] as string;
                if (s != null) { double v; if (double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v; throw Err("ValueError", "could not convert string to float: " + Repr(s)); }
                if (IsNum(a[0])) return D(a[0]);
                throw Err("TypeError", "float() argument must be a string or a number");
            });
            add("bool", (a, k) => { Arity("bool", a, 0, 1); return a.Count == 1 && Truthy(a[0]); });
            add("list", (a, k) => { Arity("list", a, 0, 1); return a.Count == 0 ? new List<object>() : Iter(a[0]).ToList(); });
            add("abs", (a, k) => { Arity("abs", a, 1, 1); if (!IsNum(a[0])) throw Err("TypeError", "bad operand type for abs()"); return IsInt(a[0]) ? (object)Math.Abs(I(a[0])) : Math.Abs(D(a[0])); });
            add("sum", (a, k) => { Arity("sum", a, 1, 2); object t = a.Count == 2 ? a[1] : 0L; foreach (var x in Iter(a[0])) t = Binary("+", t, x); return t; });
            add("min", (a, k) => Extreme(a, -1));
            add("max", (a, k) => Extreme(a, 1));
            add("sorted", (a, k) =>
            {
                Arity("sorted", a, 1, 1);
                var l = Iter(a[0]).ToList();
                var sorted = l.Select((x, i) => new KeyValuePair<object, int>(x, i)).ToList();
                sorted.Sort((x, y) => { int c = Order(x.Key, y.Key); return c != 0 ? c : x.Value.CompareTo(y.Value); });
                var r = sorted.Select(x => x.Key).ToList();
                if (k.ContainsKey("reverse") && Truthy(k["reverse"])) r.Reverse();
                return r;
            });
            add("reversed", (a, k) => { Arity("reversed", a, 1, 1); var l = Iter(a[0]).ToList(); l.Reverse(); return l; });
            add("enumerate", (a, k) =>
            {
                Arity("enumerate", a, 1, 2); long start = a.Count == 2 ? I(a[1]) : 0;
                return Iter(a[0]).Select((x, i) => (object)new PyTuple(new List<object> { start + i, x })).ToList();
            });
            add("zip", (a, k) =>
            {
                var lists = a.Select(x => Iter(x).ToList()).ToList();
                int n = lists.Count == 0 ? 0 : lists.Min(l => l.Count);
                var r = new List<object>(); for (int i = 0; i < n; i++) r.Add(new PyTuple(lists.Select(l => l[i]).ToList())); return r;
            });
            add("any", (a, k) => { Arity("any", a, 1, 1); return Iter(a[0]).Any(Truthy); });
            add("all", (a, k) => { Arity("all", a, 1, 1); return Iter(a[0]).All(Truthy); });
            add("round", (a, k) =>
            {
                Arity("round", a, 1, 2); if (!IsNum(a[0])) throw Err("TypeError", "round() needs a number");
                if (a.Count == 1) return (long)Math.Round(D(a[0]), MidpointRounding.ToEven);
                return Math.Round(D(a[0]), (int)Math.Max(0, Math.Min(15, I(a[1]))), MidpointRounding.ToEven);
            });
            add("ord", (a, k) => { Arity("ord", a, 1, 1); var s = S(a[0], "ord() argument"); if (s.Length != 1) throw Err("TypeError", "ord() expected a character"); return (long)s[0]; });
            add("chr", (a, k) => { Arity("chr", a, 1, 1); long c = I(a[0]); if (c < 0 || c > 0xFFFF) throw Err("ValueError", "chr() arg not in range"); return ((char)c).ToString(); });
            add("type", (a, k) => { Arity("type", a, 1, 1); return "<class '" + TypeName(a[0]) + "'>"; });
            add("open", (a, k) =>
            {
                Arity("open", a, 1, 2);
                string path = S(a[0], "open() path");
                string mode = a.Count == 2 ? S(a[1], "open() mode") : "r";
                if (mode != "r") throw Err("PermissionError", "the simulator only allows reading files (mode 'r')");
                if (it.ReadFile == null) throw Err("PermissionError", "no files are available here");
                return new PyFile { Content = it.ReadFile(path) };
            });
            add("input", (a, k) => { throw Err("RuntimeError", "input() is not available; put your values in the program or read them from a file"); });
            return m;
        }

        private static object Extreme(List<object> a, int dir)
        {
            var items = a.Count == 1 ? Iter(a[0]).ToList() : a;
            if (items.Count == 0) throw Err("ValueError", (dir < 0 ? "min" : "max") + "() arg is an empty sequence");
            object best = items[0];
            foreach (var x in items.Skip(1)) if (Order(x, best) * dir > 0) best = x;
            return best;
        }

        public static object CallMethod(PyInterp it, object target, string name, List<object> a, Dictionary<string, object> kw, int line)
        {
            it.Line = line; it.Tick();
            var s = target as string;
            if (s != null) return StrMethod(s, name, a, line);
            var l = target as List<object>;
            if (l != null) return ListMethod(l, name, a, kw, line);
            var d = target as Dictionary<object, object>;
            if (d != null) return DictMethod(d, name, a, line);
            var f = target as PyFile;
            if (f != null)
            {
                if (name == "read") return f.Content;
                if (name == "readlines") return Iter(f).ToList();
                if (name == "close") return null;
            }
            throw new PyException("AttributeError", "'" + TypeName(target) + "' object has no method '" + name + "'", line);
        }

        private static object StrMethod(string s, string name, List<object> a, int line)
        {
            switch (name)
            {
                case "upper": return s.ToUpperInvariant();
                case "lower": return s.ToLowerInvariant();
                case "title": return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());
                case "capitalize": return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();
                case "strip": return a.Count == 0 ? s.Trim() : s.Trim(S(a[0], "strip()").ToCharArray());
                case "lstrip": return a.Count == 0 ? s.TrimStart() : s.TrimStart(S(a[0], "lstrip()").ToCharArray());
                case "rstrip": return a.Count == 0 ? s.TrimEnd() : s.TrimEnd(S(a[0], "rstrip()").ToCharArray());
                case "splitlines": return TextUtil.Lines(s).Select(x => (object)x).ToList();
                case "split":
                {
                    if (a.Count == 0 || a[0] == null) return s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Select(x => (object)x).ToList();
                    string sep = S(a[0], "split() separator");
                    if (sep.Length == 0) throw new PyException("ValueError", "empty separator", line);
                    return s.Split(new[] { sep }, StringSplitOptions.None).Select(x => (object)x).ToList();
                }
                case "startswith": return s.StartsWith(S(a[0], "startswith() argument"), StringComparison.Ordinal);
                case "endswith": return s.EndsWith(S(a[0], "endswith() argument"), StringComparison.Ordinal);
                case "replace": if (a.Count != 2) throw new PyException("TypeError", "replace() takes 2 arguments", line); { string o = S(a[0], "replace() old"); if (o.Length == 0) throw new PyException("ValueError", "empty pattern", line); return Cap(s.Replace(o, S(a[1], "replace() new"))); }
                case "find": return (long)s.IndexOf(S(a[0], "find() argument"), StringComparison.Ordinal);
                case "count": { string sub = S(a[0], "count() argument"); if (sub.Length == 0) return (long)s.Length + 1; long c = 0; int i = 0; while ((i = s.IndexOf(sub, i, StringComparison.Ordinal)) >= 0) { c++; i += sub.Length; } return c; }
                case "join": return Cap(string.Join(s, Iter(a[0]).Select(x => S(x, "join() item"))));
                case "isdigit": return s.Length > 0 && s.All(char.IsDigit);
                case "isalpha": return s.Length > 0 && s.All(char.IsLetter);
            }
            throw new PyException("AttributeError", "'str' object has no method '" + name + "'", line);
        }

        private static object ListMethod(List<object> l, string name, List<object> a, Dictionary<string, object> kw, int line)
        {
            switch (name)
            {
                case "append": if (a.Count != 1) throw new PyException("TypeError", "append() takes 1 argument", line); if (l.Count >= MiniPython.MaxItems) throw new PyException("MemoryError", "list too large", line); l.Add(a[0]); return null;
                case "extend": l.AddRange(Iter(a[0])); if (l.Count > MiniPython.MaxItems) throw new PyException("MemoryError", "list too large", line); return null;
                case "insert": { long i = I(a[0]); if (i < 0) i += l.Count; l.Insert((int)Math.Max(0, Math.Min(l.Count, i)), a[1]); return null; }
                case "pop":
                {
                    if (l.Count == 0) throw new PyException("IndexError", "pop from empty list", line);
                    long i = a.Count == 1 ? I(a[0]) : l.Count - 1; if (i < 0) i += l.Count;
                    if (i < 0 || i >= l.Count) throw new PyException("IndexError", "pop index out of range", line);
                    var v = l[(int)i]; l.RemoveAt((int)i); return v;
                }
                case "count": return (long)l.Count(x => Eq(x, a[0]));
                case "index": { int i = l.FindIndex(x => Eq(x, a[0])); if (i < 0) throw new PyException("ValueError", Repr(a[0]) + " is not in list", line); return (long)i; }
                case "reverse": l.Reverse(); return null;
                case "sort":
                {
                    var tagged = l.Select((x, i) => new KeyValuePair<object, int>(x, i)).ToList();
                    tagged.Sort((x, y) => { int c = Order(x.Key, y.Key); return c != 0 ? c : x.Value.CompareTo(y.Value); });
                    var r = tagged.Select(x => x.Key).ToList();
                    if (kw.ContainsKey("reverse") && Truthy(kw["reverse"])) r.Reverse();
                    l.Clear(); l.AddRange(r); return null;
                }
            }
            throw new PyException("AttributeError", "'list' object has no method '" + name + "'", line);
        }

        private static object DictMethod(Dictionary<object, object> d, string name, List<object> a, int line)
        {
            switch (name)
            {
                case "get": { object v; return d.TryGetValue(a[0], out v) ? v : (a.Count > 1 ? a[1] : null); }
                case "keys": return d.Keys.ToList();
                case "values": return d.Values.ToList();
                case "items": return d.Select(kv => (object)new PyTuple(new List<object> { kv.Key, kv.Value })).ToList();
                case "setdefault": { object v; if (!d.TryGetValue(a[0], out v)) { v = a.Count > 1 ? a[1] : null; d[a[0]] = v; } return v; }
                case "pop": { object v; if (d.TryGetValue(a[0], out v)) { d.Remove(a[0]); return v; } if (a.Count > 1) return a[1]; throw new PyException("KeyError", Repr(a[0]), line); }
            }
            throw new PyException("AttributeError", "'dict' object has no method '" + name + "'", line);
        }
    }
}
