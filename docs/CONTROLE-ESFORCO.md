# Controle de Esforço — Integrador WMS

Registro de esforço do projeto **em horas**, separando **horas humanas** (trabalho do
time: decisões, validação, operação) e **horas de IA** (trabalho do agente Kiro,
estimado pelo tempo de sessão).

> **Regra do projeto:** esforço é estimado e registrado **somente em horas**. Não
> registrar valores monetários (custo, valor/hora, câmbio) neste documento nem na
> apresentação.

## Registro de horas (reconciliado)

Convenção: **horas humanas** são informadas pelo time; **horas de IA** são estimadas
pelo tempo de execução/sessão do agente.

| Data       | Tipo    | Horas | Descrição                                                                                     |
|------------|---------|-------|-----------------------------------------------------------------------------------------------|
| 2026-10-29 | Humana  | 2,00  | Briefing, levantamento do fluxo, regras de negócio, decisões, arquitetura                     |
| 2026-10-29 | IA      | 0,60  | Arquitetura + diagramas, deck inicial, controle de esforço                                    |
| 2026-10-30 | Humana  | 5,00  | Decisões de negócio, validações no WMS, comunicação validada ao vivo, chamado I60             |
| 2026-10-30 | IA      | 1,80  | Stack .NET + 4 etapas de código, testes E2E ao vivo, correções, chamado                       |
| 2026-11-03 | Humana  | 3,00  | Decisões (I50 enriquecida, flag I60, relatório, orquestrador reativo), validações             |
| 2026-11-03 | IA      | 1,50  | Etapa 5 (I50 enriquecida, flag I60, relatório HTML/PDF), início do Orquestrador               |
| 2026-11-04 | Humana  | 4,50  | Etapas 6/7/7b/7c/8, watcher, subpastas, limpeza, e-mail visual, validação REAL até 1196 notas |
| 2026-11-04 | IA      | 2,50  | Orquestrador reativo, relatório refinado, watcher/pacote/e-mail, teste de esforço             |
| 2026-11-05 | Humana  | 4,75  | Etapa 9 (pacote + NSSM + 50 notas), monitoramento/resumo semanal, e-mail por TXT, Etapa 10    |
| 2026-11-05 | IA      | 3,50  | Pacote de instalação, serviço NSSM, e-mail configurável, manuais (Etapa 10)                   |
| 2026-11-06 | Humana  | 6,00  | Virada em PRODUÇÃO, não-XML, placa na I50, TLS 1.2, GetToken resiliente, 5 releases            |
| 2026-11-06 | IA      | 4,50  | Correções TLS/GetToken, tratamento não-XML, placa no XML→WMS, manuais embarcados, releases     |
| Planejada  | Humana  | 1,00  | Apresentação e treinamento                                                                    |
| 2026-11-09 | Humana  | 4,90  | Apresentação (nome, "Aprox.", só horas), resumo semanal no servidor, encerramento, I60 Plano A no homolog |
| 2026-11-09 | IA      | 4,00  | Ajustes do deck, diagnóstico WinRM, encerramento, I60 (código customizado, qtdeVolume, testes, envio manual) — estimado |
| 2026-11-10 | Humana  | 4,50  | I60 Plano A no homolog (testes do código customizado), decisão de pausar; I40 testada no homolog (formato validado, recebimento ok) |
| 2026-11-10 | IA      | 7,50  | Aprox.: Plano A (testes, documentação, perguntas ao fornecedor, 2,5 h) + I40 fase 1 e fase 2 com a tela de devolução (5,0 h) — estimado |
| 2026-11-11 | Humana  | 2,00  | Publicação no GitHub, tela da I40 (busca por chave ou número+série, sem placa), escopo da Puxada TSP |
| 2026-11-11 | IA      | 3,50  | Aprox.: XMLs fora do repositório e travas, tela da I40 com busca por número+série, manuais sem devolução, análise dos ZIPs e escopo da Puxada TSP — estimado |
| 2026-11-12 | Humana  | 4,24  | Puxada TSP (decisões, teste no homolog com ZIPs reais), relatório (tempo, cabeçalho), diagnóstico do 401, escopo I51/I60 e decisões |
| 2026-11-12 | IA      | 7,50  | Aprox.: Puxada TSP (2,5 h), relatório com tempo de integração/cabeçalho/logo e cartão Transportes (2,5 h), apoio ao teste no homolog (0,5 h), escopo, design (3 revisões) e plano da I51/I60 (2,0 h) — estimado |
| 2026-11-13 | Humana  | 5,00  | Testes no homolog (Puxada, TSP, I51/I60 com 7 de 7 associadas), configuração do EDI e do evento da I51 no WMS, decisões (placa, login da devolução, retenção 30 dias, janela de silêncio), comunicado de aprovação |
| 2026-11-13 | IA      | 10,00 | Aprox.: implementação, testes e docs da I51/I60 (2,0 h); TSP com XML solto/subpastas e sem placa (1,2 h); apoio aos testes no homolog e QtdeTotalNotaZero (1,5 h); comunicado e análise do log do servidor (0,8 h); investigação e login da tela de devolução (1,3 h); release: janela de silêncio, alerta da I60, retenção 30 dias, manuais e deck (3,2 h) — estimado |
| 2026-11-16 | Humana  | 4,00  | Decisões da release (tipos de separação, janela, token), contato com a Assist (3 servidores, token por envio), troca do usuário para BRF, configuração da I51 no WMS de produção, acompanhamento das implantações |
| 2026-11-16 | IA      | 10,00 | Aprox.: investigação do 401 no servidor (1,0 h); release 2026.11.16-1 (401 sem Erro, cooldown, PIC;FEF;PLL, silêncio 20 s, manuais e deck) (3,5 h); hotfix 2026.11.16-2 (configuração única das CLIs, configurar-segredos com NSSM) (1,5 h); 2026.11.16-3 (token por envio, conexão nova, diagnóstico por servidor) (2,0 h); implantações, troca de usuário, I51/I60 e tela de devolução em produção (1,0 h); deck final (1,0 h) — estimado |
| 2026-11-17 | Humana  | 2,00  | Monitoramento pós-implantação: cadastro da I60 no WMS, correção do código interno do WMS que duplicava DocCarga, decisões (I60 parada/religada, notas com conversão) |
| 2026-11-17 | IA      | 3,00  | Aprox.: monitoramento das 24 h (0,8 h); identificador da I51 em produção (WEBAPI-I51-Json) (0,5 h); parada, teste manual e religação da I60 (0,7 h); hotfix 2026.11.17-1 (quantidade separada em embalagens) e implantação (1,0 h) — estimado |
| 2026-11-18 | Humana  | 3,00  | Análise do travamento do servidor (memória), definição do Diagnóstico agente integrador (14:00, só TI), alertas técnicos, e-mail da I60 enxuto, acompanhamento da implantação |
| 2026-11-18 | IA      | 7,00  | Aprox.: análise do servidor e dos eventos do Windows (1,0 h); investigação de memória no código (1,0 h); release 2026.11.18-1: diário de diagnóstico, relatório das 14:00, alertas só para TI, amostra de memória, log HTTP, limpeza de logs, e-mail da I60 enxuto, docs e manuais (4,5 h); implantação (0,5 h) — estimado |
| 2026-11-23 | IA      | 1,00  | Aprox.: avaliação de 5 dias em produção, ajuste de configuração (Atrasada 72 h, sem reenvio UPD) — estimado; horas humanas não informadas |
| 2026-12-04 | Humana  | 4,00  | Correção urgente da I10 (IE enviada como ISENTO), decisões do update, conferência no WMS |
| 2026-12-04 | IA      | 3,00  | Aprox.: diagnóstico da causa (0,5 h); hotfix 2026.12.04-1 (IE do XML na I10) e implantação (1,0 h); retrato das empresas cadastradas (0,5 h); CLI --atualizar-i10 (2026.12.04-2), simulação e update de 364 empresas em produção (1,0 h) — estimado |
| 2026-12-08 | Humana  | 1,20  | Manutenção: rejeições "IE do local de Entrega não informada" (20 notas), planilha do WMS, conferência |
| 2026-12-08 | IA      | 0,80  | Aprox.: análise dos XMLs e da I50 (0,4 h); retrato e update da I10 de 20 clientes antigos, 20/20 OK (0,4 h) — estimado |

