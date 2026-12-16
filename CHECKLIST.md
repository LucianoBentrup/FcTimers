# Checklist da 0.11.0

Testes no jogo e no celular antes da release. O plano completo está em `docs/plano-produto-fechado.md` (etapa 1).
A checklist anterior (0.7) fica no histórico do git.

[x] = testado de verdade · [ ] = falta · (depois) = combinado deixar pra depois da release

## App do celular
- [x] QR no plugin: Configurações › App no celular abre o app certo (15/12).
- [ ] QR no bot: `/fcc` › Eventos › App no celular abre o app.
- [ ] Android: instalar pela tela inicial, ligar notificações e receber um aviso de sub.
- [ ] (depois) iPhone: instalar na Tela de Início, ligar notificações e receber um aviso.
- [ ] Avisos velhos: celular desligado um tempo; ao voltar, não chega enxurrada de aviso antigo.
- [ ] Limite de celulares: ligar além do limite e ver o mais antigo sair.

## Alts
- [ ] (depois) Alt de outra FC: o ID da FC carrega, os dados vão pra FC dele, o painel da FC principal não muda e Minhas FCs mostra as duas.
- [ ] (depois) Ordem de login: subs de main e alt voltando em horários diferentes; a fila de Minhas FCs bate com o jogo.

## Plugin
- [ ] Uma noite com a oficina aberta: sem queda de FPS e config salva (otimização da `3c4d8ab`).

## Release
- [ ] Data no `## [0.11.0]` do CHANGELOG.md e do CHANGELOG.pt.md.
- [ ] Versão no csproj, `tools/gerar-repo.ps1`, commit, ff da main, tag, CI grava o Publish, dev até a main.

## Herdado da checklist da 0.7 (ainda aberto)
- [ ] Testar uma coleta completa dos 4 subs e comparar com o relatório do jogo e com o baú.
- [ ] Caso do Tatl (02/11) e os cerca de 225 mil gil de 31/10. Entra no "loot não registrado" (etapa 8 do plano).
