# Controle Mensal — Integrador WMS (KitWmsIntegrador)

Consolida horas (humanas e IA) e marcos por mês. Atualizar ao fechar cada mês.
Detalhe por semana em `docs/controle/SEMANAL.md`; mestre em `docs/CONTROLE-ESFORCO.md` (esforço só em horas).

---

## Outubro/2026 — FECHADO (projeto iniciado em 29/10)

| Semana | Período | Humana | IA | Total |
|--------|---------|--------|-----|-------|
| W44 | 27/10–02/11 (parte em out: 29–31) | 7,0 | 2,4 | 9,4 |
| **Total do mês** | | **7,0** | **2,4** | **9,4** |

> Nota: a semana W44 cruza outubro/novembro. As horas acima (29 e 30/10) são de
> outubro. O que for lançado em 31/10 entra aqui; 01–02/11 entram em novembro.

**Marcos de outubro:**
- Concepção e arquitetura do integrador WMS (BRF/Friozem, SolWMS Assist).
- Decisão de stack: C#/.NET 8 self-contained sob NSSM (Windows Server 2012 R2).
- Descoberta-chave: número do transporte vem do XML (infCpl), planilha dispensável.
- Comunicação REST validada ao vivo: token + I10/I30/I50 OK (~80ms/chamada vs ~12s da tela).
- 4 etapas de código concluídas e aprovadas (esqueleto, parser, cliente, construtores).
- Cadeia de pré-condições mapeada: empresa (I10) + produtos (I30) antes de I50/I60.
- Chamado aberto no fornecedor para a conferência de quantidade da I60.

**Esforço do mês:** em horas — ver `docs/CONTROLE-ESFORCO.md`.

---

## Novembro/2026 — em aberto

| Semana | Período | Humana | IA | Total |
|--------|---------|--------|-----|-------|
| W45 | 03/11–09/11 | 23,15 | 16,0 | 39,15 |
| W46 | 10/11–16/11 | 19,74 | 38,5 | 58,24 |
| W47 | 17/11–23/11 | 5,0 | 11,0 | 16,0 |
| **Total do mês de novembro** | | **47,89** | **65,5** | **113,39** |

## Dezembro/2026 — manutenção

| Semana | Período | Humana | IA | Total |
|--------|---------|--------|-----|-------|
| W49 | 04/12 | 4,0 | 3,0 | 7,0 |
| W50 (parcial) | 08/12 | 1,2 | 0,8 | 2,0 |
| **Total parcial do mês** | | **5,2** | **3,8** | **9,0** |

> 04/12: correção urgente da I10 (IE) e update de 364 empresas no WMS. Projeto em modo de manutenção.

> Em 16/11: releases 2026.11.16-1/-2/-3 em produção; 401 resolvido; I51/I60 e tela de devolução ligadas;
> **projeto finalizado e travado** (reabre só para novos ajustes).

> Em 13/11: I51 → I60 validada no homolog (7 de 7 notas associadas); release preparada, não publicada.

> Em 12/11: Puxada TSP testada no homolog (notas pendentes por proprietária BRF, aguarda o fornecedor);
> relatório com tempo de integração e cabeçalho novo; I51 como gatilho da I60 com design e plano prontos,
> implementação a partir de 13/11. I40 aguarda teste da tela no homolog.

**Realizado em novembro até agora:**
- Etapa 5: I50 enriquecida com dados fiscais, flag para desligar I60, relatório HTML/PDF.
- Orquestrador reativo (Etapa 6) implementado e aprovado (até 3 tentativas, I10/I30
  reativos, pendências registradas).
- Etapa 8 (04/11): relatório HTML/PDF refinado (paisagem, agrupado, identidade Friozem).
- Etapa 7 + 7b + 7c (04/11): watcher contínuo, pacote em "foto", movimentação para
  subpastas por pacote (Processados/Erro), limpeza de 10 dias, e-mail de fechamento com
  identidade visual e assinatura do sistema; teste de esforço local (até 2000 notas).
- Validação REAL no WMS de homolog (04/11): 2, 50, 629 e 1196 notas; 0 erros; webservice
  ~50–150x mais rápido por chamada que a tela.

**Metas restantes de novembro:**
- Fechar a I60 com a resposta do fornecedor.
- Etapa 9: pacote de instalação no servidor (SRVAPPALC02 + NSSM), scripts e validação.
