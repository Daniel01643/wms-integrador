# Relatório: hotfix I10 com IE do destinatário (release 2026.12.04-1)

## Causa
`PayloadI10.Ie` tinha o valor padrão `ISENTO` e nenhum código o preenchia. O leitor do XML não lia `dest/IE` nem `dest/indIEDest`. Assim, toda empresa cadastrada pela I10 (inclusive a da nota 16920006) foi enviada como ISENTO.

## Correção (commit 1a0753a)
- `LeitorNotaFiscalXml` lê `dest/IE` e `dest/indIEDest` (`NotaFiscal.DestinatarioIe`, `DestinatarioIndIeDest`).
- `ConstrutorI10.InscricaoEstadual`: CPF envia `ISENTO` (precedência); `indIEDest` 2 ou 9 envia `ISENTO`; IE preenchida é enviada normalizada (sem espaço, ponto, barra e hífen); IE ausente ou vazia envia `ISENTO`.
- Nenhum outro campo da I10 mudou. Atualizados `docs/MAPEAMENTO-DADOS.md` e `docs/TEMPLATES-INTERFACES.md`. Manuais não citam o `ie` da I10 e não foram regenerados.

## Verificação
- `dotnet build KitWmsIntegrador.sln -c Release`: 0 avisos, 0 erros.
- `dotnet test KitWmsIntegrador.sln -c Release`: 1132 aprovados, 0 falhas, 9 ignorados (total 1141). A base era 1125; foram 7 testes novos.
- I50, I60 e I40: não enviam a IE do destinatário nem têm `ISENTO` fixo (busca por `ISENTO` e `"ie"` em `src`: só o `PayloadI10`). Nada foi alterado nelas.

## Pacote
- `c:\wms-integrador\artifacts\2026.12.04-1\KitWmsIntegrador-2026.12.04-1-win-x64.zip` (46.814.189 bytes), gerado com `deploy\publicar.ps1 -Versao 2026.12.04-1`.
- SHA-256: `C6BBA80CCFE386DB3922721F7850E33A1575AA0FB1BE4745E30EEC8F566C9398`
- A versão não fica em arquivo do código-fonte; ela é definida pelo parâmetro `-Versao`. Por isso não houve alteração versionada para a versão.
- Deploy não executado, sem push. Passo a passo: `.agents\tasks\checklist-release-2026-12-04-1.md`.

## Pendência
Atualização em lote da I10 (`tpacao` U) das empresas já cadastradas com ISENTO pelo integrador. Fica para depois, fora deste hotfix.

## Esforço
- IA: aprox. 1,0 h (estimado pelo tempo de execução das sessões: investigação, correção e testes 0,5 h; pacote, checklist e relatório 0,5 h).
- Humano: a informar pelo usuário.
