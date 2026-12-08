# Encerramento do projeto — KitWms Integrador

Documento curto para quem voltar ao tema. Primeiro fechamento: 09/11/2026. Pausa: 10/11/2026.

> ## MODO DE MANUTENÇÃO (desde 04/12/2026)
> Produção na release **2026.12.04-2**. O projeto foi finalizado em 16/11/2026 e desde 04/12/2026 só recebe
> manutenção do integrador quando necessário. Última manutenção: correção da IE na I10 e update de 364 empresas.

> ## PROJETO FINALIZADO (travado em 16/11/2026)
> Produção na release **2026.11.16-3** (SRVAPPALC02). Puxada e Puxada TSP, I50 com `PIC;FEF;PLL`, janela de
> silêncio de 20 s, retenção de 30 dias, I51 → I60 ligada, tela de devolução no ar
> (`http://SRVAPPALC02:8085/`), token por envio com o usuário BRF. **Só reabrir em caso de novos ajustes.**
> Acompanhamento fora do escopo: Assist (conta BLUEFOOD / servidor que recusava o login), troca da senha do BRF,
> texto real do ENC, aprovação da operação para o fluxo Puxada/TSP, primeiro envio real pela tela de devolução.
> Horas finais em `docs\CONTROLE-ESFORCO.md`.

> *Histórico:* a nota abaixo era o ponto de retomada antes da publicação de 16/11 (já feita).

> **Retomar (histórico):** publicar a release **2026.11.16-1** no servidor seguindo o checklist
> `.agents\tasks\checklist-release-2026-11-16.md` (pacote em `artifacts\2026.11.16-1`, gerado localmente,
> **não enviado ao servidor**; a 2026.11.13-1 nunca foi publicada e está incluída nesta). Antes e depois do deploy,
> rodar `--testar-token`; reprocessar as 383 notas de 15/11 só com o teste OK e com OK do usuário. Ligar I51 e I60
> (e a tela de devolução) só depois do OK do usuário.
> Escopo da I51/I60 em `docs\ESCOPO-I51-I60.md`; resultado do homolog em `docs\ROTEIRO-TESTE-I51-I60.md`.
> Notas TSP do homolog de 12/11 ficaram pendentes por proprietária BRF não encontrada (aguarda o fornecedor).

