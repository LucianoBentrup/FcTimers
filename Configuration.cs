using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Configuration;

namespace FcTimers;

[Serializable]
public class SubRecord
{
    public string Name { get; set; } = string.Empty;
    public long ReturnTime { get; set; }

    // Volta anterior, para o loot que só chega depois de o sub já ter saído de novo.
    public long PreviousReturnTime { get; set; }

    // Quando este PC viu a volta atual pela primeira vez: perto da hora em que o sub saiu.
    public long ReturnSeenAt { get; set; }

    public SubDetails? Details { get; set; }

    // Hora em que o sub saiu, para a barra da viagem. Só deste PC: o serviço não guarda.
    public long DepartedAt { get; set; }

    // Peças lidas na oficina (casco, popa, proa, ponte), com o desgaste de cada uma. Só deste PC.
    public List<PartRecord> Parts { get; set; } = [];
}

[Serializable]
public sealed record PartRecord
{
    public uint ItemId { get; set; }

    // De 0 a 100.
    public double Condition { get; set; }
}

// Rank, peças, rota e desgaste, lidos quando a lista de subs da oficina é aberta.
[Serializable]
public sealed record SubDetails
{
    public int Rank { get; set; }
    public int ExpPercent { get; set; }

    // Letra da classe de cada peça (casco, popa, proa, ponte), com "+" nas modificadas. Ex.: "S+S+U+C+".
    public string Build { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public int TanksPerVoyage { get; set; }

    // Kits que um reparo completo das 4 peças gasta.
    public int RepairKits { get; set; }

    // Desgaste da peça mais gasta, de 0 a 100. Null enquanto não foi lido.
    public double? Condition { get; set; }
}

[Serializable]
public class WheelRecord
{
    public uint ItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Hours { get; set; }
    public long ReadyTime { get; set; }
}

[Serializable]
public class CharacterRecord
{
    public string Name { get; set; } = string.Empty;

    // Servidor de origem, guardado ao logar. Aparece quando há personagens com o mesmo nome.
    public string World { get; set; } = string.Empty;
    public bool Enabled { get; set; }

    // Tag da FC do personagem, lida ao logar.
    public string FcTag { get; set; } = string.Empty;

    // ID da FC dado pelo jogo, lido no mundo de origem. 0: sem FC ou ainda não lido.
    public ulong FcId { get; set; }

    // True quando o personagem é de outra FC (um alt de sub, por exemplo): ele não lê nem envia nada,
    // para os dados dele não irem para o painel da FC. Volta a false quando ele entra na oficina da FC.
    public bool OtherFc { get; set; }
}

[Serializable]
public class SupplyPage
{
    public int Tanks { get; set; }
    public int Kits { get; set; }
}

[Serializable]
public class SupplyRecord
{
    // Última contagem de cada página do baú da FC (1 a 5) e do inventário de quem joga neste PC.
    public Dictionary<int, SupplyPage> ChestPages { get; set; } = [];
    public SupplyPage Bags { get; set; } = new();

    // Personagem dono do inventário contado em Bags.
    public string BagsName { get; set; } = string.Empty;

    // Quando o total mudou pela última vez. Uma contagem antiga nunca passa por cima de uma mais nova de outro membro.
    public long ChangedAt { get; set; }

    // Quando o baú e o inventário mudaram, cada um. Configs antigas só têm ChangedAt.
    public long ChestAt { get; set; }
    public long BagsAt { get; set; }

    public int ChestTanks => ChestPages.Values.Sum(p => p.Tanks);
    public int ChestKits => ChestPages.Values.Sum(p => p.Kits);
    public long ChestSeenAt => ChestPages.Count == 0 ? 0 : ChestAt != 0 ? ChestAt : ChangedAt;
    public long BagsSeenAt => BagsName.Length == 0 ? 0 : BagsAt != 0 ? BagsAt : ChangedAt;

