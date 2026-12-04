using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel.Sheets;

namespace FcTimers;

public sealed partial class Plugin
{
    private static readonly TimeSpan BedReadInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan PlantMarkWindow = TimeSpan.FromMinutes(5);
    private const int MaxSiblingDistance = 60;
    private const float MaxTargetDistance = 0.3f;

    private readonly Dictionary<ushort, string> seedNames = [];

    // Chaves do mapa de objetos que ainda batem com o que o menu de cada campo mostrou. Uma só: ligação feita.
    private readonly Dictionary<string, HashSet<ushort>> linkCandidates = [];
    private readonly Dictionary<string, ushort> pendingLinks = [];
    private readonly Dictionary<(string Key, int Bed), DateTime> plantMarks = [];
    private DateTime nextBedRead;

    // Nome do que a semente dá ("Old World Fig"), que é como a planta aparece no jogo.
    public string SeedName(ushort seed)
    {
        if (seedNames.TryGetValue(seed, out var name))
            return name;

        var row = DataManager.GetExcelSheet<GardeningSeed>()?.GetRowOrDefault(seed);
        name = row?.Item.ValueNullable?.Name.ToString() ?? $"#{seed}";
        seedNames[seed] = name;
        return name;
    }

    private unsafe void ReadBeds(long now)
    {
        if (DateTime.UtcNow < nextBedRead)
            return;
        nextBedRead = DateTime.UtcNow + BedReadInterval;

        var manager = HousingManager.Instance();
        if (manager == null || (manager->OutdoorTerritory == null && manager->IndoorTerritory == null))
            return;

        var changed = false;
        foreach (var (key, plot) in Config.Plots)
        {
            if (plot.ObjectKey == 0 || !IsHere(key, plot.Indoor, manager) || ReadSlots(manager, plot.Indoor, plot.ObjectKey) is not { } slots)
                continue;

            var first = plot.BedsReadAt == 0;
            var events = Beds.Apply(plot, slots, now, bed => PlantMark(key, bed), first ? RemoteWateredAt(key) : 0);
            foreach (var e in events)
                Diagnostics.Write($"{plot.Name}, Bed {e.Bed}: {e.Kind} {SeedName(e.Seed)}");
            changed |= first || events.Count > 0;
        }

        if (changed)
            SaveConfig();
    }

    // Rega do campo pelo serviço (outro membro ou outro PC). 0: nada lá.
    private long RemoteWateredAt(string key)
        => Sync.Remote?.Plots.GetValueOrDefault(key) is { NextWaterAt: > 0 } shared ? shared.NextWaterAt - PlotRecord.WaterIntervalSeconds : 0;

    private long? PlantMark(string key, int bed)
    {
        if (!plantMarks.Remove((key, bed), out var at) && !plantMarks.Remove((key, 0), out at))
            return null;
        return DateTime.UtcNow - at < PlantMarkWindow ? new DateTimeOffset(at).ToUnixTimeSeconds() : null;
    }

    // A chave do campo começa com território, ward, plot e quarto. O mapa de fora cobre o ward inteiro.
    private unsafe bool IsHere(string key, bool indoor, HousingManager* manager)
    {
        var parts = key.Split(':');
        if (parts.Length < 4 || parts[0] != ClientState.TerritoryType.ToString() || parts[1] != manager->GetCurrentWard().ToString())
            return false;
        if (!indoor)
            return manager->OutdoorTerritory != null;
        return manager->IndoorTerritory != null && parts[2] == manager->GetCurrentPlot().ToString() && parts[3] == manager->GetCurrentRoom().ToString();
    }

    private static unsafe HousingObjectManager* ObjectManager(HousingManager* manager, bool indoor)
    {
        if (indoor)
            return manager->IndoorTerritory == null ? null : &manager->IndoorTerritory->FurnitureManager.ObjectManager;
        return manager->OutdoorTerritory == null ? null : &manager->OutdoorTerritory->FurnitureManager.ObjectManager;
    }

    private static unsafe BedSlot[]? ReadSlots(HousingManager* manager, bool indoor, ushort objectKey)
    {
        var objects = ObjectManager(manager, indoor);
        if (objects == null)
            return null;

        foreach (var pair in objects->DataMap)
        {
            if (pair.Item1 == objectKey)
                return ToSlots(pair.Item2);
        }

        return null;
    }

    private static BedSlot[] ToSlots(HousingObjectManager.HousingObjectData data)
    {
        var slots = new List<BedSlot>();
        foreach (var value in data.ValueSets)
            slots.Add(new BedSlot(value.Value1, value.Value2));
        return slots.ToArray();
    }

