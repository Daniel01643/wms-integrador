# CLI --atualizar-i10 (I10 com tpacao=U) e mensagem da I60 sem reenvio UPD

A CLI `--atualizar-i10` está no Worker (`AtualizarI10.cs`, acionada em `Program.cs`). Ela lê o CSV do retrato e usa só as linhas com PrecisaUpdate=SIM, sem duplicados. Localiza `NFE<chave>.XML` em Processados/Erro e monta a I10 com `ConstrutorI10` (nova sobrecarga com `tpacao`, padrão "I"). Envia pelo `IClienteWms` compartilhado e grava o CSV de resultado. A mensagem da I60 para JaExiste passou a distinguir `ReenviarComUpdSeJaExiste=false`.

Watch for: nenhum envio real ao WMS foi feito (só cliente falso), confirmado como limitação no relatório de verificação (possível, não bloqueante). O intervalo entre envios e o corte de 300 caracteres não têm teste dedicado (confirmado, não bloqueante).

**Verdict**: APPROVED

## High-level view

A CLI reaproveita a configuração do serviço (`ConfiguracaoAplicacao`), o `ConstrutorI10` e o cliente WMS com guarda de autenticação. O resultado é só uma nova ação "U" sobre o mesmo payload.

Segurança operacional: `--simular` não cria cliente nem exige credenciais. Falha de autenticação interrompe sem gravar a linha, o que a deixa pendente para `--pular-ok`. O código de saída é 1 nesse caso. Token, usuário e senha não são impressos.

A mudança da I60 afeta só o texto da mensagem. Documentação em OPERACAO.md (seção 14) e Manual Técnico (8.9, HTML e PDF) foi atualizada. A evidência de build (0 avisos, 0 erros) e de testes (1141 aprovados, 0 falhas, +9 novos) está no relatório de verificação e na mensagem do commit.

<details>
<summary>Issues (2)</summary>

1. **Sem envio real ao WMS** — rodar `--simular` e depois `--limite 1` em produção antes do lote (possível, não bloqueante).
2. **Intervalo e truncamento sem teste** — o intervalo de pausa e o corte de 300 caracteres da mensagem não têm teste dedicado (confirmado, não bloqueante).

</details>

<details>
<summary>Details</summary>

## Parada por autenticação e reexecução

`AutenticacaoWmsIndisponivelException` encerra o laço sem registrar a linha. O resumo e o código 1 sinalizam a interrupção. O fluxo de reexecução com `--pular-ok` é coerente, porque só linhas com Status OK são puladas. Há teste que cobre a parada na primeira linha sem gravar ERRO.

## Conformidade do commit

O commit não inclui xml, zip ou csv de dados. `docs/CONTROLE-ESFORCO.md`, `docs/controle/*` e `docs/diario/*` não foram tocados. Nos docs alterados não há valores monetários. O `ConstrutorI10` padrão continua com "I", coberto por teste. A mensagem nova da I60 é coberta no teste de ProcessadorI60Separacao.

</details>

<details>
<summary>File map</summary>

AtualizarI10.cs (CLI nova), Program.cs (gatilho), ConstrutorI10.cs (sobrecarga tpacao), ProcessadorI60Separacao.cs (mensagem), AtualizarI10Tests.cs e ProcessadorI60SeparacaoTests.cs (testes), OPERACAO.md e MANUAL-TECNICO (md/html/pdf) (docs), verificacao-atualizar-i10.md (evidência). Diff: `git diff 2b7475d HEAD`.

</details>
