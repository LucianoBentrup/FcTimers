using System;
using System.Collections.Generic;
using System.Linq;

namespace FcTimers;

// Uma linha da ordem de login: a FC, quem loga nela, quantos subs já voltaram e quando volta o próximo.
public sealed record LoginStop(ulong FcId, string Label, IReadOnlyList<string> Characters, int Ready, int Total, long FirstReady, long NextReturn, long Gil);

// "Próximo alt pra logar": as FCs com sub parado esperando vêm primeiro (a que espera há mais tempo antes),
// depois as outras pela próxima volta. FC sem sub conhecido fica no fim.
public static class LoginOrder
{
    public static List<LoginStop> Build(IEnumerable<(ulong FcId, string Label, IReadOnlyList<string> Characters, FcView View)> fcs, long now, DateTime today, TimeZoneInfo zone)
    {
        var stops = new List<LoginStop>();
        foreach (var (fcId, label, characters, view) in fcs)
        {
            var times = view.Subs.Where(s => s.ReturnTime > 0).Select(s => s.ReturnTime).ToList();
            var ready = times.Where(t => t <= now).ToList();
            var next = times.Where(t => t > now).DefaultIfEmpty(0).Min();
            var gil = view.Voyages.Where(v => LootLedger.DayOf(v.Voyage, zone) == today.Date).Sum(v => v.Voyage.Items.Sum(i => i.Best));
            stops.Add(new LoginStop(fcId, label, characters, ready.Count, view.Subs.Count, ready.DefaultIfEmpty(0).Min(), next, gil));
        }

        return stops
            .OrderBy(s => s.Ready > 0 ? 0 : s.NextReturn > 0 ? 1 : 2)
            .ThenBy(s => s.Ready > 0 ? s.FirstReady : s.NextReturn)
            .ThenBy(s => s.Label, StringComparer.Ordinal)
            .ToList();
    }
}
