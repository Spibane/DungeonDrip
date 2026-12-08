using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using DungeonDrip.Presentation;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace DungeonDrip.Windows;

/// <summary>
/// A small window that rides alongside one game window: the Need/Greed roll, marking which of the
/// items up for roll are not collected yet, or the Duty Finder, saying which role to queue as.
/// </summary>
/// <remarks>
/// Deliberately a separate window rather than recolouring the loot addon's own nodes. Several
/// popular plugins (Allagan Tools, Simple Tweaks, VanillaPlus, Collections) already write to game
/// addon nodes, and two plugins fighting over the same node's colour is a real conflict - whoever
/// writes last in a frame wins, and a refresh can revert either. This reads the addon's item list
/// and screen position and draws nothing into it, so by construction there is nothing to collide
/// with. It also survives the addon's node layout changing in a patch.
///
/// Auto-resizing and no toolbar, unlike the panels, and neither is an oversight: a roll is a
/// thirty-second decision, so a window that changes size mid-roll or asks to be configured during
/// one is hostile. What it lists comes from the spec's key, which is stable for the length of a roll
/// for the same reason.
/// </remarks>
internal sealed unsafe class CompanionWindow : Window
{
    private readonly Plugin plugin;
    private readonly CompanionSpec spec;

    /// <summary>
    /// This window's own width, measured at the end of the last frame. PreDraw runs before its
    /// Begin, so ImGui's current-window queries cannot be asked there.
    /// </summary>
    private float lastWidth = 220f;

    // Collapsible because it cannot be moved: folding it is the only way to get it out of the way.
    public CompanionWindow(Plugin plugin, CompanionSpec spec)
        : base($"{spec.Title}###{spec.InternalName}",
               ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
               ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing |
               ImGuiWindowFlags.NoNav)
    {
        this.plugin = plugin;
        this.spec = spec;
        RespectCloseHotkey = false;
        ShowCloseButton = false;
        DisableWindowSounds = true;
    }

    /// <summary>Only draws while the game window it rides on is actually up.</summary>
    public override bool DrawConditions() => spec.Key() != null;

    /// <summary>Parks the window against whichever side of the game window has room for it.</summary>
    public override void PreDraw()
    {
        var unit = Plugin.GameGui.GetAddonByName<AtkUnitBase>(spec.AnchorAddon);
        if (unit == null)
            return;

        // Auto-sized, so its own height is not knowable here; the game window's is the stand-in.
        var ownSize = new Vector2(lastWidth, unit->GetScaledHeight(true));

        var placement = AddonPlacement.Of(unit);
        Position = AddonAnchor.Beside(
            placement.Position, placement.Width, spec.Side(), ownSize,
            ImGui.GetIO().DisplaySize);

        PositionCondition = ImGuiCond.Always;
    }

    public override void Draw()
    {
        lastWidth = ImGui.GetWindowWidth();

        // Resolved again rather than kept from DrawConditions: the two run a frame apart under
        // Dalamud's window system, and a roll that ended in between would be drawn from a list the
        // addon no longer has.
        if (spec.Key() is not { } key)
            return;

        ImGuiRenderer.Draw(plugin, spec.Build(key));
    }
}
