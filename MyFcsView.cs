using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace FcTimers;

// Aba Minhas FCs: a FC do painel e as dos alts deste PC, com a ordem de login. Só o que está neste PC e no serviço de cada FC.
public static class MyFcsView
{
    public static bool Visible(Plugin plugin) => plugin.AltViews.Count > 0;

    public static List<(ulong FcId, string Label, IReadOnlyList<string> Characters, FcView View)> Fcs(Plugin plugin)
    {
        var config = plugin.Config;
        var fcs = new List<(ulong, string, IReadOnlyList<string>, FcView)>
        {
            (config.FcId, $"{Plugin.AltLabel(config)} · {L.PanelFc}", Names(plugin, config.FcId), plugin.View),
        };
        foreach (var (fcId, view) in plugin.AltViews)
            fcs.Add((fcId, Plugin.AltLabel(config.Alts[fcId]), Names(plugin, fcId), view));
        return fcs;
    }

    private static IReadOnlyList<string> Names(Plugin plugin, ulong fcId)
        => fcId == 0 ? [] : plugin.CharactersOf(fcId).Select(c => c.Name).ToList();

    public static void Draw(Plugin plugin, long now)
    {
        var fcs = Fcs(plugin);
        var order = LoginOrder.Build(fcs, now, GameTime.Today, GameTime.PanelZone);

        UiKit.Heading(FontAwesomeIcon.ListOl, L.LoginOrder);
        using (var table = UiKit.Table("##login", L.ColFc, L.ColCharacters, L.TabSubs, L.ColNext, L.LootToday))
        {
            if (table != null)
            {
                foreach (var stop in order)
                {
                    ImGui.TableNextRow();
                    UiKit.Cell(stop.Label, stop.FcId == plugin.CurrentAltId && plugin.CurrentCharacterAlt ? UiKit.Accent : null);
                    UiKit.Cell(stop.Characters.Count == 0 ? "-" : string.Join(", ", stop.Characters), UiKit.Muted);
                    UiKit.Cell(stop.Total == 0 ? "-" : L.ReadyOf(stop.Ready, stop.Total), stop.Ready > 0 ? UiKit.Good : null);
                    UiKit.Cell(stop.NextReturn == 0 ? "-" : Plugin.FormatRemaining(stop.NextReturn - now), UiKit.TimeColor(stop.NextReturn, now));
                    UiKit.Cell(stop.Gil == 0 ? "-" : $"{stop.Gil:N0}");
                }
            }
        }

        foreach (var (_, label, _, view) in fcs)
        {
            ImGui.Spacing();
            UiKit.Heading(FontAwesomeIcon.Users, label);
            if (view.Subs.Count == 0)
                ImGui.TextColored(UiKit.Muted, L.NoSubs);

            foreach (var sub in view.Subs.OrderBy(s => s.ReturnTime))
            {
                UiKit.Text($"{sub.Name}: {UiKit.ReturnState(sub.ReturnTime, now)}", UiKit.ReturnColor(sub.ReturnTime, now));
                UiKit.TimeTooltip(sub.ReturnTime);
            }

            if (view.Supplies is { } stock)
                ImGui.TextColored(UiKit.Muted, $"{L.Tanks($"{stock.Tanks:N0}")} · {L.Kits($"{stock.Kits:N0}")}");

            if (view.House is { } house)
            {
                var ago = now - house.VisitedAt;
                var color = ago >= 30 * 86400 ? UiKit.Bad : ago >= 7 * 86400 ? UiKit.Soon : UiKit.Muted;
                ImGui.TextColored(color, $"{L.House}: {L.HouseVisited(UiKit.DaysOrTime(Math.Max(0, ago)))}");
            }
        }
    }
}