> **16/11/2026:** release **2026.11.16-1 publicada** no servidor (14:26). Usuário do WMS trocado de BLUEFOOD
> para **BRF** (BLUEFOOD alternava 401/200 no GetToken). Credencial gravada nas variáveis de máquina **e** no
> `AppEnvironmentExtra` do NSSM (serviço reiniciado sem reboot do servidor): numa próxima troca de senha,
> atualizar as duas fontes. As 383 notas de 15/11 em `Erro` **não** foram reprocessadas (a operação
> reimportou do jeito antigo). Detalhes em `.agents\tasks\investigacao-401.md`.
> **16/11/2026, 15:58:** hotfix **2026.11.16-2 publicado** (carregador de configuração único para o serviço e as
> CLIs; `--testar-token` mostra host e porta; `configurar-segredos.ps1` atualiza também o NSSM). Teste pós-deploy:
> `GetToken: HTTP 200 OK (friozem.assistsoftware.com.br, porta 443)`. A senha do BRF **não** será trocada agora
> (depende da Assist).
> **16/11/2026, ~16:05:** **I51 e I60 ligadas em produção** (`I51:Habilitada=true`, `I60:Habilitada=true` em
> `config\appsettings.Production.json`, copiado também para `app\current`; serviço reiniciado). Log: "Consulta da
> I51 iniciada: identificador=WEBAPI-I51 intervalo=5 min". Primeiro ciclo sem notas aguardando (o TODOS só roda
> quando há nota registrada). Monitorar de 16/11 para 17/11. Para desligar: voltar as duas chaves para `false`,
> copiar o arquivo para `app\current` e reiniciar o serviço.
> **16/11/2026, 18:44:** release **2026.11.16-3 publicada** (token por envio, nova tentativa em conexão nova,
> diagnóstico por servidor do balanceador Oracle `X-Oracle-BMC-LBS-Route`). `--testar-token --vezes 2`: 200 em dois
> servidores diferentes. **Tela de devolução ligada** (`Devolucao:Habilitada=true`, porta 8085, regra de firewall
> "Friozem Devolucao I40 (8085)" no perfil Domínio): `http://SRVAPPALC02:8085/` ou `http://200.200.200.213:8085/`;
> `/api/saude` = `{"status":"ok"}`. Primeiro pacote na versão nova (18:22, 578 notas, 559 integradas, 19 pendentes por
> placa "em outra operação" no WMS) entrou na I51 aguardando separação.
> **17/11/2026 (monitoramento):** a I51 falhava com HTTP 400 desde 16/11 18:48 (188 consultas) porque o identificador
> de produção é **`WEBAPI-I51-Json`** (o do homolog é `WEBAPI-I51`). Corrigido no `appsettings.Production.json`
> do servidor (`I51:Identificador`) e reiniciado às 10:12. A I60 (`WEBAPI-I60-Json`) foi cadastrada no WMS de
> produção pelo usuário. Às 10:22: **343 I60 associadas** (311 Puxada + 32 TSP), 0 rejeitadas, 2 com ajuste de
> quantidade; 268 notas aguardam separação. Últimas 24 h: 616 notas em 5 pacotes, 0 em `Erro`, nenhum 401.
> **17/11, 10:46–11:14:** I60 parada a pedido do usuário: um código interno do WMS duplicava o DocCarga quando a
> nota de venda (I60) entrava (391 notas associadas até a parada; lista local fora do repositório). Corrigido no WMS,
> 2 notas testadas por `--enviar-i60` (16835288 e 16835323, "Registrado com sucesso", sem duplicar) e marcadas como
> `Associada` no estado antes de religar (backup em `backups\i51-notas-manual_*`). I60 religada às 11:14: 50 I60
> associadas no primeiro ciclo, 443 no total, 0 rejeitadas.
> **17/11, 14:51:** release **2026.11.17-1 publicada**: a I51 passa a usar a quantidade separada em **embalagens**
> (`qtdeEmbalagemSep`, opção `I51:CampoQuantidadeSeparada=Embalagem`). Motivo: produto 5006566 tem conversão
> 1 embalagem = 10 unidades e a I51 devolve `qtdeProdutoSep` em unidades. Antes da correção, 2 notas (16835431 e
> 16835433) foram associadas com 180 e 110 em vez de 18 e 11; por decisão do usuário ficam como estão no WMS.
> Situação na publicação: 610 associadas, 1 aguardando separação, 0 rejeitadas.
> **18/11/2026:** o SRVAPPALC02 travou às 10:09 e 11:41 por memória virtual baixa causada por **outros sistemas**
> (`node.exe` de outras aplicações, inclusive um Next.js em `npm run dev`, e o PowerBI Gateway). O integrador usava
> ~155 MB. A "falha de token" de 09:48–09:56 foram timeouts do servidor sem memória. Release **2026.11.18-1 publicada às
> 18:46**: e-mail diário "Diagnóstico agente integrador" às 14:00 só para a TI (`config\destinatarios-diagnostico.txt`),
> alertas de login só para a TI, amostra de memória a cada 15 min com alerta abaixo de 500 MB livres, log HTTP em
> Warning, limpeza dos logs do NSSM (30 dias), e-mail da I51/I60 com só resumo e problemas no corpo (detalhes no PDF).
> Situação: 1.153 associadas, 839 aguardando separação, 0 rejeitadas.
> **23/11/2026 (avaliação de 5 dias):** serviço estável desde 18/11 18:46 (integrador 146–205 MB, sem crescimento;
> 0 falhas de login em ~2.700 tokens/dia nos 3 servidores do balanceador; diagnóstico das 14:00 enviado todos os dias).
> 3.159 notas associadas. Ocorrências: 28 XMLs vazios (8 notas) num ZIP da PuxadaTSP em 19/11, reenviados e integrados;
> 4 notas "já existe" no WMS; 3 com separação zero; 3 TSP de 17/11 sem separação; 298 alertas de Atrasada num dia.
> **Configuração ajustada no servidor (13:42):** `I51:HorasParaAtraso=72`, `I60:ReenviarComUpdSeJaExiste=false` e
> `I60:TpAcaoReenvioImp=I` — nota que já existe no WMS só é registrada (Rejeitada/JaExiste), sem UPD (decisão do usuário).
> **04/12/2026 — correção urgente da I10:** desde 06/11 a I10 mandava `ie = "ISENTO"` para toda empresa (a IE do
> XML nunca era lida; o modelo tinha "ISENTO" fixo do template). Exemplo: nota 16920006, BEMAX, IE 157135030116.
> Release **2026.12.04-1 publicada às 16:20**: a I10 passa a enviar `dest/IE` do XML (só dígitos); CPF, `indIEDest`
> 2/9 ou IE ausente → "ISENTO". Retenção mantida em 30 dias (decisão do usuário).
> Retrato das empresas cadastradas pelo integrador (diário desde 18/11 + relatórios de 06 a 18/11), no servidor em
> `C:\Friozem\importacao_notas\data\i10-update\empresas-i10_20261204_1626.csv` (dados reais, fora do git): 3.890
> destinatários (689 CNPJ, 3.201 CPF); **364 com IE no XML precisam de update** (todos `indIEDest=1`); 3.526 já
> estão certos como ISENTO. **Update executado em produção em 04/12** (decisão do usuário, sem homolog), com a
> release **2026.12.04-2** (CLI `--atualizar-i10`, publicada às 17:01): simulação 364/364; BEMAX primeiro (tx 148310087,
> "Registrado com sucesso"); depois as outras 363 entre 17:03 e 17:06, **364 de 364 "Registrado com sucesso"**, 0 erros.
> Resultados no servidor: `data\i10-update\resultado-canario.csv` e `resultado-geral.csv`.
> **08/12/2026:** 20 notas de 07/12 rejeitadas na SEFAZ ("IE do local de Entrega não informada") na nota emitida pelo
> WMS. Os XMLs da BRF estão corretos (destinatário com IE, sem grupo `<entrega>`); as empresas eram **anteriores ao
> integrador** (cadastradas como ISENTO no WMS, nunca passaram pela I10). Update por `--atualizar-i10` a partir da
> planilha do WMS: 20 empresas (17 filiais da LEO S A, BAXTER, DEVILLE, SAO MIGUEL ARCANJO, ULTRAGAZ), **20 de 20
> "Registrado com sucesso"** (`data\i10-update\empresas-planilha_20261208.csv` e `resultado-planilha-0812.csv`).
> Outros clientes antigos podem ter o mesmo problema: corrigir pela mesma rotina quando aparecerem.
> **Atenção no servidor:** o PATH de máquina perdeu `C:\Windows\system32`, `C:\Windows` e
> `C:\Windows\System32\WindowsPowerShell\v1.0` (algum instalador sobrescreveu). O integrador não depende disso,
> mas tarefas agendadas e scripts que chamam `schtasks`/`powershell` sem caminho completo falham. Corrigir com a TI.

