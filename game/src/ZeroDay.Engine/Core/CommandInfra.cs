using System;
using System.Collections.Generic;
using System.Linq;

namespace ZeroDay.Engine.Core
{
    /// <summary>What the terminal needs from the career/campaign layer (implemented by CampaignManager).</summary>
    public interface ICampaignView
    {
        string RenderCareer();
        string TryPromote();
        string HudSummary();
        /// <summary>Called when a report is filed. Returns text to append to the report output ("" if none).</summary>
        string OnReportFiled(SimulationState state);
    }

    public interface ICommand
    {
        string Name { get; }
        string Category { get; }
        string Summary { get; }
        string Usage { get; }
        /// <summary>Plain-language explanation shown in Beginner mode.</summary>
        string BeginnerHelp { get; }
        CommandResult Execute(CommandContext ctx, string[] args);
    }

    public sealed class CommandContext
    {
        public TerminalSession Session { get; }
        /// <summary>Piped input from the previous stage, or null when there is none.</summary>
        public string Stdin { get; }
        public CommandContext(TerminalSession session, string stdin) { Session = session; Stdin = stdin; }
    }

    public sealed class DelegateCommand : ICommand
    {
        private readonly Func<CommandContext, string[], CommandResult> _run;
        public string Name { get; }
        public string Category { get; }
        public string Summary { get; }
        public string Usage { get; }
        public string BeginnerHelp { get; }

        public DelegateCommand(string name, string category, string summary, string usage, string beginnerHelp,
            Func<CommandContext, string[], CommandResult> run)
        {
            Name = name; Category = category; Summary = summary; Usage = usage; BeginnerHelp = beginnerHelp; _run = run;
        }

        public CommandResult Execute(CommandContext ctx, string[] args) { return _run(ctx, args); }
    }

    public sealed class CommandRegistry
    {
        private readonly Dictionary<string, ICommand> _map = new Dictionary<string, ICommand>(StringComparer.Ordinal);

        private readonly HashSet<string> _caseInsensitive = new HashSet<string>(StringComparer.Ordinal);

        public void Register(ICommand command) { _map[command.Name] = command; }

        /// <summary>Registers a command that may be typed in any letter case (PowerShell cmdlets). Its stored name must be lower case.</summary>
        public void RegisterCaseInsensitive(ICommand command) { _map[command.Name] = command; _caseInsensitive.Add(command.Name); }

        public bool TryGet(string name, out ICommand command)
        {
            if (_map.TryGetValue(name, out command)) return true;
            string lower = name.ToLowerInvariant();
            return _caseInsensitive.Contains(lower) && _map.TryGetValue(lower, out command);
        }
        public IEnumerable<ICommand> All { get { return _map.Values.OrderBy(c => c.Name, StringComparer.Ordinal); } }
        public IEnumerable<string> Names { get { return All.Select(c => c.Name); } }
    }
}
