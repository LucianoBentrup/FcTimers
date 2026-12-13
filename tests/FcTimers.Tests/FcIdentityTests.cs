using Xunit;

namespace FcTimers.Tests;

public class FcIdentityTests
{
    [Fact]
    public void O_ID_da_FC_vale_mais_que_a_tag()
    {
        var config = new Configuration { FcId = 10, FcTag = "ABC" };

        Assert.False(FcIdentity.IsOtherFc(new CharacterRecord { FcId = 10, FcTag = "XYZ" }, config));
        Assert.True(FcIdentity.IsOtherFc(new CharacterRecord { FcId = 11, FcTag = "ABC" }, config));
    }

    [Fact]
    public void Sem_ID_a_tag_diferente_marca_outra_FC_mas_a_igual_nao_libera()
    {
        var config = new Configuration { FcTag = "ABC" };

        Assert.True(FcIdentity.IsOtherFc(new CharacterRecord { FcTag = "XYZ" }, config));
        Assert.Null(FcIdentity.IsOtherFc(new CharacterRecord { FcTag = "ABC" }, config));
        Assert.Null(FcIdentity.IsOtherFc(new CharacterRecord(), config));
    }

    [Fact]
    public void So_vira_alt_com_os_dois_IDs_conhecidos_e_diferentes()
    {
        Assert.Equal(11UL, FcIdentity.AltFcId(new CharacterRecord { FcId = 11 }, new Configuration { FcId = 10 }));
        Assert.Equal(0UL, FcIdentity.AltFcId(new CharacterRecord { FcId = 10 }, new Configuration { FcId = 10 }));
        // FC do painel sem ID e tag diferente: pode ser a própria FC com tag nova. Bloqueia, mas não separa os dados.
        Assert.Equal(0UL, FcIdentity.AltFcId(new CharacterRecord { FcId = 11, FcTag = "NOVA" }, new Configuration { FcTag = "VELHA" }));
        Assert.Equal(0UL, FcIdentity.AltFcId(new CharacterRecord { FcTag = "XYZ" }, new Configuration { FcId = 10 }));
    }

    [Fact]
    public void Cada_instalacao_ganha_um_ID_de_dono_diferente()
    {
        var first = FcIdentity.NewOwnerId();

        Assert.Equal(32, first.Length);
        Assert.NotEqual(first, FcIdentity.NewOwnerId());
    }
}