## 1. Estado na pausa

- Integra NF-e (XML) da pasta de entrada para o WMS Friozem via webservice (I50), **em produção**
  no servidor SRVAPPALC02 (Windows Server 2012 R2), serviço NSSM `Friozem-ImportacaoNotas`.
- Versão em produção: a última documentada é a série **2026.11.06-1 a -5** (diário de 06/11).
  **Conferir no servidor** qual está em `app\current`. **Release 2026.11.16-1 pronta e empacotada
  localmente (self-contained win-x64), ainda NÃO publicada no servidor** (a 2026.11.13-1 foi substituída por ela). Reúne tudo o que estava só no
  repositório: Puxada/Puxada TSP, I40 e tela de devolução (desligada), I51/I60 (desligadas), relatório novo
  e, desta release: janela de silêncio na coleta do pacote (`Pacote:ModoJanela=Silencio`, 20 s de silêncio,
  teto de 180 s; `Fixa` volta ao comportamento antigo), defaults `I60:QtdeVolumeZero` e
  `I60:QtdeTotalNotaZero` em `true`, placa (Puxada normal COM placa, TSP sem), retenção de **30 dias**
  (`Limpeza:DiasRetencao` e `I51:DiasRetencaoEstado`) e alerta imediato da I60 (`I60:AlertaImediato`).
  Desta release (16/11/2026): falha do GetToken (401) **não manda mais nota para `Erro`** (pacote interrompido, notas
  ficam na entrada; cooldown de 1, 2, 5, 10 e 15 min; alerta por e-mail; validade máxima do token de 3 min; CLI
  `--testar-token`; script `deploy\reprocessar-erro-401.ps1`), I50 com `tipoSeparacao` `PIC;FEF;PLL` e
  `tipoSeparacao2` `AGL;FEF;PLL` (geral e item) e silêncio de coleta de 20 s (teto 180 s, estabilização 3 s).
