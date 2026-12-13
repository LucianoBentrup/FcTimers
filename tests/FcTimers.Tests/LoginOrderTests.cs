using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace FcTimers.Tests;

public class LoginOrderTests
{
    private const long Now = 1_800_000_000;

    private static (ulong, string, IReadOnlyList<string>, FcView) Fc(ulong id, string label, params long[] returns)
    {
        var data = new FcData { FcId = id };
        for (var slot = 0; slot < returns.Length; slot++)
            data.Subs[$"{id}:{slot}"] = new SubRecord { Name = $"S{slot}", ReturnTime = returns[slot] };
        return (id, label, [$"Alt {label}"], FcView.Build(data, new LocalReadings(), null, 0));
    }

    [Fact]
    public void Fc_com_sub_esperando_ha_mais_tempo_vem_primeiro_depois_a_proxima_volta_e_sem_sub_no_fim()
    {
        var order = LoginOrder.Build(
        [
            Fc(1, "Vazia"),
            Fc(2, "Depois", Now + 7200, Now + 9000),
            Fc(3, "Pronta", Now - 60, Now + 100),
            Fc(4, "Esperando", Now - 3600),
            Fc(5, "Antes", Now + 600),
        ], Now, DateTime.Today, TimeZoneInfo.Utc);

        Assert.Equal(["Esperando", "Pronta", "Antes", "Depois", "Vazia"], order.Select(s => s.Label));
        Assert.Equal(1, order[1].Ready);
        Assert.Equal(2, order[1].Total);
        Assert.Equal(Now + 100, order[1].NextReturn);
    }
}
