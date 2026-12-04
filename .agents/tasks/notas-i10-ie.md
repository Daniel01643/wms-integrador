# Hotfix I10 `ie` (04/12/2026)

Causa: `PayloadI10.Ie` tinha default "ISENTO" e nada o preenchia; o leitor não lia `dest/IE` nem `dest/indIEDest`.

Correção: `LeitorNotaFiscalXml` lê `dest/IE` e `dest/indIEDest` (`NotaFiscal.DestinatarioIe`, `DestinatarioIndIeDest`). `ConstrutorI10.InscricaoEstadual`: CPF -> ISENTO (precedência); indIEDest 2/9 -> ISENTO; IE preenchida (não literal ISENTO) -> normalizada (sem espaço, ponto, barra, hífen); ausente/vazia -> ISENTO. Nenhum outro campo da I10 foi alterado.

Outras interfaces: I50/I60/I40 não têm IE do destinatário hardcoded (busca por `ISENTO`/`"ie"` em src: só o PayloadI10). Nada alterado.

Manual Técnico/Usuário: não citam o `ie` da I10; HTML/PDF não regenerados. Atualizados MAPEAMENTO-DADOS.md e TEMPLATES-INTERFACES.md.

Verificação (Release): `dotnet build KitWmsIntegrador.sln -c Release` -> 0 avisos, 0 erros. `dotnet test KitWmsIntegrador.sln -c Release` -> 1132 aprovados, 0 falhas, 9 ignorados (base 1125; +7 testes novos).

Fora do escopo: atualização em lote (tpacao U) das empresas já cadastradas com ISENTO.