    public int Tanks => ChestPages.Values.Sum(p => p.Tanks) + Bags.Tanks;
    public int Kits => ChestPages.Values.Sum(p => p.Kits) + Bags.Kits;
}

[Serializable]
public class GardenRecord
{
    // Horário da última rega registrada neste PC.
    public long WateredAt { get; set; }
}

[Serializable]
public class PlotRecord
{
    // Pela wiki, a planta precisa de rega pelo menos 1 vez por dia. Sem rega, as que murcham mais rápido
    // ficam roxas em 24 horas e morrem 24 horas depois. O plugin não sabe a semente, então usa o caso mais curto.
    public const long WaterIntervalSeconds = 24 * 3600;
    public const long DieAfterSeconds = 48 * 3600;

    public string Name { get; set; } = string.Empty;

    // Horário da última rega deste plot registrada neste PC.
    public long WateredAt { get; set; }

    // Vaso dentro de casa ou de quarto privado. Só esses aparecem pelo nome nos avisos do Discord.
    public bool Indoor { get; set; }

    // Quando alguém deu o nome na janela. 0: nome automático, que o plugin pode corrigir sozinho.
    public long NamedAt { get; set; }

    // Chave do objeto no mapa de objetos da casa (HousingObjectManager). 0: ainda sem ligação.
    public ushort ObjectKey { get; set; }

    // Vagas por número do Bed (o vaso usa a 1). Só as plantadas.
    public Dictionary<int, BedRecord> Beds { get; set; } = [];
    public long BedsReadAt { get; set; }

    // Última leitura em que algum Bed mudou (plantou, ficou pronto, colheu). Só ler não conta.
    public long BedsChangedAt { get; set; }
    public List<BedEvent> History { get; set; } = [];

    public long NextWaterAt => WateredAt + WaterIntervalSeconds;
    public long DieAt => WateredAt + DieAfterSeconds;
}

// Dados de uma FC. A Configuration é a FC do painel (o formato do arquivo não muda); as FCs dos alts
// ficam em Configuration.Alts, uma por ID de FC do jogo.
[Serializable]
public class FcData
{
    // Nome da FC no jogo, para a lista Minhas FCs. Vazio na FC do painel até ser lido.
    public string FcName { get; set; } = string.Empty;

    public List<ActiveBuffRecord> ActiveFcBuffs { get; set; } = [];

    // Viagens já entregues ao serviço. Chave: a mesma de Voyages.
    public Dictionary<string, string> SyncedVoyages { get; set; } = [];

    // Chave: "<id da casa>:<slot>:<hora de retorno>"
    public Dictionary<string, VoyageRecord> Voyages { get; set; } = [];

    // Chave: "<id da casa>:<slot>"
    public Dictionary<string, SubRecord> Subs { get; set; } = [];

    // Chave: "<id da casa>:<slot>"
    public Dictionary<string, WheelRecord> Wheels { get; set; } = [];

    // Airships da FC. Chave: "<id da casa>:<slot>". O loot delas fica em Voyages, com a chave "<id da casa>:air:<slot>:<hora>".
    public Dictionary<string, SubRecord> Airships { get; set; } = [];

    // Casa da FC ("<mundo>:<ward>:<plot>"): aprendida pela primeira oficina vista, que fica dentro dela. E a última entrada vista neste PC.
    // Depois disso, só o botão "Esta é a casa da FC" troca a casa. Oficina de outra casa é de outra FC.
    public string FcHouse { get; set; } = string.Empty;

    // True quando a casa foi marcada pelo botão.
    public bool FcHouseManual { get; set; }

    // 0.10.5: subs cujo loot salvo com uma volta antiga (coletado sem o plugin) já foi conferido e trazido para a hora da saída.
    // O loot de cada sub só aparece na memória quando ele é selecionado na oficina, então a conferência é por sub.
    public List<int> LootDatesMoved { get; set; } = [];

    public long HouseVisitAt { get; set; }