Subtotal humano (29/10 a 06/11): **25,25 h** + 1,00 h de apresentação/treinamento = **26,25 h**
(entrega inicial, até a produção). Com 09/11: **31,15 h**. Com 10/11: **35,65 h**. Com 11/11: **37,65 h**.
Com 12/11: **41,89 h**. Com 13/11: **46,89 h**. Com 16/11 (fechamento): **50,89 h**. Com 17/11 (monitoramento): **52,89 h**. Com 18/11: **55,89 h**. Com 04/12: **59,89 h**. Com 08/12: **61,09 h**.

## Totais

| Tipo                 | Entrega inicial (até 06/11) | Com retomada (09/11-08/12) |
|----------------------|-----------------------------|-------------------------|
| Humana               | **26,25**                   | **61,09**                  |
| IA (ferramenta)      | **aprox. 14,40**            | **aprox. 71,70**           |
| **Total de esforço** | **aprox. 40,65**            | **aprox. 132,79**          |

O comparativo abaixo e a apresentação usam a **entrega inicial** (do desenho à produção).
09/11 a 11/11 são acabamento, a retomada da I60 (Plano A pausado, aguarda o fornecedor), a
devolução pela I40 (Plano B: formato validado no homolog e tela implementada, fora do manual
oficial) e o escopo da Puxada TSP.
Retomada e manutenção (09/11-08/12): **34,84 h humanas** e **aprox. 57,30 h de IA**.

