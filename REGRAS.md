# Regras do painel e da sincronia

## Painel
- Existe uma única mensagem no Discord, sempre editada.
- Ela mostra o status atual, a plantação e o total do loot do dia atual.
- A lista de itens do dia fica fora do painel, para a mensagem ficar leve. O código continua no serviço (`SHOW_ITEMS`) para um bot no futuro.

## Avisos
- Todo aviso marca o cargo @Subs e é apagado 8 horas depois de enviado.
- 1 hora antes de um submarino voltar: "Lembrete: Em 1 hora os submarinos estarão prontos para coleta", com os nomes. Quem volta até 15 minutos depois entra no mesmo lembrete.
- Se faltar menos de 30 minutos quando o serviço puder enviar o lembrete, ele não sai, e só sai o aviso de pronto.
- Quando um submarino volta, sai o aviso de pronto. Submarinos que voltam até 15 minutos um do outro entram no mesmo aviso, que sai quando o último voltar. O lembrete de esquecido segue a mesma regra.
- Plantação, por plot: lembrete 1 hora antes de poder regar, aviso quando pode regar, e um aviso 3, 2 e 1 hora antes de morrer.
- Cada viagem e cada rega avisa uma vez só. Algo visto pela primeira vez quando já estava pronto não gera aviso.
- Quando um buff da mesa da roda fica pronto, sai um aviso marcando @Subs, uma vez só. Buff visto pela primeira vez já pronto não gera aviso. Só vale a mesa da casa da FC.
- A cada 30 minutos o serviço compara a versão atual do jogo (Thaliak) com a que o Dalamud suporta (goatcorp). Enquanto o Dalamud não suporta o patch, o painel mostra "🧩 ⚠️ Dalamud ainda desatualizado", sem aviso nem marcação.
- Lembrete de esquecido: um sub que voltou há mais de 2 horas e não saiu de novo ganha um lembrete, uma vez por viagem. Um vaso de dentro de casa ganha um lembrete quando outro vaso da mesma casa foi regado há 15 minutos ou mais e ele, que já podia ser regado, não foi.
- Nos avisos de plantação, só os vasos de dentro de casa ou de quarto privado aparecem pelo nome. Os canteiros de fora são regados juntos, então aparecem como "a plantação" ou "os canteiros de fora".
- O aviso de estoque baixo diz quantas viagens e rodadas os tanques ainda aguentam.
- O aviso de reparo espera 5 minutos sem leitura nova de sub gasto, para sair um aviso só com todos os subs, e diz quantos kits o reparo de todos gasta. O estoque conta os reparos pelo total dos subs juntos.
- Reparo: quando a peça mais gasta de um sub fica abaixo de 30%, sai um aviso com os subs gastos e os kits que o reparo completo gasta. Ele volta a avisar depois de um reparo.

## Loot do dia
- Só valem as posições de 0 a 3. A 5ª posição da lista do jogo repete um dos 4 submarinos e é ignorada no plugin e no serviço.
- Cada viagem é identificada pelo slot do submarino e pelo horário de retorno.
- O total do dia é sempre recalculado somando todas as viagens daquele dia. Nada zera entre coletas.
- Reler ou reenviar a mesma viagem nunca soma de novo.
- A viagem pertence ao dia em que o submarino voltou, no fuso de Brasília, no painel e na janela do plugin.
- À meia-noite o painel passa a mostrar o novo dia. O serviço guarda as viagens por 120 dias, para o lucro por semana e por mês, e apaga as mais antigas uma vez por dia.
- A viagem de um sub guarda a rota e os tanques que o sub tinha quando o loot chegou. É isso que permite comparar as rotas na seção Lucro do `/fcc`.

## Lucro
- A seção Lucro do `/fcc` e a seção Lucro da aba Loot mostram as últimas 4 semanas (blocos de 7 dias terminando hoje) e as rotas dos subs ordenadas por gil por tanque.
- Viagens de antes da 0.10 não têm rota, então entram nas semanas mas não no ranking das rotas.

