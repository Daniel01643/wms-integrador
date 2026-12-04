# Verificação: --atualizar-i10 e mensagem da I60 (JaExiste)

Data: 04/12/2026. Branch main, sem push, sem deploy.

## Alterações
- Nova CLI `--atualizar-i10` (src/KitWmsIntegrador.Worker/AtualizarI10.cs), acionada em Program.cs.
- `ConstrutorI10.Construir(nota, tpacao)`: sobrecarga nova; `Construir(nota)` continua com tpacao "I".
- `ProcessadorI60Separacao.FinalizarNormal`: com `ReenviarComUpdSeJaExiste=false` a mensagem passa a ser "Nota já existe no WMS (registrada, sem reenvio UPD)". Com true, texto anterior.
- Docs: docs/OPERACAO.md (seção 14), MANUAL-TECNICO.md (8.9 + linha na tabela da seção 12), HTML e PDF do Manual Técnico regenerados.
- Escolhas: linhas duplicadas e já OK saem como PULADO no resultado; PrecisaUpdate diferente de SIM não aparece no resultado; sem alerta por e-mail na CLI (alerta nulo registrado); parada por autenticação não grava a linha (fica pendente) e sai com código 1.

## Comandos e resultados
1. `dotnet build c:\wms-integrador\KitWmsIntegrador.sln -c Release`: 0 Aviso(s), 0 Erro(s).
2. `dotnet test c:\wms-integrador\KitWmsIntegrador.sln -c Release`: Aprovado 1141, Falha 0, Ignorado 9, Total 1150 (base: 1132 aprovados, 9 ignorados; +9 testes novos, nenhum regrediu).
3. `powershell -File docs\manuais\gerar-manuais.ps1` e Edge headless `--no-pdf-header-footer --print-to-pdf` para MANUAL-TECNICO.pdf (MANUAL-USUARIO não alterado).

## Testes novos (AtualizarI10Tests, 9) e ajustes
- LerCsv com BOM, aspas e ';'; envio com tpacao U e IE do XML (formatada sem pontuação; ISENTO com indIEDest=2), PrecisaUpdate=NAO ignorado, duplicado PULADO, XML achado em subpasta de pacote e em Erro, resultado CSV com cabeçalho e linhas.
- --simular não chama o WMS; --limite 1; SEM_XML (exit 0); resposta de erro (ERRO, exit 1); AutenticacaoWmsIndisponivelException para a execução na 1ª linha, sem gravar ERRO; --pular-ok; ConstrutorI10 padrão "I" e sobrecarga "U".
- ProcessadorI60SeparacaoTests: ExigeUpd_ComReenvioDesligado confere a mensagem nova (e que não contém "não resolveu").

## Não executado
- Nenhum envio real ao WMS (sem credenciais aqui); só testes com cliente falso.
- Esforço (horas): IA ~1,5 h; horas humanas não informadas.