- Resumo semanal de telemetria funcionando (verificado e reenviado em 09/11).
- **Puxada TSP implementada em 12/11/2026** (entra na release 2026.11.13-1, ainda não publicada no servidor):
  pastas `Puxada` e `PuxadaTSP` (e a raiz, aceita como puxada), leitura segura de ZIP, uma onda por ZIP
  na TSP (`TSP-AAAAMMDD-NN-NOME`) e relatório/e-mail com as colunas Tipo e Origem. **Testada no homolog
  com ZIPs reais em 12/11:** ondas criadas e notas enviadas, mas pendentes na interface por proprietária
  BRF não encontrada (aguarda o fornecedor).
- Relatório (12/11): tempo de integração (nível B) no relatório e no e-mail, cabeçalho com logo, título
  "Relatório de Integração", cartão Transportes corrigido.
- **I51 como gatilho da I60** (13/11): implementada e validada no homolog (7 de 7 notas associadas, com
  `qtdeVolume` e `qtdeTotalNota` em 0 e o evento interno do WMS que gera o retorno da separação). Em
  produção fica **desligada** até o OK do usuário e dos pré-requisitos do WMS de produção.
- Último build (16/11): 0 avisos e 0 erros (Release). Testes: **966 aprovados, 9 ignorados (stress), 0 falhas** (detalhes em `.agents\tasks\relatorio-release-1611.md`; em 13/11: 926 aprovados, `relatorio-release-1311.md`).

### Frentes pausadas

| Frente | Estado | Onde está |
|---|---|---|
| **I60 automática (Plano A)** | **Pausada, aguardando o fornecedor.** No homolog: a I50 sobe; o código customizado de pós-processamento grava `QTD_VOLUMES`; com `qtdeVolume = 0` a conferência de volume passa; a I60 para em "quantidade caixa do pedido ... não confere ... 0". Hipótese: falta o vínculo `IDITEMDOCCARGA` do item da nota de venda, que não existe na interface I60. O código de pré-processamento da nota de venda dá `ORA-20901`. A associação **manual pela tela funciona**. I60 segue **desligada** em produção. | `docs\wms-codigo-customizado\HISTORICO-PLANO-A.md` (tentativas e perguntas prontas para o fornecedor) |
| **Devolução pela I40 (Plano B)** | **Formato validado no homolog** (10/11, nota 15671241): `IMP`, partes como no XML, recebimento feito do início ao fim. **Tela implementada e desligada** (`Devolucao:Habilitada=false`), ainda não testada no homolog. Pesquisa por chave **ou por número da nota + série**. **Placa removida da tela e do código** (o `ICD` com placa foi testado e deu "erro na criação do controlador de veículo"; o `IMP` sem placa funcionou). | `docs\ARQUITETURA-PLANO-B-I40.md`, `docs\ROTEIRO-TESTE-I40.md` (seção 9: teste da tela) |

## 2. Mapa rápido

