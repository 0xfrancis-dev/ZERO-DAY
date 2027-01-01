using System;
using System.Linq;
using ZeroDay.Engine.Core;
using ZeroDay.Engine.Missions;
using ZeroDay.Engine.Persistence;

// Playable text front-end. Usage: dotnet run -- [M01|M02] [advanced]
public static class Program
{
    public static void Main(string[] args)
    {
        var mode = args.Any(a => a.ToLowerInvariant() == "advanced") ? Difficulty.Advanced : Difficulty.Beginner;
        string id = args.FirstOrDefault(a => a.ToUpperInvariant().StartsWith("M0")) ?? "M01";
        var mission = MissionCatalog.Create(id.ToUpperInvariant()) ?? new Mission01UnknownLogin();
        var session = TerminalSession.ForMission(mission, mode);
        Console.WriteLine(session.State.Mission.Briefing);
        var store = new FileSaveStore("saves");
        Console.WriteLine("\n(" + mode + " mode - :save [slot], :load [slot], exit)\n");
        while (true)
        {
            Console.Write(session.Prompt);
            string line = Console.ReadLine();
            if (line == null || line.Trim() == "exit") break;
            if (line.StartsWith(":save") || line.StartsWith(":load"))
            {
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string slot = parts.Length > 1 ? parts[1] : "slot1";
                if (parts[0] == ":save") { SaveGame.SaveToStore(store, slot, session); Console.WriteLine("Saved to slot '" + slot + "'."); }
                else
                {
                    string err; var loaded = SaveGame.LoadFromStore(store, slot, out err);
                    if (loaded == null) Console.WriteLine(err); else { session = loaded; Console.WriteLine("Loaded slot '" + slot + "'."); }
                }
                continue;
            }
            var r = session.Execute(line);
            if (r.ClearScreen) Console.Clear();
            if (r.Stdout != "") Console.WriteLine(r.Stdout);
            if (r.Stderr != "") { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine(r.Stderr); Console.ResetColor(); }
        }
    }
}