## Resumo semanal
- Toda segunda às 9h de Brasília sai uma mensagem no canal, sem marcar ninguém, que não é apagada: gil da semana anterior (segunda a domingo), comparação com a semana antes dela, quem mais rendeu, tanques e kits gastos e o tempo que os subs ficaram prontos esperando sair de novo.
- Na primeira segunda depois de atualizar o serviço, ele só marca a semana. O primeiro resumo sai na segunda seguinte.
- Se o serviço ficar mais de 1 dia sem rodar depois das 9h de segunda, aquela semana é pulada.
- `/resumo desligar` e `/resumo ligar` (Gerenciar servidor) desligam e ligam o resumo.
- O tempo parado é contado da volta do sub até a leitura que viu a viagem nova. Se ninguém com o plugin estava na oficina quando o sub saiu, ele conta a mais. Cada espera conta no máximo 7 dias.

## Airships
- O plugin lê na oficina o nome, a volta, o rank, o XP e o loot de cada airship, como faz com os subs. O jogo não guarda a rota nem o desgaste das airships do mesmo jeito, então eles não aparecem.
- A FC só pode ter 4 viagens ao mesmo tempo, somando subs e airships.
- O loot das airships entra no total do dia e no lucro, com ✈️ na frente do nome. Sub e airship na mesma posição são viagens diferentes.
- Quando uma airship volta, sai o aviso "✈️ ... voltou!", com o mesmo agrupamento de 15 minutos dos subs.

## Casa da FC
- O jogo derruba a casa da FC depois de 45 dias sem nenhum membro entrar nela.
- O plugin aprende qual é a casa da FC pela primeira oficina que vê, que fica dentro dela: mundo, ward e plot. Uma oficina de outra casa depois disso é de outra FC e não troca a casa da FC.
- Para trocar a casa (a FC mudou de casa, ou a primeira oficina vista era de um alt): dentro da casa certa, o card "Casa da FC" da Visão geral mostra o botão "Esta é a casa da FC". Marcar pelo botão troca a casa, libera o personagem que marcou e os que têm a mesma tag de FC.
- Toda vez que um personagem ativo está dentro dessa casa, a entrada é registrada (no máximo de 10 em 10 minutos) e vai ao serviço com o nome do personagem. Vale a entrada mais recente entre os membros.
- O painel mostra "🏠 Última visita na casa" a partir de 7 dias, com ⚠️ a partir de 30.
- Avisos marcando @Subs aos 30, 40 e 44 dias, um por marco. O de 44 dias sai com 🚨. Uma entrada nova recomeça a contagem.
- Só conta quem usa o plugin. Um membro que entra sem o plugin não zera a contagem, então o aviso pode sair à toa, mas nunca deixa de sair.

## Buffs ativos
- Os status do personagem dizem quais buffs estão ativos, e o valor do status indica o nível.
- O tempo só é carregado pelo jogo quando alguém abre a aba de ações. Depois de lido uma vez, o horário de término fica guardado no plugin e no serviço.
- Se o buff surgir com o plugin ligado há pelo menos 1 minuto, o término é estimado em 24 horas. A aba de ações, quando aberta, traz o valor exato.
- Sem horário conhecido, o painel mostra `?` e o horário da leitura. O nível ausente fica só com o nome-base.