| O quê | Repo (`c:\wms-integrador`) | Servidor |
|---|---|---|
| Código | `src\KitWmsIntegrador.Core`, `src\KitWmsIntegrador.Worker`, `tests\` | `C:\Friozem\importacao_notas\app\current` |
| Config padrão | `src\KitWmsIntegrador.Worker\appsettings.json` | variáveis de ambiente (`WMS__*`, `I60__*`, `Devolucao__*`) |
| Scripts de operação | `deploy\` | `C:\Friozem\importacao_notas\tools\deploy` |
| Entrada de ZIP/XML | — | `C:\Friozem\kitbrf` (`Puxada\`, `PuxadaTSP\` e raiz) |
| Destinatários / telemetria | modelos em `deploy\config-exemplo` e `docs\exemplos` | `config\destinatarios-resumo.txt`, `data\telemetria\` |
| Códigos customizados do WMS | `docs\wms-codigo-customizado` | WMS (homolog) |
| Manuais | `docs\manuais` | `C:\Friozem\importacao_notas\manuais` |
| Apresentação | `docs\apresentacao\apresentacao.html` e `.pdf` | — |
| Histórico e horas | `docs\diario`, `docs\controle`, `docs\CONTROLE-ESFORCO.md` (só horas) | — |

## 3. Dia a dia

Não duplicado aqui. Usar `docs\manuais\MANUAL-USUARIO` (operador), `docs\manuais\MANUAL-TECNICO`
(técnico nível 1), `docs\OPERACAO.md` e `docs\INSTALACAO-SERVIDOR.md` (instalar, publicar release,
rollback, segredos).

## 4. Decisões fechadas

- **I60 desligada por flag** (`I60:Habilitada=false`); código mantido. Opções de diagnóstico:
  `I60:TipoOperacaoNota` (padrão `INE`), `I60:QtdeVolumeZero`, modo manual `--enviar-i60 <xml>`.
- **I40 (devolução):** `tipoNota = DE`, `tipoOperacaoNota = IMP` (padrão), CFOP da venda, partes como
  no XML (`InverterPartes = false`), tela sem login. **Sem placa nem motorista** (removidos em 10/11/2026; `placaVeiculoPrevistoNota` e `nomeMotorista`
  sempre em branco). A tela pesquisa por **chave ou por número + série** (número e série lidos do nome do
  arquivo `NFE<chave>.XML`, CNPJ do depositante, sem pasta `Erro`; mais de uma chave = o colaborador escolhe).
  Modo manual `--enviar-i40 --chave ...` ou `--numero ... --serie ...`.
- **Puxada x Puxada TSP (12/11/2026):** o colaborador salva só ZIPs; tudo em `PuxadaTSP` sobe como TSP
  (uma onda por ZIP, `TSP-AAAAMMDD-NN-NOME`, NOME cortado em 14 caracteres) e tudo em `Puxada` como
  puxada (onda = transporte). XML solto na raiz continua aceito como puxada (Origem `raiz`, opção
  `Pastas:AceitarRaiz`). O relatório mostra Tipo e Origem para corrigir pasta errada. Limites de ZIP em
  `Zip:MaxArquivos` (1000) e `Zip:MaxTamanhoMb` (500). Escopo em `ESCOPO-PUXADA-TSP.md`.
- **Retenção de 30 dias** (ajustada de 60 em 13/11/2026) em `Processados`, `Erro` e `Estado\i51`: a tela de devolução só acha notas dos últimos 30 dias. (Entre 09/11 e 13/11 era 60 dias.)
- **Esforço registrado só em horas** (steering `.kiro\steering\esforco-em-horas.md`).
- **Subpastas por pacote** em `Processados` e `Erro`.
- **Não-XML** vai para `Erro\<pacote>\ExtensaoInvalida` com `.motivo.txt`; temporários ignorados.
- **Placa do veículo** na I50 via `I50:EnviarPlacaVeiculo` (padrão ligado: Puxada normal COM placa) para a Puxada. A **Puxada TSP vai sempre sem placa**
  (13/11/2026): chave própria `I50:EnviarPlacaVeiculoTsp`, padrão `false`.
- **TLS 1.2/1.3 forçado** no cliente HTTP e **GetToken com retry** (causa dos 401 em massa no 2012 R2).
- **401 do GetToken (16/11/2026):** a causa dos 401 de 15/11 (janelas de cerca de 10 min) está do lado do WMS/Assist;
  o integrador não a elimina, mas não perde nota nem martela o WMS (`docs\OPERACAO.md` §12.1, `.agents\tasks\investigacao-401.md`).
- **Tipos de separação da I50:** `PIC;FEF;PLL` (geral) e `AGL;FEF;PLL` (item, `tipoSeparacao2`); coleta com 20 s de silêncio.
- **Resumo semanal**: segunda 12:00 (hora local do servidor).

## 5. Pendências e riscos

| Item | Dono sugerido |
|---|---|
| **Puxada TSP:** testar com ZIP real no homolog (duas rodadas) seguindo `docs\ROTEIRO-TESTE-PUXADA-TSP.md`; validar que o WMS aceita `numeroPlanejamento` igual ao nome da onda | Usuário |
| **Puxada TSP:** criar `Puxada` e `PuxadaTSP` em `C:\Friozem\kitbrf` e publicar a release com a Puxada TSP (`INSTALACAO-SERVIDOR.md`, §3.4c) | Usuário / TI |
| Enviar ao fornecedor as perguntas da I60 (`HISTORICO-PLANO-A.md`) | Usuário |
| Testar a tela de devolução no homolog (`ROTEIRO-TESTE-I40.md`, seção 9) | Usuário |
| Publicar a release 2026.11.16-1 (inclui a 13/11: retenção de 30 dias, janela de silêncio, alerta I60, I40 com a tela desligada), criar a regra de firewall da rede interna e só então ligar a tela | Usuário / TI |
| **Reprocessar as 383 notas de 15/11** em `Erro\pacote_20261115_*` (`deploy\reprocessar-erro-401.ps1 -WhatIf` primeiro), só após `--testar-token` OK e com OK do usuário | Usuário / TI |
| **Perguntas ao fornecedor sobre o 401** (`docs\OPERACAO.md` §12.1) e usuário exclusivo de produção (o homolog usa o mesmo BLUEFOOD) | Usuário |
| **Texto do ENC:** o texto real do WMS para doccarga encerrado ainda não foi capturado; calibrar `I60:PadroesDocCargaEncerrado` com o e-mail de alerta e `Estado\i51\alertas` quando acontecer em produção | Usuário / IA |
| Ligar `I51:Habilitada` e `I60:Habilitada` JUNTAS em produção, só depois de EDI WEBAPI-I51 com WEBSERVI e do evento interno do WMS de produção | Usuário / equipe WMS |
| Homolog: desativar o código customizado de pré-processamento da nota de venda (teste) e voltar "ChecaItensVenda" para SIM | Usuário |
| Homolog: o pós-processamento `QTD_VOLUMES` do DocCarga continua ativo e aborta doccarga sem caixas (`QTDVOL-POS:2`) | Usuário |
| Restaurar o `email.settings.json` local (renomeado para `*.off-teste` no projeto e em `bin` durante os testes) | Usuário / IA |
| Repositório sem remote: o histórico existe só nesta máquina (push para o GitHub do usuário) | Usuário |
| Trocar senhas que apareceram em chat (e-mail, admin do servidor, SMTP) | Usuário / TI |
| 401 do GetToken em janelas de minutos (15/11: 17:27 a 17:38 e 18:34): causa no WMS/Assist, depende de resposta do fornecedor | Usuário / equipe WMS |
| Apresentação e treinamento de 1h | Usuário |
| Atualizar o SO do servidor (2012 R2 fora de suporte) | TI |
| Arquivo local `~/.srv-cred.xml` (credencial WinRM cifrada por DPAPI): mantido por decisão do usuário | Usuário |

## 6. Como retomar

1. Obter o repositório (clonar ou copiar `c:\wms-integrador`) e abrir em .NET 8 SDK.
2. `dotnet build KitWmsIntegrador.sln` e `dotnet test tests\KitWmsIntegrador.Tests\KitWmsIntegrador.Tests.csproj`.
3. Ler o diário mais recente em `docs\diario` (hoje `2026-11-12.md`) e este documento.
4. No servidor: conferir o serviço `Friozem-ImportacaoNotas` (rodando) e a release em `app\current`.
5. Conferir a telemetria: `data\telemetria\ultimo-resumo.txt` e o e-mail de segunda 12:00.
6. I60: ver a resposta do fornecedor e retomar por `HISTORICO-PLANO-A.md`. I40: seguir `ROTEIRO-TESTE-I40.md`.
7. Manuais em `docs\manuais`; regenerar com `powershell -ExecutionPolicy Bypass -File docs\manuais\gerar-manuais.ps1`
   e depois gerar os PDF (ver `docs\manuais\README.md`).
8. PDF da apresentação via Edge headless (salve o HTML em **UTF-8 com BOM** para não quebrar acentos):

   ```powershell
   & 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe' --headless=new --disable-gpu --no-pdf-header-footer "--print-to-pdf=<saida.pdf>" ("file:///" + "<caminho/com/barras/normais>/apresentacao.html")
   ```

9. O `gerar-manuais.ps1` lê a logo base64 da linha 125 de `apresentacao.html` (com fallback para a
   primeira ocorrência); evite reordenar essa parte do arquivo.
