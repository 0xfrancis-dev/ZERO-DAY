using System;
using System.Collections.Generic;
using System.Text;

namespace ZeroDay.Engine.Core
{
    public sealed class UserAccount
    {
        public string Name { get; }
        public string Home { get; }
        public HashSet<string> Groups { get; }
        public bool IsRoot { get { return Name == "root"; } }

        public UserAccount(string name, string home, params string[] groups)
        {
            Name = name; Home = home;
            Groups = new HashSet<string>(groups ?? new string[0]);
            Groups.Add(name);
        }
    }

    public sealed class FsNode
    {
        public string Name = "";
        public bool IsDirectory;
        public string Content = "";
        public string Owner = "root";
        public string Group = "root";
        /// <summary>Permissions as octal digits written in decimal, e.g. 644 or 755.</summary>
        public int Mode = 644;
        public string Modified = "Mar 14 09:00";
        public FsNode Parent;
        public SortedDictionary<string, FsNode> Children = new SortedDictionary<string, FsNode>(StringComparer.Ordinal);

        public string Path
        {
            get
            {
                if (Parent == null) return "/";
                string pp = Parent.Path;
                return (pp == "/" ? "" : pp) + "/" + Name;
            }
        }

        public int Size { get { return IsDirectory ? 4096 : Content.Length; } }
    }

    public sealed class VirtualFileSystem
    {
        public FsNode Root { get; }

        public VirtualFileSystem()
        {
            Root = new FsNode { Name = "", IsDirectory = true, Mode = 755 };
        }

        public static string Normalize(string cwd, string path, string home)
        {
            if (string.IsNullOrEmpty(path)) return cwd;
            if (path == "~" || path.StartsWith("~/")) path = home + path.Substring(1);
            string full = path.StartsWith("/") ? path : (cwd == "/" ? "/" : cwd + "/") + path;
            var parts = new List<string>();
            foreach (var seg in full.Split('/'))
            {
                if (seg == "" || seg == ".") continue;
                if (seg == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); }
                else parts.Add(seg);
            }
            return "/" + string.Join("/", parts);
        }

        public static string ParentPath(string abs)
        {
            int idx = abs.LastIndexOf('/');
            return idx <= 0 ? "/" : abs.Substring(0, idx);
        }

        public FsNode Get(string abs)
        {
            var cur = Root;
            foreach (var seg in abs.Split('/'))
            {
                if (seg == "") continue;
                FsNode next;
                if (!cur.IsDirectory || !cur.Children.TryGetValue(seg, out next)) return null;
                cur = next;
            }
            return cur;
        }

        public FsNode MakeDir(string abs, string owner = "root", string group = "root", int mode = 755)
        {
            var cur = Root;
            foreach (var seg in abs.Split('/'))
            {
                if (seg == "") continue;
                FsNode next;
                if (!cur.Children.TryGetValue(seg, out next))
                {
                    next = new FsNode { Name = seg, IsDirectory = true, Owner = owner, Group = group, Mode = mode, Parent = cur };
                    cur.Children[seg] = next;
                }
                else if (!next.IsDirectory) throw new InvalidOperationException(abs + ": a file is in the way");
                cur = next;
            }
            return cur;
        }

        public FsNode WriteFile(string abs, string content, string owner = "root", string group = "root", int mode = 644)
        {
            var parent = MakeDir(ParentPath(abs));
            string name = abs.Substring(abs.LastIndexOf('/') + 1);
            var node = new FsNode { Name = name, IsDirectory = false, Content = content, Owner = owner, Group = group, Mode = mode, Parent = parent };
            parent.Children[name] = node;
            return node;
        }

        public bool Remove(string abs)
        {
            var n = Get(abs);
            if (n == null || n.Parent == null) return false;
            n.Parent.Children.Remove(n.Name);
            n.Parent = null;
            return true;
        }

        /// <summary>Moves a node into an existing directory, keeping its name.</summary>
        public bool MoveInto(string abs, string destDir)
        {
            var n = Get(abs); var d = Get(destDir);
            if (n == null || n.Parent == null || d == null || !d.IsDirectory || d.Children.ContainsKey(n.Name)) return false;
            n.Parent.Children.Remove(n.Name);
            n.Parent = d;
            d.Children[n.Name] = n;
            return true;
        }

        /// <param name="what">'r', 'w' or 'x'</param>
        public bool CanAccess(FsNode node, UserAccount user, char what)
        {
            if (user.IsRoot) return true;
            int digit;
            if (node.Owner == user.Name) digit = node.Mode / 100 % 10;
            else if (user.Groups.Contains(node.Group)) digit = node.Mode / 10 % 10;
            else digit = node.Mode % 10;
            int bit = what == 'r' ? 4 : what == 'w' ? 2 : 1;
            return (digit & bit) != 0;
        }

        public static string FormatMode(FsNode n)
        {
            var sb = new StringBuilder();
            sb.Append(n.IsDirectory ? 'd' : '-');
            foreach (int d in new[] { n.Mode / 100 % 10, n.Mode / 10 % 10, n.Mode % 10 })
            {
                sb.Append((d & 4) != 0 ? 'r' : '-');
                sb.Append((d & 2) != 0 ? 'w' : '-');
                sb.Append((d & 1) != 0 ? 'x' : '-');
            }
            return sb.ToString();
        }
    }
}
