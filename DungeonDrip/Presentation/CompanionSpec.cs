using System;
using System.Collections.Generic;
using DungeonDrip.Core;
using DungeonDrip.Game;

namespace DungeonDrip.Presentation;

/// <summary>A small fixed window that rides beside one game window, described for either look.</summary>
/// <param name="Key">
/// What the window is about, or null while the game window it rides on is not up. A new reference
/// means the contents changed: the native look rebuilds on that and on nothing else.
/// </param>
/// <param name="Build">Turns a key into what the window shows.</param>
/// <param name="Width">The native window's width, which is fixed rather than measured.</param>
internal sealed record CompanionSpec(
    string InternalName,
    string Title,
    string AnchorAddon,
    Func<object?> Key,
    Func<object, IReadOnlyList<Node>> Build,
    Func<PanelSide> Side,
    float Width)
{
    /// <summary>Beside the Need/Greed roll: which of what is up for roll is not collected.</summary>
    public static CompanionSpec Loot(Plugin plugin) => new(
        "DungeonDripLoot",
        "Still needed",
        LootRollWatcher.AddonName,
        () => plugin.Loot.Resolve(),
        key => key is IReadOnlyList<LootRoll> rolls ? LootCompanionPresenter.Build(rolls, plugin.Ownership) : [],
        () => plugin.Configuration.LootCompanionSide,
        280f);

    /// <summary>Beside the Duty Finder: which role to queue the ticked duties and each roulette as.</summary>
    public static CompanionSpec DutyFinder(Plugin plugin) => new(
        "DungeonDripDutyFinder",
        "Queue as",
        DutyFinderWatcher.AddonName,
        () => plugin.DutyFinderAdvice,
        key => key is IReadOnlyList<RouletteAdvice> advice ? DutyPresenterRoulettes.DutyFinderPanel(plugin, advice) : [],
        () => PanelSide.Auto,
        380f);
}
