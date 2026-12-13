using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace FcTimers;

public class MainWindow : ThemedWindow
{
    // Abaixo disso o desgaste aparece em destaque, igual ao painel do Discord.
    private const double RepairShow = 50;
    private const double RepairLow = 30;
    private const int MaxFieldName = 40;

    private readonly Plugin plugin;
    private readonly HashSet<string> openPlots = [];
    private (string Key, bool Indoor)? newField;
    private string newFieldName = string.Empty;
    private bool manageLoaded;
    private string armed = string.Empty;
    private LootSummary loot = new();
    private List<VoyageView>? lootVoyages;
    private DateTime lootDay;
    private List<TimelineMarker> markers = [];
    private (FcView View, long Now)? markersFor;

    public MainWindow(Plugin plugin) : base("FC Companion###FC Timers")
    {
        this.plugin = plugin;
        Size = new Vector2(620, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(520, 360) };
        if (Support.Ready)
            TitleBarButtons.Add(Support.TitleButton());
    }

    public override void OnOpen() => plugin.Sync.FetchSoon();

    // O resumo do loot só muda com viagens novas ou com a virada do dia. A visão reaproveita a lista quando nada mudou.
    private LootSummary Loot(FcView view)
    {
        var today = GameTime.Today;
        if (!ReferenceEquals(view.Voyages, lootVoyages) || today != lootDay)
        {
            loot = LootSummary.Build(view.Voyages, today, GameTime.PanelZone);
            lootVoyages = view.Voyages;
            lootDay = today;
        }

        return loot;
    }

    // A linha do tempo muda no máximo uma vez por segundo, junto com a visão.
    private List<TimelineMarker> Markers(FcView view, long now)
    {
        if (markersFor is not { } built || !ReferenceEquals(built.View, view) || built.Now != now)
        {
            markers = Timeline.Build(view, now, Plugin.HouseLimitSeconds);
            markersFor = (view, now);
        }

        return markers;
    }

    public override void Draw()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        DrawToolbar();

        using var tabs = ImRaii.TabBar("##tabs");
        if (!tabs)
            return;

        // O id depois de ### mantém a aba aberta ao trocar o idioma. Só a aba aberta é desenhada.
        var view = plugin.View;
        using (var tab = ImRaii.TabItem($"{L.TabOverview}###overview"))
        {
            if (tab)
            {
                UiKit.ActiveTabLine();
                DrawOverview(view, now);
            }
        }

        using (var tab = ImRaii.TabItem($"{L.TabSubs}###subs"))
        {
            if (tab)
            {
                UiKit.ActiveTabLine();
                DrawSubs(view, now);
            }
        }

        using (var tab = ImRaii.TabItem($"{L.TabLoot}###loot"))
        {
            if (tab)
            {
                UiKit.ActiveTabLine();
                DrawLoot(view);
            }
        }

        using (var tab = ImRaii.TabItem($"{L.TabBuffs}###buffs"))
        {
            if (tab)
            {
                UiKit.ActiveTabLine();
                DrawBuffs(view, now);
            }
        }

        using (var tab = ImRaii.TabItem($"{L.TabGarden}###garden"))
        {
            if (tab)
            {
                UiKit.ActiveTabLine();
                DrawGarden(plugin.Config, view, now);
            }
        }

        if (MyFcsView.Visible(plugin))
        {
            using var tab = ImRaii.TabItem($"{L.TabMyFcs}###myfcs");
            if (tab)
            {
                UiKit.ActiveTabLine();
                MyFcsView.Draw(plugin, now);
            }
        }

        // TESTE: tirar depois da fase de testes.
        if (TestTools.Enabled && plugin.IsDevBuild)
        {
            using var tab = ImRaii.TabItem($"{(L.English ? "Test" : "Teste")}###test");
            if (tab)
            {
                UiKit.ActiveTabLine();
                TestTools.Draw(plugin);
            }
        }