Em 12/11: **4,24 h humanas** (informadas pelo usuário) e **aprox. 7,50 h de IA** (estimadas pelo tempo
de sessão). Puxada TSP implementada e testada no homolog (ondas TSP criadas; notas pendentes por
proprietária BRF não encontrada, aguarda o fornecedor); relatório com tempo de integração e cabeçalho
novo; I51 como gatilho da I60 em andamento (design aprovado, plano pronto, implementação a partir de 13/11).

Em 13/11: **5,00 h humanas** (informadas pelo usuário) e **aprox. 10,00 h de IA** (estimadas pelo tempo de
sessão e dos workflows). I51 → I60 implementada e **validada no homolog (7 de 7 notas associadas)**; Puxada e
Puxada TSP validadas no homolog; TSP com XML solto e ZIP com subpastas; TSP sem placa; tela de devolução com
login simples; alerta imediato da I60; janela de silêncio e retenção de 30 dias; release preparada (não
publicada no servidor).

Em 16/11 (**fechamento do projeto**): **4,00 h humanas** (informadas pelo usuário) e **aprox. 10,00 h de IA**.
Releases 2026.11.16-1, -2 e -3 publicadas em produção; causa do 401 confirmada pela Assist (3 servidores em
balanceamento, token por envio); usuário do WMS trocado para BRF; I51/I60 e tela de devolução ligadas em
produção. **Projeto finalizado e travado em 16/11/2026**; reabre só para novos ajustes.

Em 17/11 (monitoramento e ajustes de produção): **2,00 h humanas** e **aprox. 3,00 h de IA**. Identificador da I51
corrigido para `WEBAPI-I51-Json`; I60 cadastrada no WMS; I60 parada e religada (duplicação de DocCarga por código
interno do WMS); release 2026.11.17-1 (quantidade separada em embalagens). 610 notas associadas. Monitoramento pelas
manhãs até 20/11.

Em 18/11: **3,00 h humanas** e **aprox. 7,00 h de IA**. O servidor travou por falta de memória causada por outros
sistemas (`node.exe`, PowerBI Gateway); o integrador usava ~155 MB. Release 2026.11.18-1 publicada: Diagnóstico agente
integrador (14:00, só TI), alertas técnicos só para a TI, amostra e alerta de memória, log HTTP em Warning, limpeza dos
logs do NSSM, e-mail da I60 enxuto. 1.153 notas associadas.

Em 23/11: **aprox. 1,00 h de IA** (avaliação de 5 dias; horas humanas não informadas). Em 04/12: **4,00 h humanas**
e **aprox. 3,00 h de IA**: correção urgente da I10 (IE do XML em vez de ISENTO, release 2026.12.04-1) e update de
364 empresas no WMS de produção (release 2026.12.04-2, `--atualizar-i10`, 364 de 364 com sucesso).

Em 08/12 (manutenção): **1,20 h humanas** e **aprox. 0,80 h de IA**: IE de 20 clientes antigos (cadastrados como ISENTO antes do integrador) corrigida via `--atualizar-i10`, 20 de 20 com sucesso.

**A partir de 04/12/2026 o projeto está em modo de manutenção:** novas horas só entram quando houver manutenção do
integrador.

O grosso do esforço humano está em decisões, validação e operação; a IA atua como
multiplicador de produtividade na escrita de código, testes e documentação.

## Comparativo de esforço (ilustrativo)

Ordem de grandeza do ganho em horas frente a referências de mercado. Comparação
ilustrativa do escopo deste integrador — **não** uma equivalência exata.

| Abordagem                          | Esforço              | Observação                                                 |
|------------------------------------|----------------------|------------------------------------------------------------|
| Desenvolvimento tradicional        | aprox. 180 h         | Projeto sob medida, prazo de meses (estimativa de mercado) |
| Assistido por IA (mercado)         | aprox. 110 h         | Ganho típico documentado de aprox. 30 a 55% em código      |
| **Este projeto (Kiro + 1 pessoa)** | **aprox. 26 h** humanas + aprox. 14,4 h de IA | Do desenho à produção, com validação real |

> As horas das abordagens tradicional e assistida por IA são **estimativas de mercado**;
> apenas as horas deste projeto são **medidas** (ver "Registro de horas").

## Notas metodológicas

- **Horas humanas**: informadas pelo time (decisões, validação de credenciais, testes no
  WMS, operação e acompanhamento).
- **Horas de IA**: estimadas pelo tempo de execução/sessão do agente.
- **Estimativas de novas etapas**: sempre em horas humanas e horas de IA, antes de iniciar.