## Plantação
- Na aba Plantação do `/fcc`, a seção **Campos** cadastra um canteiro ou vaso: selecione o objeto no jogo e clique em **+** (fica cinza sem um alvo válido ou se o objeto já estiver na lista), dê o nome e salve. A seção só cadastra, renomeia e remove; o estado da rega fica em cima.
- O nome dado na janela vale para todos os PCs e nunca é trocado pelo nome automático. Remover um campo tira ele de todos os PCs; uma rega antiga de outro PC não traz ele de volta. Campo cadastrado e ainda não regado não aparece no painel.
- Os canteiros de fora não têm nome no alvo do jogo; o nome vem do menu ("6th Bed, 2nd Patch" vira "Canteiro 2"). Um nome dado na janela do `/fcc` não é trocado.
- A posição na chave sai sempre com ponto, para a chave ser igual em todos os PCs. Chaves antigas com vírgula viram uma só, ficando a rega mais recente.
- O plot geral "Plantação" some do painel e da janela quando algum canteiro identificado é regado depois dele.
- Cada plot ou vaso tem o seu horário. Ele é identificado pela casa (território, ward e plot), pelo quarto privado quando houver e pela posição do objeto, que só muda se alguém mover o plot.
- O plugin registra a rega quando o jogo mostra "This crop is doing well." (mensagem 4017, canteiros de fora), "The crops appear to be healthy." (3450, vasos de dentro) ou ao plantar (4015), no plot que estiver selecionado. Sem plot selecionado, a rega vai para o plot geral "Plantação". Ainda falta confirmar no jogo que essas mensagens só aparecem nesses momentos.
- Na mão, "Reguei todos agora" ou `/fcc regar` registram a rega em todos os plots conhecidos.
- O próximo horário de regar é 24 horas depois da última rega de cada plot, e o de morrer, 48 horas. Pela wiki, a planta precisa de rega 1 vez por dia; sem rega, as que murcham mais rápido ficam roxas em 24 horas e morrem 24 horas depois. Outras sementes só murcham em 36 ou 48 horas, então o aviso pode chegar antes do necessário, nunca depois.
- Em cada plot, a rega mais recente entre os membros vale, e a de um PC nunca passa por cima de uma mais nova de outro.
- No painel, cada plot tem a sua linha, com o próprio horário. Os avisos juntam os plots que ficam prontos juntos.
- Um plot que morreu há mais de 2 dias some do painel e dos avisos.

## Detalhes dos subs
- Ao abrir a lista de subs na oficina, o plugin lê de cada sub: rank, XP, peças, rota, tanques que a rota gasta e kits de um reparo completo.
- O desgaste das peças é carregado ao entrar na oficina. Vale a peça mais gasta de cada sub.
- No painel, o rank fica ao lado do nome, por exemplo "**Navi** (R130)". Build e rota ficam numa linha discreta no topo quando os 4 subs são iguais; se não forem, cada sub mostra a sua.
- O desgaste aparece no painel abaixo de 50%, com ⚠️ abaixo de 30%.
- Um plugin de versão antiga, que não manda esses dados, não apaga os últimos conhecidos.

## Estoque
- O plugin conta os tanques de ceruleum (item 10155) e os kits de reparo (Magitek Repair Materials, item 10373) no baú da FC e no inventário de quem está jogando.
- O jogo só carrega o baú da FC quando alguém abre. Cada página guarda a última contagem vista, e o total soma as páginas e o inventário.
- A contagem vale a partir de quando mudou. Uma contagem mais antiga nunca passa por cima de uma mais nova de outro membro.
- O painel mostra o estoque só depois da primeira contagem, com um ⚠️ no que estiver baixo.
- Com os detalhes dos subs, o estoque mostra quantas rodadas os tanques aguentam (tanques ÷ soma dos tanques de cada rota) e quantos reparos completos os kits pagam.
- Com menos de 2 rodadas de tanques (ou 120 tanques, enquanto as rotas não são conhecidas) ou 20 kits, sai um aviso marcando @Subs, uma vez só. Ele volta a avisar depois que o estoque for reposto e cair de novo.
- Previsão: o serviço guarda as contagens dos últimos 14 dias e soma só as quedas dos últimos 7 (comprar ou repor não conta como gasto). Com pelo menos 3 dias de contagens, o painel, a seção Estoque do `/fcc` e o plugin mostram "acaba ~dd/mm" para tanques e kits.
- Com a previsão, o aviso de estoque baixo sai quando faltam 5 dias ou menos para acabar, no lugar dos limites fixos.

## Market
- O plugin marca os itens do loot que podem ir para o market e manda junto o mundo dos preços: o mundo de origem do personagem, ou o escolhido em Configurações (mundos do mesmo data center ou o data center inteiro).
- O serviço busca no Universalis a média das vendas recentes de cada item e guarda o preço por 6 horas. O preço fica gravado na viagem, então não muda depois.
- Cada item conta pelo maior valor entre o NPC e o market. O total do dia mostra "≈" e quanto vem do market quando algum item conta pelo market.
- Item de market que vale 100 mil gil ou mais gera um aviso 💎, uma vez por viagem.
- Se o Universalis falhar, o painel sai normalmente e o preço é buscado de novo na próxima atualização.

## Setor novo
- Quando uma viagem desbloqueia um setor, sai um aviso 🗺️ com o nome do setor. Viagens com mais de 1 dia não geram aviso.