    // Bate o menu aberto (Bed e se está pronta) com o mapa de objetos. As chaves que não batem saem da lista;
    // quando sobra uma, o campo fica ligado a ela.
    private unsafe void LinkGardenObject(string key, bool indoor, int bed, BedMenu menu)
    {
        var manager = HousingManager.Instance();
        var objects = manager == null ? null : ObjectManager(manager, indoor);
        if (objects == null)
            return;

        var matching = new HashSet<ushort>();
        foreach (var pair in objects->DataMap)
        {
            if (Matches(ToSlots(pair.Item2), bed, menu))
                matching.Add(pair.Item1);
        }

        if (Config.Plots.TryGetValue(key, out var known) && known.ObjectKey != 0)
        {
            if (matching.Contains(known.ObjectKey))
                return;
            Diagnostics.Write($"Ligação do campo {known.Name} não bate mais com o menu; refazendo");
            known.ObjectKey = 0;
            SaveConfig();
        }

        // Objeto já ligado a outro campo não serve para este.
        matching.ExceptWith(Config.Plots.Where(p => p.Key != key && p.Value.ObjectKey != 0).Select(p => p.Value.ObjectKey));

        var directAll = DirectKeys(objects).ToList();
        var direct = directAll.Where(matching.Contains).ToList();
        if (direct.Count > 0)
            matching = [direct[0]];
        else if (linkCandidates.TryGetValue(key, out var before))
            matching.IntersectWith(before);

        // Dois canteiros iguais no ward (mesmas vagas prontas) nunca se separam pelo menu. Os objetos de uma
        // mesma casa ficam com chaves próximas, então vale o mais perto de um campo já ligado da mesma casa.
        if (matching.Count > 1 && NearestToSibling(key, matching) is { } near)
            matching = [near];

        Diagnostics.Write($"Ligação de {Config.Plots.GetValueOrDefault(key)?.Name ?? key}: Bed {bed}, {menu}, "
            + $"{objects->DataMap.Count} objetos, candidatos [{string.Join(", ", matching.Order())}], alvo [{string.Join(", ", directAll)}]");

        if (matching.Count == 0)
        {
            linkCandidates.Remove(key);
            return;
        }

        if (matching.Count > 1)
        {
            linkCandidates[key] = matching;
            return;
        }

        linkCandidates.Remove(key);
        pendingLinks[key] = matching.First();
        if (Config.Plots.TryGetValue(key, out var plot))
        {
            ApplyPendingLink(key, plot);
            SaveConfig();
        }
    }

    private ushort? NearestToSibling(string key, HashSet<ushort> candidates)
    {
        var house = string.Join(':', key.Split(':').Take(4));
        var siblings = Config.Plots.Where(p => p.Key != key && p.Value.ObjectKey != 0 && p.Key.StartsWith(house + ":", StringComparison.Ordinal))
            .Select(p => (int)p.Value.ObjectKey).ToList();
        if (siblings.Count == 0)
            return null;

        var ranked = candidates.Select(c => (Key: c, Distance: siblings.Min(s => Math.Abs(s - c)))).OrderBy(c => c.Distance).ToList();
        return ranked[0].Distance <= MaxSiblingDistance && ranked[1].Distance > ranked[0].Distance ? ranked[0].Key : null;
    }

    private static bool Matches(BedSlot[] slots, int bed, BedMenu menu)
    {
        bool Fits(BedSlot slot) => menu switch
        {
            BedMenu.Empty => slot.Seed == 0,
            BedMenu.Ready => slot.Seed != 0 && slot.Phase == Beds.ReadyPhase,
            _ => slot.Seed != 0 && slot.Phase != Beds.ReadyPhase,
        };

        if (bed > 0)
            return bed <= slots.Length && Fits(slots[bed - 1]);
        return slots.Any(Fits);
    }

    // Se o alvo é um dos objetos da casa, o próprio objeto diz a chave.
    private unsafe IEnumerable<ushort> DirectKeys(HousingObjectManager* objects)
    {
        var target = TargetManager.Target;
        if (target == null)
            return [];

        // Fora, o alvo é o próprio objeto da lista. Dentro de casa (vasos), o alvo é outro objeto no mesmo lugar.
        var address = (GameObject*)target.Address;
        var position = target.Position;
        var count = Math.Min((int)objects->ObjectArray.ObjectCount, objects->ObjectArray.Objects.Length);
        var nearest = -1;
        var nearestDistance = MaxTargetDistance;
        for (var i = 0; i < count; i++)
        {
            var item = objects->ObjectArray.Objects[i].Value;
            if (item == null)
                continue;
            if (item == address)
            {
                nearest = i;
                break;
            }

            var distance = Vector3.Distance(((GameObject*)item)->Position, position);
            if (distance < nearestDistance)
            {
                nearest = i;
                nearestDistance = distance;
            }
        }

        if (nearest < 0)
            return [];
        var housing = (HousingObject*)objects->ObjectArray.Objects[nearest].Value;
        return new[] { housing->HousingObjectId.EntryId, (ushort)housing->HousingFurnitureIndex, (ushort)nearest }.Distinct().ToArray();
    }

    private void ApplyPendingLink(string key, PlotRecord plot)
    {
        if (!pendingLinks.Remove(key, out var objectKey) || plot.ObjectKey == objectKey)
            return;
        plot.ObjectKey = objectKey;
        plot.Beds.Clear();
        plot.BedsReadAt = 0;
        Diagnostics.Write($"Campo {plot.Name} ligado ao objeto {objectKey}");
        nextBedRead = DateTime.MinValue;
    }

    private int BedOfMessage()
        => lastHousingObject is { } last && DateTime.UtcNow - last.SeenAt < TimeSpan.FromMinutes(2) ? lastBed : 0;

    private string? RecentGardenKey()
    {
        if (ReadHousingTarget() is var (key, _, _))
            return key;
        return lastHousingObject is { } last && DateTime.UtcNow - last.SeenAt < TimeSpan.FromMinutes(2) ? last.Key : null;
    }

    private void TendBeds(string key, int bed)
    {
        if (Config.Plots.TryGetValue(key, out var plot) && plot.Beds.Count > 0)
        {
            Beds.Tend(plot, bed, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            SaveConfig();
        }
    }

    private void MarkPlanted(string key, int bed)
    {
        plantMarks[(key, bed)] = DateTime.UtcNow;
        nextBedRead = DateTime.UtcNow + TimeSpan.FromSeconds(1);
    }

    private void FertilizeBeds(int bed)
    {
        if (RecentGardenKey() is not { } key || !Config.Plots.TryGetValue(key, out var plot) || plot.Beds.Count == 0)
            return;
        Beds.Fertilize(plot, bed, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        SaveConfig();
        Diagnostics.Write($"Adubo em {plot.Name}{(bed > 0 ? $", Bed {bed}" : string.Empty)}");
    }
}
