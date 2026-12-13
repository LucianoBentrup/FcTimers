using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace FcTimers.Tests;

public class FcViewTests
{
    private static readonly long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    private static FcView Build(Configuration config, RemoteState? remote = null, LocalReadings? local = null)
        => FcView.Build(config, local ?? new LocalReadings(), remote, 0);

    [Fact]
    public void Viagens_so_sao_refeitas_quando_a_config_ou_o_servico_mudam()
    {
        var config = new Configuration();
        config.Voyages["1:0:100"] = new VoyageRecord { SubName = "Navi", ReturnTime = 100, Items = [new LootItem { ItemId = 1, Count = 1, Value = 10 }] };
        var remote = new RemoteState();
        var first = FcView.Build(config, new LocalReadings(), remote, 0, null, 1);

        Assert.Same(first.Voyages, FcView.Build(config, new LocalReadings(), remote, 0, first, 1).Voyages);
        Assert.NotSame(first.Voyages, FcView.Build(config, new LocalReadings(), remote, 0, first, 2).Voyages);
        Assert.NotSame(first.Voyages, FcView.Build(config, new LocalReadings(), new RemoteState(), 0, first, 1).Voyages);
    }

    [Fact]
    public void Sub_da_casa_antiga_na_mesma_posicao_nao_passa_por_cima_do_atual()
    {
        var config = new Configuration();
        config.Subs["2:0"] = new SubRecord { Name = "Novo", ReturnTime = Now + 100 };
        config.Subs["1:0"] = new SubRecord { Name = "Antigo", ReturnTime = Now - 90 * 86400 };

        Assert.Equal("Novo", Build(config).Subs.Single().Name);
    }

    [Fact]
    public void Vale_a_leitura_mais_recente_do_sub_entre_este_PC_e_o_servico()
    {
        var config = new Configuration();
        config.Subs["1:0"] = new SubRecord { Name = "Navi", ReturnTime = Now + 100 };
        var local = new LocalReadings();
        local.Subs[0] = Now - 60;
        var remote = new RemoteState { Subs = { ["0"] = new RemoteSub { Name = "Navi", ReturnTime = Now + 900, ObservedAt = Now - 10 } } };

        Assert.Equal(Now + 900, Build(config, remote, local).Subs.Single().ReturnTime);

        local.Subs[0] = Now;
        Assert.Equal(Now + 100, Build(config, remote, local).Subs.Single().ReturnTime);
    }

    [Fact]
    public void A_mesma_viagem_dos_dois_PCs_conta_uma_vez_preferindo_a_que_tem_preco_de_market()
    {
        var config = new Configuration();
        config.Voyages["1:0:500"] = new VoyageRecord
        {
            SubName = "Navi",
            ReturnTime = 500,
            Items = [new LootItem { ItemId = 1, Count = 19, Value = 1900 }],
        };
        var remote = new RemoteState
        {
            Voyages =
            [
                new RemoteVoyage { Slot = 0, SubName = "Navi", ReturnTime = 500, Items = [new LootItem { ItemId = 1, Count = 19, Value = 1900, MarketValue = 380000 }] },
            ],
        };

        var voyage = Assert.Single(Build(config, remote).Voyages);
        Assert.Equal(380000, voyage.Voyage.Items.Single().Best);
    }

    [Fact]
    public void Rega_mais_nova_de_outro_PC_vale_e_a_antiga_nao()
    {
        var config = new Configuration();
        config.Plots["k"] = new PlotRecord { Name = "Canteiro 1", WateredAt = Now - 3600 };
        var newer = new RemoteState { Plots = { ["k"] = new RemotePlot { Name = "Canteiro 1", NextWaterAt = Now + 86000, ObservedAt = Now - 60 } } };
        var older = new RemoteState { Plots = { ["k"] = new RemotePlot { Name = "Canteiro 1", NextWaterAt = Now + 1000, ObservedAt = Now - 7200 } } };

        Assert.Equal(Now + 86000, Build(config, newer).Plots.Single().NextWaterAt);
        Assert.Equal(config.Plots["k"].NextWaterAt, Build(config, older).Plots.Single().NextWaterAt);
    }

    [Fact]
    public void Plot_geral_some_quando_um_canteiro_e_regado_depois()
    {
        var config = new Configuration();
        config.Plots[ConfigMigration.GeneralPlot] = new PlotRecord { Name = "Plantação", WateredAt = Now - 7200 };
        config.Plots["k"] = new PlotRecord { Name = "Canteiro 1", WateredAt = Now - 60 };

        Assert.Equal(["k"], Build(config).Plots.Select(p => p.Key));
    }

    [Fact]
    public void Campo_cadastrado_sem_rega_aparece_por_ultimo_e_sem_horario()
    {
        var config = new Configuration();
        config.Plots["novo"] = new PlotRecord { Name = "Cebolas" };
        config.Plots["k"] = new PlotRecord { Name = "Canteiro 1", WateredAt = Now - 60 };

        var plots = Build(config).Plots;
        Assert.Equal(["k", "novo"], plots.Select(p => p.Key));
        Assert.Equal(0, plots[1].NextWaterAt);
    }