## Loot rápido
- O jogo guarda na memória o loot da última viagem coletada de cada sub. O plugin salva o loot quando ele muda, lendo a cada frame dentro da oficina.
- Se o sub já saiu de novo quando o loot chega, a viagem usa a volta anterior.
- Na primeira leitura depois de atualizar, um loot igual a uma viagem já salva não é salvo de novo.

## Personagens
- Cada personagem entra na lista do plugin na primeira vez que loga, desmarcado.
- Só um personagem marcado lê dados do jogo e os envia ao serviço.
- O plugin ignora leituras em duty ou trocando de área, e só aceita uma lista que ficou igual por 5 segundos.
- **Personagem de outra FC** (um alt de sub, por exemplo) nunca lê nem envia nada para a FC do painel, para os subs, o loot, o estoque, a plantação e os buffs dele não irem para o painel no lugar dos de verdade. Ele é reconhecido de 2 jeitos:
  - ao entrar numa oficina que não é a da casa da FC;
  - ao logar com uma tag de FC diferente da tag da FC do painel (aprendida com um personagem dentro da oficina da FC).
- Na lista de personagens das configurações, ele aparece com "outra FC", e a Visão geral avisa quando ele está logado. Entrar na oficina da FC libera o personagem de novo.

## Alts (Minhas FCs)
- Personagem marcado de outra FC, com o ID da FC lido, vira alt: tudo que ele lê (subs, airships, loot, estoque, casa, Wheel Stand, buffs e plantação) fica na FC dele, separada da FC do painel. Sem o ID da FC, nada é lido.
- A casa da FC do alt é aprendida pela primeira oficina que ele vê. Oficina de uma terceira FC não é lida.
- Cada FC de alt sincroniza com o serviço pelo mesmo token da ligação por código, com o ID da FC na rota. O serviço guarda numa FC privada do dono, que não tem canal, painel nem aviso no Discord, e não aparece na FC ligada. Com a chave antiga da FC, o alt não sincroniza.
- Os avisos no jogo saem para cada FC, com a tag da FC na frente. A barra do jogo conta os subs de todas.
- A aba Minhas FCs aparece quando há alt: a ordem de login (FC com sub esperando há mais tempo primeiro, depois a próxima volta), os personagens de cada FC, os subs, o estoque, a última visita na casa e o loot do dia.
- O log enviado por um alt vai para a FC privada dele, não para a FC do painel.

## App no celular
- Abre em <serviço>/app e instala pela tela inicial (no iPhone, as notificações só funcionam depois de adicionar à Tela de Início).
- Ligar: no plugin ligado por código, Configurações › App no celular tem o código fixo da instalação (FCU- e 8 caracteres) e o QR com o link do app e o código, os dois escondidos até o botão de olho. O código não se gasta e vale para a FC ligada e para as FCs dos alts. Escanear abre o app já ligando; dá também para digitar o código. No Safari do iPhone, o app não liga: pede para adicionar à Tela de Início e ligar por lá, com o mesmo código. Cada celular vira um token só de leitura (fca_), que não usa as rotas do plugin.
- Gerar novo código (dois cliques) troca o código; os celulares já ligados continuam. A lista de celulares mostra o aparelho e a data, com Remover, que derruba o token e as notificações dele. Até 5 celulares por pessoa; o sexto derruba o mais antigo. O plugin avisa quando um celular novo liga.
- Sair da FC ou ser removido tira a FC do app; os celulares continuam com as FCs dos alts.
- No Discord, /fcc › Eventos › App no celular mostra o QR só do endereço do app (o código para ligar sai sempre do plugin). A imagem vem de <serviço>/app/qr.png.
- Mostra a FC ligada e as FCs dos alts do dono: ordem de login, subs, airships, plantação, rodas, estoque e casa. Não baixa viagens nem loot.
- Notificações: os mesmos avisos do Discord, sem marcação, com o nome da FC quando há alts. A FC de alt, que não tem Discord, avisa só pelo celular. Cada celular inscrito na FC ligada recebe os avisos dela. O app reenvia a inscrição a cada abertura, então FC de alt nova passa a avisar sozinha.
- Precisa das chaves VAPID no serviço (tools/vapid.mjs gera; a pública no wrangler.toml, a privada como segredo). Sem elas, o app mostra tudo, mas sem o sino.
- Um buff com tempo sai sozinho do painel quando acaba. Um buff ativado com todos offline só aparece na próxima leitura.

