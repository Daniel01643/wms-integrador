# Relatório: CLI --atualizar-i10 (release 2026.12.04-2)

## Entregue
- CLI `--atualizar-i10` no Worker: lê o CSV do retrato, usa só as linhas com `PrecisaUpdate=SIM` (sem duplicados), localiza `NFE<chave>.XML` em Processados/Erro e reenvia a I10 com `tpacao=U` e a IE do XML. Opções: `--simular`, `--limite N`, `--intervalo-ms`, `--saida`, `--pular-ok`. Grava CSV de resultado e para sem registrar a linha se a autenticação do WMS cair.
- Mensagem da I60 para nota já existente distingue o caso de reenvio UPD desligado.
- Documentação: OPERACAO.md (seção 14) e Manual Técnico (8.9).
- Revisão: aprovada (`.agents\tasks\review-atualizar-i10.md`). Limitação: nenhum envio real ao WMS foi testado; por isso o checklist exige simulação e canário antes do lote.

## Testes
- `dotnet build KitWmsIntegrador.sln -c Release`: 0 avisos, 0 erros.
- `dotnet test KitWmsIntegrador.sln -c Release`: 1141 aprovados, 0 falhas, 9 ignorados (total 1150). Base 1132; +9 testes novos.

## Pacote
- `c:\wms-integrador\artifacts\2026.12.04-2\KitWmsIntegrador-2026.12.04-2-win-x64.zip` (46.821.548 bytes), gerado com `deploy\publicar.ps1 -Versao 2026.12.04-2`.
- SHA-256: `3B8E0D23CA4D395CF9DEE5B0EBB0A0FF25704163599EF12382B41805B04AC97B`
- A versão não fica em arquivo do código-fonte, então não houve commit de alteração de versão.
- Deploy não executado, sem push. Passo a passo: `.agents\tasks\checklist-release-2026-12-04-2.md`.

## Esforço
- IA: aprox. 2,0 h (estimado pelo tempo de sessão: implementação, testes e documentação ~1,5 h, conforme o relatório de verificação; pacote, checklist e este relatório ~0,5 h).
- Humano: a informar pelo usuário.