    [Fact]
    public void Canteiro_morto_ha_mais_de_2_dias_some()
    {
        var config = new Configuration();
        config.Plots["k"] = new PlotRecord { Name = "Canteiro 1", WateredAt = Now - (5 * 86400) };

        Assert.Empty(Build(config).Plots);
    }

    [Fact]
    public void Estoque_mais_recente_vale_entre_este_PC_e_o_servico()
    {
        var config = new Configuration();
        config.Supplies.ChestPages[5] = new SupplyPage { Tanks = 579, Kits = 65 };
        config.Supplies.ChangedAt = Now - 3600;
        var remote = new RemoteState { Supplies = new RemoteSupplies { Tanks = 495, Kits = 65, ObservedAt = Now - 60 } };

        Assert.Equal(495, Build(config, remote).Supplies!.Value.Tanks);
        Assert.Equal(579, Build(config).Supplies!.Value.Tanks);
    }

    [Fact]
    public void Estoque_soma_o_inventario_de_cada_personagem_e_mostra_quem_tem()
    {
        var config = new Configuration();
        config.Supplies.ChestPages[1] = new SupplyPage { Tanks = 100, Kits = 300 };
        config.Supplies.ChestAt = Now - 3600;
        config.Supplies.Bags = new SupplyPage { Tanks = 5, Kits = 0 };
        config.Supplies.BagsName = "Lu Bentrup";
        config.Supplies.BagsAt = Now - 30;
        config.Supplies.ChangedAt = Now - 30;
        var remote = new RemoteState
        {
            Supplies = new RemoteSupplies
            {
                Tanks = 260, Kits = 376, ObservedAt = Now - 60,
                Chest = new RemoteSupplyCount { Tanks = 200, Kits = 300, ObservedAt = Now - 60 },
                Bags =
                [
                    new RemoteSupplyCount { Name = "Faire Saito", Tanks = 40, Kits = 0, ObservedAt = Now - 600 },
                    new RemoteSupplyCount { Name = "Lu Bentrup", Tanks = 20, Kits = 76, ObservedAt = Now - 900 },
                ],
            },
        };

        var stock = Build(config, remote).Supplies!.Value;
        Assert.Equal(245, stock.Tanks);
        Assert.Equal(300, stock.Kits);
        Assert.Equal(["Faire Saito", "Lu Bentrup"], stock.Holders!.Select(h => h.Name));
        Assert.Equal(5, stock.Holders![1].Tanks);
    }
    [Fact]
    public void Airship_e_sub_na_mesma_posicao_e_horario_sao_viagens_diferentes()
    {
        var config = new Configuration();
        config.Voyages[LootLedger.VoyageKey("1:0", 500)] = new VoyageRecord { SubName = "Navi", ReturnTime = 500, Items = [new LootItem { ItemId = 1, Count = 1, Value = 10 }] };
        config.Voyages[LootLedger.VoyageKey(LootLedger.AirshipKey("1", 0), 500)] = new VoyageRecord { SubName = "Nuvem", ReturnTime = 500, Items = [new LootItem { ItemId = 2, Count = 1, Value = 5 }] };
        var remote = new RemoteState { Voyages = [new RemoteVoyage { Slot = 0, Airship = true, SubName = "Nuvem", ReturnTime = 500, Items = [new LootItem { ItemId = 2, Count = 1, Value = 5 }] }] };

        var voyages = Build(config, remote).Voyages;
        Assert.Equal(2, voyages.Count);
        Assert.Equal("Nuvem", voyages.Single(v => v.Airship).Voyage.SubName);
    }

    [Fact]
    public void Airship_mais_recente_vale_entre_este_PC_e_o_servico()
    {
        var config = new Configuration();
        config.Airships[LootLedger.AirshipKey("1", 2)] = new SubRecord { Name = "Nuvem", ReturnTime = Now + 100 };
        var remote = new RemoteState { Airships = { ["2"] = new RemoteAirship { Name = "Nuvem", ReturnTime = Now + 900, ObservedAt = Now - 10, Rank = 12 } } };

        var ship = Assert.Single(Build(config, remote).Airships);
        Assert.Equal(2, ship.Slot);
        Assert.Equal(Now + 900, ship.ReturnTime);
        Assert.Equal(12, ship.Details!.Rank);
    }

    [Fact]
    public void Visita_mais_recente_na_casa_vale_entre_este_PC_e_o_servico()
    {
        var config = new Configuration { HouseVisitAt = Now - 3600 };
        Assert.Null(Build(new Configuration()).House);
        Assert.Equal(Now - 3600, Build(config).House!.Value.VisitedAt);

        var remote = new RemoteState { House = new RemoteHouse { VisitedAt = Now - 60, By = "Amigo" } };
        Assert.Equal("Amigo", Build(config, remote).House!.Value.By);
    }
}