## Sincronia entre membros
- O plugin envia o que leu e também recebe o estado do serviço: a cada 1 minuto com a janela aberta, e a cada 5 minutos com ela fechada.
- A janela, a barra do jogo e os avisos no chat juntam o que o PC leu com o que os outros enviaram. Vale a leitura mais recente.
- Sem o serviço, o plugin continua mostrando os dados do próprio PC.
- O plugin só envia o que leu do jogo, nunca o que recebeu de outro membro.
- Toda alteração no serviço passa por um único ponto, uma de cada vez, para um envio não sobrescrever o outro.
- A mesma viagem enviada por 2 pessoas vira um único registro.
- Se 2 leituras da mesma viagem tiverem itens diferentes, fica a que tiver mais itens. Com a mesma quantidade, vale a mais recente.
- O serviço atende uma única FC e identifica cada submarino só pelo slot, então o ID da casa não precisa ser igual nos PCs.
- Leitura sem itens nunca apaga uma viagem.
- Itens são comparados por ID, porque o nome muda conforme o idioma do jogo.
- No status de um submarino, vale a leitura feita por último, usando o horário do servidor em que ela chegou.
- A edição da mensagem é sempre gerada a partir do estado salvo, nunca de um envio isolado.
- Se o Discord falhar ou limitar as edições, o estado continua salvo e a próxima edição corrige o painel.

## Discord: o /fcc
- O app registra um comando só, `/fcc`, com o mesmo nome em qualquer idioma. Ele abre o menu no canal, à vista de todos. Qualquer pessoa clica nas abas e a mesma mensagem muda para todo mundo.
- O menu do canal é igual para todos: não mostra a situação de ninguém nos eventos e sempre mostra Novo evento e Ajustes (a permissão é conferida no clique).
- O que é de uma pessoa só abre numa mensagem que só ela vê: Ajustes, criar evento, ligar ou desligar o lembrete por DM e o log. Dentro dessa mensagem, os botões continuam só para ela.
- Um menu novo no mesmo canal apaga o anterior, para o canal não encher de menus. Com o bot, sempre; sem o bot, só se o anterior tiver menos de 15 minutos.
- Seções: Painel, Subs, Loot (hoje, 7 ou 30 dias), Estoque e Lucro. "Postar no canal" só aparece no menu privado (o do canal já está no canal).
- Ajustes, só para quem tem "Gerenciar servidor": reenviar o painel, agrupar avisos, ligar ou desligar o resumo semanal, baixar o log do plugin e o idioma do menu. A permissão é conferida a cada clique, não só ao abrir o menu.
- O idioma do menu é da FC (padrão português para a FC atual). Os textos das seções ainda vêm em português até a 0.14.
- Os comandos antigos (`/subs`, `/loot`, `/estoque`, `/lucro`, `/painel`, `/avisos`, `/resumo`, `/log`) somem ao registrar o `/fcc`. Enquanto algum ainda aparecer no Discord, ele abre a seção equivalente do `/fcc`.
- Servidor que não é o da FC recebe "ainda não está ligado a uma FC". Na 0.13 essa ligação vem do registro de FCs.

## Discord: o bot
- O painel, os avisos e o resumo semanal saem pelo bot quando há `DISCORD_BOT_TOKEN` e o canal foi escolhido no `/fcc` (Ajustes: Painel aqui, Avisos aqui). Sem isso, continuam pelo webhook.
- Avisos sem canal próprio vão para o canal do painel. Cada aviso guarda por onde saiu, e é apagado pelo mesmo caminho.
- Ao trocar o painel de canal (ou do webhook para o bot), o painel antigo é apagado e sai um novo.
- O painel do bot tem 3 botões embaixo: Loot de hoje, Estoque e Eventos. Cada um abre o `/fcc` já na seção, no canal.
- O bot não lê mensagens nem usa gateway: tudo chega por HTTP e sai pela API.

