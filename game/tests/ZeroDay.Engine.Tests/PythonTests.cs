using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Missions;

namespace ZeroDay.Engine.Tests
{
    public static partial class Program
    {
        private static string Py(string src, out string err, Func<string, string> files = null)
        {
            return MiniPython.Run(src, files ?? (p => { throw new PyException("FileNotFoundError", p); }), out err);
        }

        private static string PyOk(string src)
        {
            string err; var o = Py(src, out err);
            if (err != null) throw new Exception("python failed: " + err + "\nsource: " + src);
            return o.TrimEnd('\n');
        }

        private static void RunPythonTests()
        {
            Run("python: arithmetic, strings, f-strings and Python-correct division/modulo", () =>
            {
                Eq("7", PyOk("print(3 + 4)"), "add");
                Eq("3.5", PyOk("print(7 / 2)"), "true division");
                Eq("-4 2", PyOk("print(-7 // 2, -7 % 3)"), "floor division and modulo follow Python for negatives");
                Eq("1024", PyOk("print(2 ** 10)"), "power");
                Eq("ab-ab", PyOk("print('ab' + '-' + 'ab')"), "concat");
                Eq("user=jlee n=3 pct=12.50 [  7]", PyOk("u='jlee'\nn=3\nprint(f'user={u} n={n} pct={12.5:.2f} [{7:>3}]')"), "f-string with specs");
                Eq("True False", PyOk("print(1 < 2 and 'a' in 'cat', not 5)"), "boolean logic");
            });

            Run("python: control flow, functions, lists, dicts and comprehensions", () =>
            {
                Eq("0 1 2", PyOk("out = []\nfor i in range(3):\n    out.append(str(i))\nprint(' '.join(out))"), "for + append");
                Eq("big", PyOk("x = 10\nif x < 5:\n    print('small')\nelif x < 20:\n    print('big')\nelse:\n    print('huge')"), "if/elif/else");
                Eq("120", PyOk("def fact(n):\n    if n <= 1:\n        return 1\n    return n * fact(n - 1)\nprint(fact(5))"), "recursion");
                Eq("{'a': 2, 'b': 1}", PyOk("c = {}\nfor w in ['a','b','a']:\n    c[w] = c.get(w, 0) + 1\nprint(c)"), "dict counting");
                Eq("[0, 4, 16]", PyOk("print([x * x for x in range(5) if x % 2 == 0])"), "comprehension with filter");
                Eq("[3, 2, 1] c", PyOk("print(sorted([2,3,1], reverse=True), 'abc'[-1])"), "sorted and negative index");
                Eq("cb", PyOk("print('abc'[1:][::-1][0:2])"), "slices with steps");
                Eq("3 1", PyOk("t = 0\nwhile t < 3:\n    t += 1\nprint(t, 1 if t == 3 else 0)"), "while and ternary");
                Eq("(1, 'x')", PyOk("a, b = 1, 'x'\nprint((a, b))"), "tuple unpack and repr");
            });

            Run("python: reads only the simulated files, read-only, with clear errors", () =>
            {
                string err;
                var o = Py("with open('/var/log/a.log') as f:\n    data = f.read()\nprint(len(data.splitlines()), data.count('FAILED'))", out err,
                    p => p == "/var/log/a.log" ? "OK\nFAILED\nFAILED\n" : null);
                Check(err == null && o.Trim() == "3 2", "read and count: " + err + o);
                Py("open('/etc/x', 'w')", out err); Check(err != null && err.Contains("PermissionError"), "writing is refused");
                Py("print(nope)", out err); Check(err.Contains("NameError") && err.Contains("line 1"), "NameError carries the line: " + err);
                Py("x = 1\nprint(x / 0)", out err); Check(err.Contains("ZeroDivisionError") && err.Contains("line 2"), "ZeroDivisionError on line 2: " + err);
                Py("print('a' + 1)", out err); Check(err.Contains("TypeError"), "TypeError");
                Py("print([1][5])", out err); Check(err.Contains("IndexError"), "IndexError");
                Py("int('abc')", out err); Check(err.Contains("ValueError"), "ValueError");
            });

            Run("python: sandbox - no imports, no escape, loops and output are capped", () =>
            {
                string err;
                foreach (var bad in new[] { "import os", "import socket", "from os import system", "__import__('os')", "os.system('dir')", "exec('1')", "eval('1')", "subprocess.run('x')" })
                {
                    string o = Py(bad, out err);
                    Check(err != null, "must fail: " + bad);
                }
                Py("import os", out err); Check(err.Contains("ImportError") && err.Contains("disabled"), "imports explained");
                Py("while True:\n    pass", out err); Check(err.Contains("too many steps"), "infinite loop is stopped: " + err);
                Py("while True:\n    print('spam spam spam')", out err); Check(err.Contains("too much output") || err.Contains("too many steps"), "flood is stopped");
                Py("def f(n):\n    return f(n + 1)\nf(0)", out err); Check(err.Contains("RecursionError"), "runaway recursion is stopped");
                Py("x = 'a' * 1000000000", out err); Check(err.Contains("MemoryError"), "huge string refused");
                Py("print(2 ** 5000)", out err); Check(err != null, "huge power refused");
                Py("for i in range(10000000):\n    pass", out err); Check(err != null, "huge range refused");
            });

            Run("python command: runs in the terminal, reads simulated files, never the host", () =>
            {
                var s = TerminalSession.ForMission(new Mission01UnknownLogin(), Difficulty.Beginner);
                var r = s.Execute("python -c \"print(6 * 7)\"");
                Eq("42", r.Stdout, "python -c");
                r = s.Execute("python -c \"n = len(open('/var/log/auth.log').read().splitlines())\nprint(n)\"");
                Check(r.ExitCode == 0 && r.Stdout.Trim() == "69", "reads the simulated 69-line log: " + r.Stderr + r.Stdout);
                Check(s.State.HasEvent("read:/var/log/auth.log"), "reading from python is recorded like cat");
                r = s.Execute("python -c \"open('/etc/shadow').read()\"");
                Check(r.ExitCode != 0 && r.Stderr.Contains("PermissionError"), "permissions apply inside python: " + r.Stderr);
                r = s.Execute("python -c \"import os\"");
                Check(r.ExitCode != 0 && r.Stderr.Contains("ImportError"), "imports refused");
                s.Execute("echo \"print('from file')\" > hello.py");
                Eq("from file", s.Execute("python hello.py").Stdout, "python script.py");
                Check(s.Execute("python").ExitCode != 0, "no interactive prompt");
                Eq("5", s.Execute("echo \"print(2+3)\" | python").Stdout, "stdin program");
            });
        }
    }
}
