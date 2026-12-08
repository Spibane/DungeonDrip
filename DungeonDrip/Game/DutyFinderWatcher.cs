using System.Collections.Generic;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace DungeonDrip.Game;

/// <summary>Reads which duties are ticked in the Duty Finder, for the panel that sits beside it.</summary>
/// <remarks>
/// Read off the agent rather than the window. The window only builds rows for what is scrolled into
/// view, so its checkboxes cannot say what is ticked further down; the agent holds the selection as
/// a plain list whatever is on screen.
///
/// Roulettes are skipped: a ticked roulette is already a row of its own in the table beside it.
/// </remarks>
public sealed unsafe class DutyFinderWatcher(Plugin plugin)
{
    public const string AddonName = "ContentsFinder";

    private readonly List<uint> scratch = new(Configuration.MaxQueuePicks);
    private uint[] selected = [];

    /// <summary>
    /// The territories of the ticked duties, or null while there is no Duty Finder to sit beside.
    /// </summary>
    /// <remarks>
    /// The same instance until the ticks change, so a caller can tell a new selection by reference.
    /// </remarks>
    public IReadOnlyList<uint>? Resolve()
    {
        if (!plugin.Configuration.ShowDutyFinderPanel || Plugin.GameGui.GameUiHidden)
            return null;

        var unit = Plugin.GameGui.GetAddonByName<AtkUnitBase>(AddonName);
        if (unit == null || !unit->IsVisible)
            return null;

        var agent = AgentContentsFinder.Instance();
        if (agent == null)
            return null;

        var entries = agent->SelectedContent.AsSpan();
        var conditions = Plugin.DataManager.GetExcelSheet<ContentFinderCondition>();
        scratch.Clear();

        // shortcut: trusts ClientStructs' mapping of the selection. More than the Duty Finder's own
        // limit means the field moved in a patch, so read it as nothing rather than advise on garbage.
        foreach (var entry in entries.Length > Configuration.MaxQueuePicks ? [] : entries)
        {
            if (entry.ContentType == ContentsType.Regular &&
                conditions.TryGetRow(entry.Id, out var condition) &&
                condition.TerritoryType.RowId != 0)
            {
                scratch.Add(condition.TerritoryType.RowId);
            }
        }

        if (!scratch.SequenceEqual(selected))
        {
            selected = [.. scratch];
            Plugin.Log.Debug($"Duty Finder selection: [{string.Join(", ", selected)}]");
        }

        return selected;
    }
}
