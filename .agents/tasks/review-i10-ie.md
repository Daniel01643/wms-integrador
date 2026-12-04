# I10 envia a IE do destinatário em vez de ISENTO fixo

A I10 mandava `ie` = "ISENTO" porque `PayloadI10.Ie` tinha esse default e o leitor de XML não lia `dest/IE` nem `dest/indIEDest`. O commit 1a0753a lê os dois campos para `NotaFiscal` e calcula `ie` em `ConstrutorI10.InscricaoEstadual`. CPF, indIEDest 2/9 e IE ausente ou literal "ISENTO" resultam em ISENTO. Nos demais casos vai a IE sem espaços, pontos, barras e hífens.

Watch for: nada bloqueante. Atualização em lote (tpacao U) das empresas já cadastradas está fora do escopo, conforme combinado (confirmed).

**Verdict**: APPROVED

## High-level view

A causa foi corrigida na origem: o leitor extrai IE e indIEDest, e o construtor aplica a regra com CPF tendo precedência. O default do DTO passou a vazio, então um novo caminho que não preencha `ie` enviaria string vazia, mas o único construtor de `EmpresaI10` sempre preenche.

Nenhum outro campo da I10 mudou, e I50/I60/I40 não possuem IE hardcoded. As evidências de build e testes (Release, 0 avisos/erros, 1132 aprovados, +7 testes) estão registradas em `.agents/tasks/notas-i10-ie.md`. Não executei novamente.

<details>
<summary>Issues (1)</summary>

1. **Default vazio do DTO** (possible, baixa) — `EmpresaI10.Ie` agora é `""`; hoje só `ConstrutorI10` cria o DTO e sempre preenche, então não há ação necessária.

</details>

<details>
<summary>Details</summary>

## Regra de IE e cobertura

CPF é detectado pelo documento com 11 dígitos em `DestinatarioCnpj`, que o leitor preenche com o CPF no fallback. A regra confere com o esperado. Os testes sintéticos cobrem IE com dígitos, IE formatada, CPF (mesmo com IE presente), indIEDest=2, indIEDest=9 sem IE, literal ISENTO e ausência dos elementos. O teste existente da nota XML1 (indIEDest=9) continua esperando ISENTO.

Não testado: indIEDest=1 com IE vazia (cai em ISENTO pela regra de IE ausente) e IE com letras. Ambos são menores.

## Higiene do commit

O diff tem 8 arquivos: 4 de código, 1 de testes, 2 de docs e a nota do coder. Não há `*.xml`, `*.zip`, dados reais nem credenciais. `docs/CONTROLE-ESFORCO.md`, `docs/controle/*` e `docs/diario/*` não foram tocados, e não há valores monetários. O Manual Técnico não cita o `ie` da I10, então não precisava de alteração.

</details>

<details>
<summary>File map</summary>

- `ConstrutorI10.cs`: regra `InscricaoEstadual`
- `PayloadI10.cs`: default de `Ie` vazio
- `LeitorNotaFiscalXml.cs`: lê dest/IE e dest/indIEDest
- `NotaFiscal.cs`: dois novos campos
- `ConstrutorI10Tests.cs`: 7 testes novos
- `MAPEAMENTO-DADOS.md`, `TEMPLATES-INTERFACES.md`: regra documentada
- `.agents/tasks/notas-i10-ie.md`: evidências

Diff completo: `git -C c:\wms-integrador diff HEAD~1`.

</details>