    // Tag da FC. Na do painel, aprendida com um personagem dentro da oficina da casa da FC.
    public string FcTag { get; set; } = string.Empty;

    // ID da FC no jogo. Na do painel, aprendido como a tag: na oficina da FC ou no botão "Esta é a casa da FC".
    public ulong FcId { get; set; }

    // Último loot visto na memória de cada slot. Loot novo só é salvo quando muda.
    public Dictionary<int, string> LootSeen { get; set; } = [];

    // Avisos no chat que ainda vão sair. Chave: o que avisa; valor: quando.
    public Dictionary<string, long> AlertWatch { get; set; } = [];

    // Chave: território, ward, plot da casa e posição do plot ou vaso. "geral" quando não dá para saber qual foi.
    public Dictionary<string, PlotRecord> Plots { get; set; } = [];

    public SupplyRecord Supplies { get; set; } = new();
}

[Serializable]
public class Configuration : FcData, IPluginConfiguration
{
    public int Version { get; set; } = ConfigMigration.CurrentVersion;

    // "pt" ou "en". Vazio: segue o idioma do Dalamud.
    public string Language { get; set; } = string.Empty;

    // Mundo ou data center dos preços do market. Vazio: o mundo de origem do último personagem marcado.
    public string MarketWorld { get; set; } = string.Empty;
    public string HomeWorld { get; set; } = string.Empty;
    public string LastCharacterName { get; set; } = string.Empty;

    // Boas-vindas da primeira vez, na Visão geral.
    public bool OnboardingDone { get; set; }

    // Avisos no jogo: o que avisa e como (notificação do Dalamud, chat e som).
    public bool AlertSubs { get; set; } = true;
    public bool AlertWheels { get; set; } = true;
    public bool AlertPlots { get; set; } = true;
    public bool AlertAirships { get; set; } = true;
    public bool AlertHouse { get; set; } = true;
    public bool AlertToast { get; set; } = true;
    public bool AlertChat { get; set; }
    public bool AlertSound { get; set; }
    public int AlertSoundId { get; set; } = 1;
    public uint HomeDataCenter { get; set; }

    // Versão cujo changelog já foi mostrado.
    public string LastChangelogVersion { get; set; } = string.Empty;

    // Chave: ID interno do personagem.
    public Dictionary<ulong, CharacterRecord> Characters { get; set; } = [];

    public bool SyncEnabled { get; set; }
    public string ServiceUrl { get; set; } = string.Empty;
    public string ServiceKey { get; set; } = string.Empty;

    // Log de diagnóstico com cada leitura dos subs e os envios, além dos eventos de loot.
    public bool DetailedLog { get; set; }

    // Dias que a linha do tempo da Visão geral mostra: 1, 3 ou 7.
    public int TimelineDays { get; set; } = 1;

    // ID aleatório desta instalação, gerado uma vez. É o "dono" na ligação com o código da FC.
    public string OwnerId { get; set; } = string.Empty;

    // Nome da FC e do servidor do Discord da última ligação por código, só para mostrar.
    public string LinkedFcName { get; set; } = string.Empty;
    public string LinkedServerName { get; set; } = string.Empty;

    // "pending" até o dono da FC ou um admin aceitar; "member" depois. Papel: owner, admin ou member.
    public string LinkStatus { get; set; } = string.Empty;
    public string LinkRole { get; set; } = string.Empty;

    // Hora (unix) do último celular ligado que este plugin já viu: o próximo avisa "celular novo ligado".
    public long PhonesSeenAt { get; set; }

    // Só para migrar a rega geral da versão de testes. Hoje cada plot tem a sua.
    public GardenRecord Garden { get; set; } = new();

    // FCs dos alts deste PC. Chave: ID da FC no jogo. Nada delas vai para o painel ou o Discord da FC do painel.
    public Dictionary<ulong, FcData> Alts { get; set; } = [];
}