## Eventos
- Três tipos. **Conteúdo em grupo**: Tank, Healer, DPS, Reserva e Não vou, com 4 (1/1/2), 8 (2/2/4) ou 24 (3/6/15) jogadores. **Encontro** (campo Local) e **Outro** (campo O quê): Vou, Talvez e Não vou, sem limite.
- Quem cria: quem gerencia o servidor e, se escolhido nos Ajustes, um cargo. Todo mundo se inscreve.
- Criar: Eventos, Novo evento, o tipo, um formulário (título, data e hora, campo do tipo, descrição) e uma revisão com tamanho, repetição, onde lembrar e quando. O post vai para o canal escolhido em Eventos aqui.
- A data é lida no fuso da FC: "ter 21:00", "amanhã 20:30", "02/12 21:00", "2026-12-02 21:00", "9pm". Data que já passou ou que não existe é recusada. No post, a hora aparece no fuso de cada membro.
- Clicar num botão inscreve; clicar de novo no mesmo tira. Trocar de botão troca a inscrição.
- Função cheia: a pessoa entra na reserva daquela função. "Reserva" entra na reserva de qualquer função. Quando alguém sai de uma função, sobe o primeiro da reserva que pediu essa função ou qualquer uma. Vaga que já estava livre não puxa ninguém.
- Lembretes: 1 h antes, 15 min antes ou os dois (no máximo 2 por evento). No canal dos avisos, marcando só quem se inscreveu (Talvez também; reserva e Não vou, não). Por DM, só para quem ligou "Lembrete por DM" na seção Eventos. O lembrete é marcado antes de sair, para nunca sair repetido.
- Quem sobe da reserva recebe DM, se ligou a DM.
- Cancelar: quem criou ou quem gerencia. Os inscritos e a reserva são avisados como num lembrete.
- O evento fecha 2 horas depois do início: o post perde os botões. Se repete toda semana, o da semana seguinte é postado na hora, com a lista limpa. Se o post falhar, ele sai no alarme seguinte. Fechado, fica guardado 14 dias.
- No máximo 25 eventos abertos.
- O plugin recebe em `/state` os eventos abertos (título, tipo, hora, inscritos e vagas), sem quem se inscreveu. A ligação entre a conta do Discord e o personagem ainda não existe; tudo que depende dela fica em `service/src/link.js`.

## Ligação por código
- Quem gerencia o servidor abre o `/fcc`, Ajustes, **Código da FC**. Servidor sem FC: o `/fcc` mostra só pra quem gerencia o botão **Criar código da FC**, e o servidor ganha uma FC nova, separada das outras.
- O código tem o formato `FCC-XXXXXX` (6 letras e números, sem 0, O, 1, I, L e U). Maiúscula, minúscula, espaço e traço não importam.
- **Código novo** troca o código: o antigo para de valer na hora, e quem já ligou continua ligado. **Desligar código** impede ligações novas.
- No plugin, o membro cola o código. O serviço responde "FC X no servidor Y" e só liga depois que ele confirma no jogo.
- A primeira ligação grava qual FC do jogo é esta (o ID da FC). Depois disso, só personagem da mesma FC liga com o código.
- A ligação é com o dono (a instalação do plugin), não com cada personagem. Ela devolve um token, que substitui a chave da FC.
- Com o token, o envio de um personagem de outra FC (alt) é aceito e descartado: nada dele entra nesta FC. Só os personagens desta FC ficam guardados.
- 10 códigos errados por hora, por dono e por IP. Depois disso, o serviço recusa até a hora passar.
- Ligar a conta do Discord é opcional e só serve pros eventos e pra DM. No `/fcc`, em Eventos, **Ligar minha conta** mostra um código de 6 dígitos só pra quem pediu, e o dono digita no jogo. O código vale 15 minutos e uma vez só. Uma conta do Discord liga a um dono só.
- **Compatibilidade:** a chave da FC (`FC_KEY`) e o webhook continuam valendo nesta versão, só pra FC antiga. Saem na versão seguinte.

## Estoque
- O plugin conta o baú da FC e o inventário do próprio personagem, e manda os dois separados, com o nome do personagem. Nunca lê o inventário de outro jogador.
- O total é o baú mais o inventário de cada personagem, valendo a contagem mais nova de cada um.
- Quem tem tanques ou materiais de reparo no inventário aparece no card Estoque e na seção Estoque do `/fcc`, uma linha por personagem. O painel do canal mostra só o total.