        {
            var count = plugin.Link.Manager ? plugin.Link.PendingRequests : 0;
            using var tab = ImRaii.TabItem($"{L.TabFc}{(count > 0 ? $" ({count})" : string.Empty)}###manage");
            if (tab)
            {
                UiKit.ActiveTabLine();
                DrawManage();
            }
            else
            {
                manageLoaded = false;
            }
        }
    }

    // Status da sincronia e engrenagem das configurações, sempre à vista no topo.
    private void DrawToolbar()
    {
        var (color, text) = plugin.SyncState();
        UiKit.Icon(FontAwesomeIcon.Circle, color);
        ImGui.TextColored(UiKit.Muted, text);

        // Ko-fi à esquerda da engrenagem. Sem link, só aparece (desligado) na versão de dev.
        var cog = ImGui.GetFrameHeight() + 4;
        if (Support.Ready || plugin.IsDevBuild)
        {
            ImGui.SameLine(ImGui.GetContentRegionMax().X - cog - Support.KofiButtonWidth() - ImGui.GetStyle().ItemSpacing.X);
            Support.KofiButton(plugin.IsDevBuild);
        }

        ImGui.SameLine(ImGui.GetContentRegionMax().X - cog);
        if (ImGuiComponents.IconButton(FontAwesomeIcon.Cog))
            plugin.OpenSettings();
        UiKit.Tooltip(L.TabSettings);
    }

    private void DrawOverview(FcView view, long now)
    {
        if (!plugin.Config.OnboardingDone)
            DrawWelcome(view);

        if (plugin.CurrentCharacterOtherFc)
        {
            UiKit.Icon(FontAwesomeIcon.UserSecret, UiKit.Muted);
            using (ImRaii.PushColor(ImGuiCol.Text, UiKit.Muted))
                ImGui.TextWrapped(plugin.CurrentCharacterAlt ? L.AltNow(Plugin.AltLabel(plugin.Data)) : L.OtherFcNow);
            ImGui.Spacing();
        }

        var markers = Markers(view, now);
        using (var timeline = ImRaii.Child("##timeline", new Vector2(-1, TimelineView.Height(markers)), true))
        {
            if (timeline)
                TimelineView.Draw(markers, now, Timeline.ValidDays(plugin.Config.TimelineDays), days =>
                {
                    plugin.Config.TimelineDays = days;
                    plugin.SaveConfig();
                });
        }

        using var grid = ImRaii.Table("##cards", 2, ImGuiTableFlags.SizingStretchSame);
        if (!grid)
            return;

        // A altura de cada linha de cartões acompanha o cartão com mais linhas, para nada ficar cortado.
        var subsLines = Math.Max(1, view.Subs.Count) + (WorstCondition(view) < RepairShow ? 1 : 0)
            + (view.Airships.Count > 0 ? view.Airships.Count + 1 : 0);
        // O melhor item do dia ocupa duas linhas, por causa do ícone maior.
        var today = Loot(view).Today;
        var lootLines = today == null ? 1 : 3 + today.BySub.Count;
        var gardenLines = Math.Clamp(view.Plots.Count(p => p.NextWaterAt != 0), 1, 4);
        var buffLines = Math.Max(Math.Max(1, view.Wheels.Count) + 1, 3);

        var top = UiKit.CardHeight(Math.Max(subsLines, lootLines));
        var middle = UiKit.CardHeight(Math.Max(gardenLines, 4));
        ImGui.TableNextColumn();
        UiKit.Card("##c-subs", FontAwesomeIcon.Ship, L.TabSubs, top, () => OverviewSubs(view, now));
        ImGui.TableNextColumn();
        UiKit.Card("##c-loot", FontAwesomeIcon.Coins, L.LootToday, top, () => OverviewLoot(today), Theme.Current.Brass);
        ImGui.TableNextColumn();
        UiKit.Card("##c-garden", FontAwesomeIcon.Seedling, L.TabGarden, middle, () => OverviewGarden(view, now), Theme.Current.Leaf);
        ImGui.TableNextColumn();
        UiKit.Card("##c-stock", FontAwesomeIcon.GasPump, L.Supplies, middle, () => OverviewSupplies(view, now), Theme.Current.Sky);
        ImGui.TableNextColumn();
        UiKit.Card("##c-buffs", FontAwesomeIcon.Dharmachakra, L.TabBuffs, UiKit.CardHeight(buffLines), () => OverviewBuffs(view, now), Theme.Current.Brass);
        ImGui.TableNextColumn();
        UiKit.Card("##c-house", FontAwesomeIcon.Home, L.House, UiKit.CardHeight(buffLines), () => OverviewHouse(view, now));
    }

    // Primeira vez: três passos com o que falta, e um botão para cada um.
    private void DrawWelcome(FcView view)
    {
        using var child = ImRaii.Child("##welcome", new Vector2(-1, 140), true);
        if (!child)
            return;

        UiKit.Icon(FontAwesomeIcon.HandSparkles, UiKit.Good);
        ImGui.TextUnformatted(L.Welcome);
        ImGui.Spacing();

        var enabled = plugin.CurrentCharacterEnabled;
        Step(enabled, L.StepCharacter);
        if (!enabled && plugin.CurrentCharacterId != 0)
        {
            ImGui.SameLine();
            if (ImGui.SmallButton(L.EnableCharacter))
                plugin.EnableCurrentCharacter();
        }

        var synced = plugin.Config.SyncEnabled && plugin.Config.ServiceKey.Length > 0;
        Step(synced, L.StepDiscord);
        ImGui.SameLine();
        if (ImGui.SmallButton(L.TabSettings))
            plugin.OpenSettings();

        Step(view.Subs.Count > 0 || view.Supplies != null, L.StepData);

        if (ImGui.Button(L.Done))
        {
            plugin.Config.OnboardingDone = true;
            plugin.SaveConfig();
        }
    }

    private static void Step(bool done, string text)
    {
        UiKit.Icon(done ? FontAwesomeIcon.CheckCircle : FontAwesomeIcon.Circle, done ? UiKit.Good : UiKit.Muted);
        UiKit.Text(text, done ? UiKit.Muted : null);
    }

    private static void OverviewSubs(FcView view, long now)
    {
        if (view.Subs.Count == 0)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoSubs);
            return;
        }

        foreach (var sub in view.Subs.OrderBy(s => s.ReturnTime))
        {
            var state = UiKit.ReturnState(sub.ReturnTime, now);
            UiKit.Text($"{sub.Name}: {state}", UiKit.ReturnColor(sub.ReturnTime, now));
            UiKit.TimeTooltip(sub.ReturnTime);
        }

        var worst = WorstCondition(view);
        if (worst < RepairShow)
        {
            UiKit.Icon(FontAwesomeIcon.Wrench, worst < RepairLow ? UiKit.Bad : UiKit.Soon);
            UiKit.Text(L.Wear($"{Math.Floor(worst)}%"), worst < RepairLow ? UiKit.Bad : UiKit.Soon);
        }

        if (view.Airships.Count == 0)
            return;

        ImGui.TextColored(UiKit.Muted, L.Airships);
        foreach (var ship in view.Airships.OrderBy(s => s.ReturnTime))
        {
            var state = UiKit.ReturnState(ship.ReturnTime, now);
            UiKit.Text($"{ship.Name}: {state}", UiKit.ReturnColor(ship.ReturnTime, now));
            UiKit.TimeTooltip(ship.ReturnTime);
        }
    }

    // Dias desde a última entrada na casa da FC, com a barra até os 45 dias da derrubada.
    private void OverviewHouse(FcView view, long now)
    {
        if (view.House is not { } house)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, plugin.Config.FcHouse.Length == 0 ? L.HouseUnknown : L.HouseNoVisit);
            HouseMarkButton();
            return;
        }

        var ago = Math.Max(0, now - house.VisitedAt);
        var left = Plugin.HouseLimitSeconds - ago;
        // O texto segue os avisos (30 e 40 dias). A barra é o caminho até a derrubada, então é sempre vermelha.
        var color = ago >= 40 * 86400 ? UiKit.Bad : ago >= 30 * 86400 ? UiKit.Soon : UiKit.Good;
        UiKit.Text(ago < 60 ? L.CountedNow : L.HouseVisited(UiKit.DaysOrTime(ago)), color);
        UiKit.TimeTooltip(house.VisitedAt);
        if (house.By is { Length: > 0 } by)
            ImGui.TextColored(UiKit.Muted, L.HouseBy(by));
        UiKit.Bar(Math.Clamp(ago / (float)Plugin.HouseLimitSeconds, 0, 1), L.HouseDemolish(UiKit.DaysOrTime(Math.Max(0, left))), UiKit.Bad);
        HouseMarkButton();
    }

    // Dentro de uma casa que não é a da FC, deixa marcar essa casa sem precisar abrir a oficina.
    private void HouseMarkButton()
    {
        if (plugin.CurrentCharacterAlt || plugin.CurrentHouse is not { } current || current == plugin.Config.FcHouse)
            return;

        if (ImGui.SmallButton(L.HouseMark))
            plugin.MarkCurrentHouse();
        if (plugin.Config.FcHouse.Length > 0)
            UiKit.Tooltip(L.HouseMarkReplace);
    }

    private static void OverviewLoot(LootDay? today)
    {
        if (today == null)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoVoyages);
            return;
        }

        ImGui.TextColored(UiKit.Good, $"{today.Total:N0} gil");
        foreach (var (sub, gil) in today.BySub)
            ImGui.TextUnformatted($"{sub}: {gil:N0}");

        // O item que mais rendeu hoje, somando as viagens, com o ícone do jogo.
        var best = today.Items[0];
        ImGui.Spacing();
        var size = (ImGui.GetTextLineHeight() * 2) + ImGui.GetStyle().ItemSpacing.Y;
        GameIcons.Item(best.ItemId, size);
        ImGui.SameLine();
        using (ImRaii.Group())
        {
            ImGui.TextColored(Theme.Current.Brass, $"{best.Name} ×{best.Count}");
            ImGui.TextColored(UiKit.Muted, $"{L.BestItem} · {best.Value:N0} gil");
        }
    }

    private void OverviewGarden(FcView view, long now)
    {
        var watered = GardenPlots(view, now);
        if (watered.Count == 0)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoPlots);
            return;
        }

        foreach (var (plot, summary) in watered.Take(4))
        {
            if (plot.NextWaterAt == 0)
            {
                UiKit.Text($"{plot.Name}: {L.ReadyCount(summary.Ready)}", UiKit.Muted);
                continue;
            }

            UiKit.Text($"{plot.Name}: {PlotState(plot, now)}", PlotColor(plot, now));
            UiKit.TimeTooltip(plot.NextWaterAt > now ? plot.NextWaterAt : plot.DieAt);
        }
    }

    private static void OverviewSupplies(FcView view, long now)
    {
        if (view.Supplies is not { } stock)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoSupplies);
            return;
        }

        var (tanksPerRound, kitsPerRepair, subs) = Costs(view);
        var rounds = tanksPerRound > 0 ? stock.Tanks / tanksPerRound : -1;
        UiKit.Text(L.Tanks($"{stock.Tanks:N0}") + EndsAround(view.Forecast?.TanksUntil, now), rounds is >= 0 and < 2 ? UiKit.Bad : null);
        if (rounds >= 0)
        {
            UiKit.Bar(Math.Min(rounds, 10) / 10f, L.Rounds(rounds), rounds < 2 ? UiKit.Bad : rounds < 4 ? UiKit.Soon : UiKit.Good);
            UiKit.Tooltip(L.RoundsHint(tanksPerRound, subs));
        }

        var repairs = kitsPerRepair > 0 ? stock.Kits / kitsPerRepair : -1;
        UiKit.Text(L.Kits($"{stock.Kits:N0}") + (repairs >= 0 ? $" · {L.Repairs(repairs)}" : string.Empty) + EndsAround(view.Forecast?.KitsUntil, now),
            repairs == 0 ? UiKit.Bad : null);
        if (repairs >= 0)
            UiKit.Tooltip(L.RepairsHint(kitsPerRepair, subs));

        foreach (var holder in stock.Holders ?? [])
            ImGui.TextColored(UiKit.Muted, L.Holder(holder.Name, holder.Tanks, holder.Kits));

        var age = now - stock.ObservedAt;
        ImGui.TextColored(UiKit.Muted, age < 60 ? L.CountedNow : L.CountedAgo(UiKit.DaysOrTime(age)));
    }

    // Data em que o estoque acaba pelo gasto dos últimos dias, calculada pelo serviço.
    private static string EndsAround(long? until, long now)
        => until is > 0 && until > now ? $" · {L.EndsAround(UiKit.LocalTime(until.Value, "dd/MM"))}" : string.Empty;

    private static void OverviewBuffs(FcView view, long now)
    {
        if (view.Wheels.Count == 0)
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoWheels);

        foreach (var wheel in view.Wheels.OrderBy(w => w.ReadyTime))
        {
            UiKit.Text($"{wheel.Name}: {Plugin.FormatRemaining(wheel.ReadyTime - now)}", UiKit.TimeColor(wheel.ReadyTime, now));
            UiKit.TimeTooltip(wheel.ReadyTime);
        }

        var active = view.ActiveBuffs.Count(b => b.EndTime == 0 || b.EndTime > now);
        ImGui.TextColored(UiKit.Muted, $"{L.ActiveBuffs}: {active}");
    }

    // Desgaste da peça mais gasta entre todos os subs; 100 quando ainda não foi lido.
    private static double WorstCondition(FcView view)
        => view.Subs.Where(s => s.Details?.Condition != null).Select(s => s.Details!.Condition!.Value).DefaultIfEmpty(100).Min();

    // Os subs saem e são reparados juntos, então uma rodada e um reparo contam todos.
    private static (int TanksPerRound, int KitsPerRepair, int Subs) Costs(FcView view)
    {
        var known = view.Subs.Select(s => s.Details).Where(d => d != null).ToList();
        return (known.Sum(d => d!.TanksPerVoyage), known.Sum(d => d!.RepairKits), known.Count);
    }

    private static void DrawSubs(FcView view, long now)
    {
        if (view.Subs.Count == 0)
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoSubs);
        else
            SubCards.Draw(view.Subs, now, RepairShow, RepairLow);

        if (view.Airships.Count > 0)
        {
            ImGui.Spacing();
            UiKit.Heading(FontAwesomeIcon.Plane, L.Airships);
            using var ships = UiKit.Table("##airships", L.ColAirship, L.ColReturn, L.ColRank);
            if (ships != null)
            {
                foreach (var ship in view.Airships.OrderBy(s => s.ReturnTime))
                {
                    ImGui.TableNextRow();
                    UiKit.Cell(ship.Name);
                    UiKit.Cell(UiKit.ReturnState(ship.ReturnTime, now), UiKit.ReturnColor(ship.ReturnTime, now));
                    UiKit.TimeTooltip(ship.ReturnTime);
                    ImGui.TableNextColumn();
                    if (ship.Details is { Rank: > 0 } details)
                        UiKit.Bar(details.ExpPercent / 100f, $"R{details.Rank} · {details.ExpPercent}%", UiKit.Muted);
                    else
                        ImGui.TextUnformatted("-");
                }
            }
        }

        ImGui.Spacing();
        UiKit.Heading(FontAwesomeIcon.GasPump, L.Supplies);
        OverviewSupplies(view, now);
    }

    private void DrawLoot(FcView view)
    {
        DrawProfit(view);
        ImGui.TextColored(UiKit.Muted, L.LootTitle);
        if (view.Voyages.Count == 0)
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoVoyages);

        var today = GameTime.Today;
        foreach (var day in Loot(view).Days)
        {
            var extra = day.Market > 0 ? $" ({L.IncludesMarket($"{day.Market:N0}")})" : string.Empty;
            var label = $"{day.Day:dd/MM}: {L.DayTotal(day.Market > 0 ? L.About($"{day.Total:N0}") : $"{day.Total:N0}", L.Voyages(day.Voyages))}{extra}###{day.Day:yyyyMMdd}";
            var flags = day.Day == today ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
            if (!ImGui.CollapsingHeader(label, flags))
                continue;

            using var table = UiKit.Table($"##loot{day.Day:yyyyMMdd}", L.ColItem, L.ColCount, L.ColGil);
            if (table == null)
                continue;

            foreach (var item in day.Items)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                GameIcons.Item(item.ItemId, ImGui.GetTextLineHeight());
                ImGui.SameLine();
                ImGui.TextUnformatted(item.Name);
                UiKit.Cell($"{item.Count}");
                UiKit.Cell($"{item.Value:N0}", item.Market ? UiKit.Soon : null);
                if (item.Market)
                    UiKit.Tooltip(plugin.MarketWorld.Length > 0 ? $"{L.MarketPrice}\n({plugin.MarketWorld})" : L.MarketPrice);
            }
        }
    }

    // Lucro das 4 últimas semanas e o ranking das rotas, calculados pelo serviço com as viagens de todos.
    private static void DrawProfit(FcView view)
    {
        if (view.Profit is not { } profit || profit.Weeks.All(w => w.Voyages == 0))
            return;

        UiKit.Heading(FontAwesomeIcon.ChartLine, L.Profit);
        // Semanas da mais antiga para a mais nova; a variação é contra a linha de cima.
        using (var weeks = UiKit.Table("##weeks", L.ColWeek, L.ColGil, L.ColChange, L.ColVoyages, L.ColPerVoyage))
        {
            if (weeks != null)
            {
                RemoteWeek? previous = null;
                foreach (var week in profit.Weeks)
                {
                    ImGui.TableNextRow();
                    UiKit.Cell($"{Day(week.From)} – {Day(week.To)}");
                    UiKit.Cell($"{week.Gil:N0}");
                    var (change, color) = Change(previous?.Gil, week.Gil);
                    UiKit.Cell(change, color);
                    UiKit.Cell($"{week.Voyages}");
                    UiKit.Cell(week.Voyages > 0 ? $"{week.Gil / week.Voyages:N0}" : "-", UiKit.Muted);
                    previous = week;
                }
            }
        }

        if (profit.Routes.Count > 0)
        {
            using var routes = UiKit.Table("##routes", L.ColRoute, L.ColPerVoyage, L.ColPerTank);
            if (routes != null)
            {
                foreach (var route in profit.Routes)
                {
                    ImGui.TableNextRow();
                    UiKit.Cell(route.Route);
                    UiKit.Tooltip(L.Voyages(route.Voyages));
                    UiKit.Cell($"{route.PerVoyage:N0}");
                    UiKit.Cell(route.PerTank > 0 ? $"{route.PerTank:N0}" : "-");
                }
            }
        }

        ImGui.Spacing();
    }

    // +12% em verde, -5% em vermelho (a fonte do Dalamud não garante ▲▼). Sem semana anterior ou sem gil nela, um traço.
    private static (string Text, Vector4? Color) Change(long? before, long now)
    {
        if (before is not > 0)
            return ("-", UiKit.Muted);

        var percent = (now - before.Value) * 100.0 / before.Value;
        return percent switch
        {
            >= 0.5 => ($"+{percent:0}%", UiKit.Good),
            <= -0.5 => ($"-{-percent:0}%", UiKit.Bad),
            _ => ("0%", UiKit.Muted),
        };
    }

    // "2026-11-23" vira "23/11".
    private static string Day(string day) => day.Length == 10 ? $"{day[8..10]}/{day[5..7]}" : day;

    private static void DrawBuffs(FcView view, long now)
    {
        UiKit.Heading(FontAwesomeIcon.Dharmachakra, L.Wheels);
        if (view.Wheels.Count == 0)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoWheels);
        }
        else
        {
            using var wheels = UiKit.Table("##wheels", L.ColBuff, L.ColReady);
            if (wheels != null)
            {
                foreach (var wheel in view.Wheels.OrderBy(w => w.ReadyTime))
                {
                    ImGui.TableNextRow();
                    UiKit.Cell(wheel.Name);
                    UiKit.Cell(Plugin.FormatRemaining(wheel.ReadyTime - now), UiKit.TimeColor(wheel.ReadyTime, now));
                    UiKit.TimeTooltip(wheel.ReadyTime);
                }
            }
        }

        ImGui.Spacing();
        UiKit.Heading(FontAwesomeIcon.Bolt, L.ActiveBuffs);
        var active = view.ActiveBuffs.Where(b => b.EndTime == 0 || b.EndTime > now).ToList();
        if (active.Count == 0)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.None);
            return;
        }

        using var table = UiKit.Table("##active", L.ColBuff, L.ColEnds);
        if (table == null)
            return;

        foreach (var buff in active)
        {
            ImGui.TableNextRow();
            UiKit.Cell(buff.Name);
            UiKit.Cell(buff.EndTime == 0 ? "?" : Plugin.FormatRemaining(buff.EndTime - now), buff.EndTime != 0 && buff.EndTime - now < 3600 ? UiKit.Soon : null);
            UiKit.TimeTooltip(buff.EndTime);
        }
    }

    // Aba FC: todo mundo ligado vê membros e pedidos; botões só para dono e admins.
    private void DrawManage()
    {
        var link = plugin.Link;
        if (!link.Linked)
        {
            ImGui.TextColored(UiKit.Muted, L.NoFcYet);
            return;
        }

        if (link.Pending)
        {
            ImGui.TextColored(UiKit.Soon, L.LinkRequested);
            return;
        }

        if (!manageLoaded)
        {
            manageLoaded = true;
            link.LoadMembers();
        }

        using (ImRaii.Disabled(link.Busy))
        {
            if (ImGuiComponents.IconButton(FontAwesomeIcon.Sync))
                link.LoadMembers();
        }

        if (link.Status.Length > 0)
        {
            ImGui.SameLine();
            ImGui.TextColored(UiKit.Muted, link.Status);
        }

        var requests = link.Members.Where(m => m.Status == "pending").ToList();
        UiKit.Heading(FontAwesomeIcon.UserPlus, L.Requests);
        if (requests.Count == 0)
            ImGui.TextColored(UiKit.Muted, L.NoRequests);

        using (var table = requests.Count == 0 ? null : link.Manager ? UiKit.Table("##requests", L.ColName, L.ColWorld, string.Empty) : UiKit.Table("##requests", L.ColName, L.ColWorld))
        {
            if (table != null)
            {
                foreach (var member in requests)
                {
                    ImGui.PushID(member.Id);
                    ImGui.TableNextRow();
                    UiKit.Cell(member.Name ?? "?");
                    UiKit.Cell(member.World ?? "-", UiKit.Muted);
                    if (!link.Manager)
                    {
                        ImGui.PopID();
                        continue;
                    }

                    ImGui.TableNextColumn();
                    using (ImRaii.Disabled(link.Busy))
                    {
                        if (ImGui.SmallButton(L.Accept))
                            link.Manage("accept", member.Id);
                        ImGui.SameLine();
                        if (Confirmed($"reject{member.Id}", L.Reject))
                            link.Manage("reject", member.Id);
                    }

                    ImGui.PopID();
                }
            }
        }

        UiKit.Heading(FontAwesomeIcon.Users, L.Members);
        using var members = link.Manager ? UiKit.Table("##members", L.ColName, L.ColWorld, L.ColRole, string.Empty) : UiKit.Table("##members", L.ColName, L.ColWorld, L.ColRole);
        if (members == null)
            return;

        foreach (var member in link.Members.Where(m => m.Status != "pending"))
        {
            ImGui.PushID(member.Id);
            ImGui.TableNextRow();
            UiKit.Cell(member.You ? $"{member.Name ?? "?"} ({L.You})" : member.Name ?? "?");
            UiKit.Cell(member.World ?? "-", UiKit.Muted);
            UiKit.Cell(member.Role switch { "owner" => L.RoleOwner, "admin" => L.RoleAdmin, _ => L.RoleMember },
                member.Role == "owner" ? Theme.Current.Brass : member.Role == "admin" ? Theme.Current.Accent : null);
            if (!link.Manager)
            {
                ImGui.PopID();
                continue;
            }

            ImGui.TableNextColumn();

            // O dono mexe em todos; um admin só em membro comum. Ninguém mexe no dono nem em si mesmo.
            var canTouch = !member.You && member.Role != "owner" && (link.IsOwner || member.Role == "member");
            using (ImRaii.Disabled(link.Busy))
            {
                if (canTouch && link.IsOwner)
                {
                    if (ImGui.SmallButton(member.Role == "admin" ? L.Demote : L.Promote))
                        link.Manage(member.Role == "admin" ? "demote" : "promote", member.Id);
                    ImGui.SameLine();
                }

                if (canTouch && Confirmed($"kick{member.Id}", L.Kick))
                    link.Manage("kick", member.Id);
            }

            ImGui.PopID();
        }
    }

    // Recusar e expulsar pedem dois cliques.
    private bool Confirmed(string id, string label)
    {
        var ready = armed == id;
        if (!ImGui.SmallButton(ready ? $"{L.Confirm(label)}###{id}" : $"{label}###{id}"))
            return false;

        armed = ready ? string.Empty : id;
        return ready;
    }

    // Em cima, o estado da plantação. Embaixo, a seção Campos, que só cadastra, renomeia e remove.
    private void DrawGarden(Configuration config, FcView view, long now)
    {
        var watered = GardenPlots(view, now);
        if (watered.Count == 0)
        {
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoWaterYet);
        }
        else
        {
            using var table = UiKit.Table("##garden", L.ColField, L.ColState, L.ColWater, L.ColHarvest);
            if (table != null)
            {
                foreach (var (plot, summary) in watered)
                {
                    config.Plots.TryGetValue(plot.Key, out var record);
                    var hasBeds = record?.Beds.Count > 0;
                    ImGui.PushID(plot.Key);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    var open = hasBeds && openPlots.Contains(plot.Key);
                    // Seta só nos campos com Beds; nos outros, o mesmo espaço vazio, para os nomes ficarem alinhados.
                    // Seta e nome são uma área só: clicar em qualquer um abre e fecha os Beds.
                    var start = ImGui.GetCursorPos();
                    if (hasBeds)
                    {
                        var size = new Vector2(ImGui.GetFontSize() + ImGui.CalcTextSize(plot.Name).X, 0);
                        if (ImGui.Selectable("##beds", false, ImGuiSelectableFlags.None, size))
                        {
                            if (!openPlots.Remove(plot.Key))
                                openPlots.Add(plot.Key);
                        }

                        ImGui.SetCursorPos(start);
                        UiKit.Icon(open ? FontAwesomeIcon.CaretDown : FontAwesomeIcon.CaretRight, UiKit.Muted);
                    }

                    ImGui.SetCursorPosX(start.X + ImGui.GetFontSize());
                    ImGui.TextUnformatted(plot.Name);

                    if (plot.NextWaterAt == 0)
                    {
                        UiKit.Cell(hasBeds ? L.ReadyCount(summary.Ready) : string.Empty, UiKit.Muted);
                        ImGui.TableNextColumn();
                    }
                    else
                    {
                        UiKit.Cell(PlotState(plot, now), PlotColor(plot, now));
                        UiKit.TimeTooltip(plot.NextWaterAt > now ? plot.NextWaterAt : plot.DieAt);
                        ImGui.TableNextColumn();
                        WaterBar(plot, now);
                    }

                    UiKit.Cell(HarvestSummary(plot.NextWaterAt == 0 ? summary with { Ready = 0 } : summary, now), UiKit.Muted);
                    if (summary.NextReadyAt > now)
                        UiKit.TimeTooltip(summary.NextReadyAt);

                    if (open && record != null)
                        DrawBeds(record, now);
                    ImGui.PopID();
                }
            }
        }

        if (ImGui.Button(L.WaterAll))
            plugin.WaterAll("botão Reguei todos agora");

        ImGui.Spacing();
        UiKit.Heading(FontAwesomeIcon.MapMarkerAlt, L.Fields);
        if (config.Plots.Count == 0 && newField == null)
            UiKit.Empty(FontAwesomeIcon.InfoCircle, L.NoPlots);

        if (config.Plots.Count > 0)
        {
            using var fields = UiKit.Table("##fields", L.ColName, L.ColPlace, string.Empty);
            if (fields != null)
            {
                foreach (var (key, record) in config.Plots.OrderBy(p => p.Value.Name))
                {
                    ImGui.PushID(key);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    var name = record.Name;
                    ImGui.SetNextItemWidth(-1);

                    // O nome só é gravado ao sair do campo de texto, para não mandar um nome por letra digitada.
                    ImGui.InputText("##nome", ref name, MaxFieldName);
                    if (ImGui.IsItemDeactivatedAfterEdit() && name.Trim().Length > 0)
                        plugin.RenameField(key, name.Trim());

                    ImGui.TableNextColumn();
                    ImGui.TextColored(UiKit.Muted, $"{(record.Indoor ? L.Inside : L.Outside)} · {Coordinates(key)}");
                    ImGui.TableNextColumn();
                    if (ImGuiComponents.IconButton(FontAwesomeIcon.Trash))
                        plugin.RemovePlot(key);
                    UiKit.Tooltip(L.Remove);
                    ImGui.PopID();
                }
            }
        }

        DrawNewField(config);
    }

    // O "+" só funciona com um canteiro ou vaso da casa selecionado no jogo e que ainda não esteja na lista.
    private void DrawNewField(Configuration config)
    {
        if (newField is { } pending)
        {
            ImGui.SetNextItemWidth(170);
            ImGui.InputText(L.FieldName, ref newFieldName, MaxFieldName);
            ImGui.SameLine();
            using (ImRaii.Disabled(newFieldName.Trim().Length == 0))
            {
                if (ImGui.SmallButton(L.Save))
                {
                    plugin.AddField(pending.Key, newFieldName.Trim(), pending.Indoor);
                    newField = null;
                }
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(L.Cancel))
                newField = null;
            return;
        }

        var target = plugin.FieldTarget();
        var exists = target is { } t && plugin.Data.Plots.ContainsKey(t.Key);
        using (ImRaii.Disabled(target == null || exists))
        {
            if (ImGuiComponents.IconButton(FontAwesomeIcon.Plus) && target is { } chosen)
            {
                newField = (chosen.Key, chosen.Indoor);
                newFieldName = chosen.Name;
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(exists ? L.FieldExists : target == null ? L.AddFieldHint : L.AddField);
    }

    // A chave termina com X, Y e Z do objeto. Mostra X e Z, que é o que muda de um campo para outro.
    private static string Coordinates(string key)
    {
        var parts = key.Split(':');
        return parts.Length >= 7 ? $"X {parts[^3]} · Z {parts[^1]}" : key;
    }

    // Campos com rega ou com Beds lidos.
    private List<(PlotView Plot, BedSummary Summary)> GardenPlots(FcView view, long now)
    {
        var list = new List<(PlotView, BedSummary)>();
        foreach (var plot in view.Plots)
        {
            if (plugin.Config.Plots.TryGetValue(plot.Key, out var record) && record.Beds.Count > 0)
                list.Add((plot, Beds.Summarize(record, now)));
            else if (plot.NextWaterAt != 0)
            {
                list.Add((plot, default));
            }
        }

        return list;
    }

    private static void WaterBar(PlotView plot, long now)
    {
        // Quanto do dia de rega já passou: cheia quando a planta já pode ser regada.
        var passed = 1f - ((plot.NextWaterAt - now) / (float)PlotRecord.WaterIntervalSeconds);
        UiKit.Bar(passed, string.Empty, PlotColor(plot, now) ?? UiKit.Muted);
    }

    private static string HarvestSummary(BedSummary summary, long now)
    {
        var parts = new List<string>();
        if (summary.Ready > 0)
            parts.Add(L.ReadyCount(summary.Ready));
        if (summary.NextReadyAt > now)
            parts.Add(Plugin.FormatRemaining(summary.NextReadyAt - now));
        return string.Join(" · ", parts);
    }

    private void DrawBeds(PlotRecord record, long now)
    {
        foreach (var (number, bed) in record.Beds.OrderBy(b => b.Key))
        {
            ImGui.TableNextRow();
            UiKit.Cell($"   {(record.Indoor ? L.Pot : L.Bed(number))}", UiKit.Muted);
            UiKit.Cell(plugin.SeedName(bed.Seed));

            ImGui.TableNextColumn();
            if (!Beds.IsReady(bed))
            {
                var care = Beds.LastCare(bed);
                if (care > 0)
                {
                    var water = new PlotView(string.Empty, string.Empty, care + PlotRecord.WaterIntervalSeconds, care + Beds.DieAfterSeconds(bed.Seed));
                    WaterBar(water, now);
                    UiKit.Tooltip(PlotState(water, now));
                }
            }

            ImGui.TableNextColumn();
            if (Beds.IsReady(bed))
            {
                UiKit.Bar(1f, L.BedReady, UiKit.Muted);
                continue;
            }

            var readyAt = Beds.EstimatedReadyAt(bed);
            if (readyAt == 0)
            {
                UiKit.Bar(0f, L.BedGrowing, Theme.Current.Leaf);
                continue;
            }

            var grown = (now - bed.PlantedAt) / (float)Math.Max(1, readyAt - bed.PlantedAt);
            var left = readyAt > now ? Plugin.FormatRemaining(readyAt - now) : L.BedGrowing;
            UiKit.Bar(grown, bed.PlantedApprox ? $"~{left}" : left, Theme.Current.Leaf);
            UiKit.TimeTooltip(readyAt);
        }
    }

    // Pronta para regar fica verde; perto de morrer (menos de 3 horas) ou já passada, vermelha.
    private static Vector4? PlotColor(PlotView plot, long now)
        => plot.NextWaterAt > now ? (plot.NextWaterAt - now < 3600 ? UiKit.Soon : null)
            : plot.DieAt > now + (3 * 3600) ? UiKit.Good : UiKit.Bad;

    private static string PlotState(PlotView plot, long now)
    {
        if (plot.NextWaterAt == 0)
            return L.NoWaterYet;
        if (plot.NextWaterAt > now)
            return L.WaterIn(Plugin.FormatRemaining(plot.NextWaterAt - now));
        if (plot.DieAt > now)
            return L.WaterNow(Plugin.FormatRemaining(plot.DieAt - now));
        return plot.DieAt > 0 ? L.WaterLate : L.WaterReady;
    }
}
