# Operação — watcher de pasta, pacote, erros e e-mail (Etapa 7)

> **Instalação no servidor (Etapa 9):** o serviço é instalado como `Friozem-ImportacaoNotas` sob
> NSSM, com raiz `C:\Friozem\importacao_notas` e a **pasta de entrada em um share de rede** (fora da
> raiz do app). Os scripts de deploy ficam em `deploy\`; o passo a passo completo (RDP e WinRM,
> publicar/instalar/segredos/TLS/validar/rollback/remover) está em
> [`docs\INSTALACAO-SERVIDOR.md`](INSTALACAO-SERVIDOR.md).
>
> **Manuais (Etapa 10):** guias por público (usuário, técnico nível 1 e agente de IA) estão em
> [`docs\manuais\`](manuais/README.md).

O serviço (hospedado por NSSM) observa a pasta de entrada continuamente, integra os XMLs de NF-e
ao WMS por transporte, move cada arquivo e, ao terminar o pacote, gera o relatório (HTML + PDF) e
envia o resumo por e-mail. A I60 permanece **desligada** (`I60:Habilitada=false`).

## 1. Pastas

Configuradas na seção `Pastas` do `appsettings.json` (override por env, ex.: `Pastas__Entrada`).
`Pastas:Entrada` vazia herda o legado `Entrada:PastaEntrada` (padrão `C:\Envia xml`).
`Processados`, `Erro` e `Estado` relativos resolvem contra a Entrada.

Cada pacote tem a sua **própria subpasta** em `Processados` e em `Erro`, nomeada
`pacote_<yyyyMMdd_HHmmss>` (carimbo no horário **local** do servidor). O identificador da subpasta é o
**mesmo** do nome do relatório daquele pacote (seção 2), o que liga o conteúdo em disco ao relatório.

| Pasta | Conteúdo |
|---|---|
| `<Entrada>\Puxada` | ZIP (ou XML solto) de puxada normal: sobe como `PUXADA`. Ver seção 8. |
| `<Entrada>\PuxadaTSP` | ZIP (ou XML solto) de puxada TSP: sobe como `TSP`, uma onda por ZIP; XMLs soltos formam uma onda sem título. Ver seção 8. |
| `<Entrada>` (raiz) | XML/ZIP solto, aceito como `PUXADA` com Origem `raiz` (se `Pastas:AceitarRaiz=true`). |
| `<Entrada>\Estado\tsp\ondas.json` | Sequencial do dia e onda de cada ZIP TSP (reprocesso). Não apagar com o serviço rodando. |
| `<Entrada>\Estado\tmp` | Extração temporária dos ZIPs; apagada ao fim de cada ZIP. |
| `<Entrada>\Processados\pacote_<yyyyMMdd_HHmmss>\<arquivo>.xml` | Notas integradas, pendentes na interface, integradas com produto a revisar e reprocessos "já existe" — uma subpasta por pacote. |
| `<Entrada>\Erro\pacote_<yyyyMMdd_HHmmss>\<Categoria>\<arquivo>.xml` | Notas não integradas e XMLs inválidos, mais `arquivo.xml.motivo.txt` com o detalhe — a categoria fica **aninhada** sob a subpasta do pacote. |
| `<Entrada>\Estado` | Diário do pacote em andamento (`pacote-atual.jsonl`). Não apagar com o serviço rodando. |
| `Relatorio:PastaSaida` (padrão `relatorios`) | `pacote_<yyyyMMdd_HHmmss>.html` e `.pdf` (mesmo identificador da subpasta do pacote; carimbo no horário local do servidor). |

Categorias de `Erro` (uma pasta por tipo de erro):

- `XmlInvalido`: o XML não pôde ser lido (inclui arquivo truncado).
- `ZipInvalido`: o ZIP não pôde ser aberto (corrompido, com senha, sem XML, acima de `Zip:MaxArquivos`
  ou `Zip:MaxTamanhoMb`); o ZIP vai para essa pasta com `.motivo.txt`.
- `SemTransporte`: sem "Transporte: N" nas informações complementares.
- `ProdutoNaoCadastrado`: produto continua não cadastrado após as tentativas.
- `EmpresaNaoLocalizada`: empresa não localizada pelo WMS.
- `TentativasEsgotadas`: 3 tentativas sem sucesso e sem causa específica na mensagem.
- `Outro`: demais erros (inclui exceção inesperada ao processar o arquivo).

A mensagem tem prioridade sobre o número de tentativas na classificação.

Para mudar a organização, use `Pastas:OrganizacaoErro` (as três modalidades ficam **aninhadas** sob a
subpasta do pacote):

- `PorCategoria` (padrão): `Erro\pacote_<yyyyMMdd_HHmmss>\<Categoria>\arquivo.xml`.
- `PorArquivo`: `Erro\pacote_<yyyyMMdd_HHmmss>\<nome-do-arquivo>\arquivo.xml` (uma pasta por nota com erro).
- `Plana`: `Erro\pacote_<yyyyMMdd_HHmmss>\arquivo.xml`.

Exemplo real de árvore gerada por um pacote (dois arquivos; `a` integrada e `b` com produto não
cadastrado, `OrganizacaoErro=PorCategoria`):

```text
Processados\
  pacote_20250110_090000\
    a.xml
Erro\
  pacote_20250110_090000\
    Outro\
      b.xml
      b.xml.motivo.txt
relatorios\
  pacote_20250110_090000.html
  pacote_20250110_090000.pdf
```

## 2. Ciclo do pacote

O serviço consulta a pasta a cada `Pacote:IntervaloVarreduraSegundos` (polling; o
`FileSystemWatcher` perde eventos em pasta de rede).

O pacote é uma **foto** da pasta de entrada:

1. **Ocioso**: sem pacote aberto. Ao detectar arquivo(s) na entrada (prontos ou ainda estabilizando),
   abre o pacote (**Coletando**). Nesse instante calcula-se **uma única vez** o identificador do pacote
   (`pacote_<yyyyMMdd_HHmmss>` no horário local), usado tanto para a subpasta em `Processados`/`Erro`
   (cada arquivo é movido para lá durante o processamento) quanto para o nome do relatório — garantindo
   que ambos tenham exatamente o mesmo carimbo.
2. **Coletando** (janela de silêncio, padrão desde a release 2026.11.13-1): o pacote fecha a coleta quando
   passam `Pacote:SilencioSegundos` (padrão 20 s) **sem chegar arquivo novo nem mudar o tamanho/data de um
   existente**, ou quando a coleta atinge o teto `Pacote:JanelaMaximaSegundos` (padrão 180 s) contado da
   abertura (o pacote nunca passa disso). Cada arquivo novo ou alterado reinicia a contagem do silêncio,
   então lote pequeno fecha em ~20 s e lote grande, copiado aos poucos, não é dividido em vários pacotes e
   relatórios. O silêncio efetivo nunca é menor que `EstabilizacaoSegundos` (aviso no log da partida se a
   configuração pedir menos). Vale para a raiz, `Puxada` e `PuxadaTSP`. O log registra "Pacote aberto" com
   a janela e "Fim da coleta por ..." com o motivo (silêncio, teto ou janela fixa) e a duração.
   **Voltar ao comportamento antigo sem release**: `Pacote:ModoJanela` = `Fixa` em
   `config\appsettings.Production.json` (reiniciar o serviço): a coleta fecha após `JanelaColetaSegundos`
   (10 s) fixos da primeira detecção e a chegada de novos arquivos não adia a janela.
   No relatório a etapa aparece como "Coleta (janela de silêncio)" (telemetria `EsperaJanelaMs`).
3. **Foto e Processando**: ao fim da coleta, tira-se a foto: os XMLs **prontos** naquele instante formam
   o pacote (lista congelada). Um arquivo só é "pronto" quando tamanho e data ficam iguais por
   `EstabilizacaoSegundos` e o arquivo abre com acesso exclusivo. Registra-se a **primeira e a última
   gravação** (`LastWriteTime`) dos arquivos do pacote (log, corpo do e-mail e cabeçalho do relatório).
   As notas são enviadas **por transporte, em sequência** (todo o transporte A, depois o B). Arquivos que
   chegarem durante o processamento **não entram** no pacote em andamento: formam o **próximo pacote**.
4. **Fechando**: ao terminar a foto, no mesmo ciclo, grava HTML + PDF (sempre) **do pacote**, envia **um
   e-mail só dele** conforme a política, apaga o diário e volta a **Ocioso**. Se houver arquivos na
   entrada, o ciclo seguinte abre o próximo pacote (nova foto).

A quietude (`QuietudeSegundos`) foi **removida**: o fechamento deixou de depender de tempo e acontece
quando a foto termina de ser processada. A chave antiga, se existir no `appsettings`, é ignorada.

Envio por transporte: as notas do mesmo transporte são enviadas juntas e em sequência. Transportes
distintos rodam em paralelo até `Pacote:MaxTransportesConcorrentes` (padrão **1**; **2** é seguro).
A ordem de chegada é criação do arquivo e depois nome.

**Arquivo que nunca estabiliza** (cópia travada, gravação sem fim): fica na entrada, não entra na foto
e não trava o pacote. Depois de `TimeoutArquivoSegundos` (padrão 300 s) vira "instável": um aviso único
no log, e ele **sozinho nunca abre pacote**. Se a foto não tiver nenhum arquivo pronto (só arquivos ainda
em gravação), nenhum relatório vazio é gerado; o serviço volta a Ocioso e aplica **backoff exponencial**
entre fotos (silêncio efetivo × 2, ×4 no modo Silencio, ou `JanelaColetaSegundos` × 2, ×4 no modo Fixa, até `Pacote:BackoffMaximoSegundos`, padrão 120 s), sem
consumir CPU nem entrar em loop de foto. Quando o arquivo estabiliza, entra na foto seguinte. O backoff
vale só para arquivos ainda instáveis: um arquivo **pronto** novo abre pacote sem esperar o backoff.

Falhas: exceção em um arquivo ou transporte não derruba os demais (o arquivo vai para `Erro\Outro`).
Se o relatório não puder ser gravado, o pacote continua em **Fechando** e tenta de novo no ciclo
seguinte (o diário só é apagado após o relatório gravado). Falha de e-mail apenas é logada.

**Reinício do serviço e deduplicação**: o diário é a fonte de verdade. O identificador do pacote é
gravado em cada linha do diário, então a retomada reusa o **mesmo** identificador para reconciliar os
moves na subpasta correta (diário antigo sem o campo recalcula o identificador a partir do início do
pacote como fallback). Na retomada, um arquivo que ainda está na entrada, já tem registro no diário e
não foi regravado depois dele é apenas **movido** (reconciliação, sem reenviar ao WMS); se foi regravado
depois do registro, é tratado como novo. Movimentos
que falharam depois do envio (`MovePendentes`) são repetidos a cada ciclo Ocioso, nunca reenviados.
Como rede de segurança, o relatório mantém **uma linha por arquivo**: se houver dois registros do mesmo
arquivo (ex.: um "integrada" e um "já existia"), vale o **primeiro integrado**; se nenhum foi integrado,
vale o primeiro registrado. Uma nota em voo na queda ainda pode ser reenviada uma vez; o WMS responde "já
existe", ela segue para `Processados` e a mensagem começa com "Já existia no WMS (reprocesso)".
## 3. Limpeza

`Limpeza:Habilitada` (padrão `true`) e `Limpeza:DiasRetencao` (padrão **30**; o Plano B precisa achar o XML da venda original por até 30 dias). Roda na partida e a cada 24 h. A mesma rotina apaga os logs rotacionados do NSSM (`Limpeza:DiasRetencaoLogs`, `Limpeza:PastaLogs`; ver 13.3).
A limpeza opera por **subpasta de pacote**: cada subpasta imediata de `Processados`/`Erro` é removida
**por inteiro** quando toda ela está vencida, usando a **maior** (`LastWriteTimeUtc` mais recente) data
do seu conteúdo — assim um pacote que ainda tenha qualquer arquivo dentro do prazo é preservado inteiro.
Arquivos **soltos** direto na raiz (layout antigo, pré-subpasta) continuam sendo apagados por arquivo.
Só apaga dentro de `Processados` e `Erro`; nunca remove a **raiz** `Processados`/`Erro` nem toca a
Entrada, o `Estado` ou os `relatorios`. Recusa configuração perigosa (Processados/Erro iguais, dentro um
do outro, iguais à Entrada ou raiz de drive) e o serviço não inicia com `Pastas` inválida (erro no log).

## 4. E-mail

Corpo com a identidade visual Friozem: cabeçalho da marca, cartões coloridos por status (Total, Integradas,
Integradas — revisar produto, Pendentes, Não integradas, XMLs inválidos, Transportes), tabela de
erros/pendências (no máximo 20 linhas; quando excede, nota "ver todas no PDF anexo") e, quando tudo integra sem
ressalvas, um bloco verde "sem pendências" no lugar da tabela. No rodapé vai a **assinatura do sistema**
(KitWms Integrador — integração automática de notas fiscais com o WMS; contato `sac@friozem.com.br`;
`www.friozem.com.br`), sem telefones nem pessoas. A logo é embutida por **CID** (imagem inline, não `data:` URI,
para o Outlook não bloquear). Por padrão é a **logo Friozem embutida no programa** (versão negativa, sobre a faixa
azul; na assinatura, sobre um selo azul); `Relatorio:LogoPath` só a substitui por outro PNG. O texto "Friozem" só
aparece se nenhuma logo estiver disponível. Logo após os cartões vem o cartão **"Tempo de integração"** (resumo do
pacote, etapas e, só quando há TSP, a tabela por onda), com **os mesmos números** do relatório HTML/PDF; a geração
do relatório não entra nele (ver `RELATORIO-LOGS.md`, seção "Tempo de integração"). Pacote sem medição (antigo ou
retomado) mostra só o que foi medido, ou omite o cartão. Layout só em tabelas com CSS inline (Outlook). PDF
detalhado segue anexo. **Um e-mail por pacote.** `Email:EnviarQuando`: `Sempre` (padrão: todo pacote fechado envia), `ComProblema` (só se há não integrada, pendente, produto a revisar ou XML
inválido) ou `Nunca`. O envio vem **desligado** (`Habilitado=false`) até o SMTP real ser preenchido em `email.settings.json`. Sem SMTP configurado nada falha: o serviço só registra no log e o relatório fica salvo em disco (`Relatorio:PastaSaida`).

Configuração na seção `Email` (placeholders em `appsettings.json`, **sem senha**):

```json
{
  "Email": {
    "Habilitado": true,
    "Host": "smtp.suaempresa.com.br",
    "Porta": 587,
    "UsarTls": true,
    "Usuario": "integrador@suaempresa.com.br",
    "Remetente": "integrador@suaempresa.com.br",
    "RemetenteNome": "KitWms Integrador",
    "Destinatarios": "operacao@suaempresa.com.br;gestor@suaempresa.com.br",
    "AssuntoPrefixo": "[KitWms]",
    "EnviarQuando": "Sempre",
    "TimeoutSegundos": 60
  }
}
```

Onde colocar o que é local e secreto:

- **Arquivo de configuração dedicado**: copie `email.settings.example.json` para `email.settings.json`
  ao lado do executável. O arquivo é opcional, recarregado ao salvar e está no `.gitignore`.
- **Senha**: variável de ambiente `Email__Senha` (preferível) ou `email.settings.json`. Nunca no
  `appsettings.json` versionado, nem no log.

### 4.1. Destinatários do fechamento (arquivo txt editável a quente)

O sistema usa **dois** arquivos txt de destinatários, independentes e editáveis a quente (um e-mail
por linha, `#` comenta, linhas em branco ignoradas, **relidos a cada envio** — editar e salvar tem
efeito no próximo envio, sem reiniciar o serviço):

- **Fechamento do pacote** (novo): `Email:CaminhoDestinatarios`, padrão
  `<telemetria>\destinatarios-fechamento.txt`. Modelo em
  `deploy/config-exemplo/destinatarios-fechamento.exemplo.txt`.
- **Resumo semanal** (já existente): `Monitoramento:CaminhoDestinatarios` (ver seção 6.5).

Para o **fechamento**, a **precedência** e o **fallback** são:

1. se o txt tiver ao menos um e-mail, ele é usado (tem **precedência** sobre `Email:Destinatarios`);
2. se o txt estiver ausente/vazio, usa-se a lista `Email:Destinatarios` (separada por `;`), o
   comportamento atual;
3. se **ambos** estiverem vazios, o e-mail do pacote **não é enviado** e um aviso é registrado no log
   — o fechamento **conclui normalmente** (relatório HTML + PDF é gerado assim mesmo).

Esse fallback é **diferente** do resumo semanal, que cai no padrão mínimo `ti@friozem.com.br` (seção
6.5) em vez de não enviar. A lista REAL de fechamento não é versionada (fica em `config\`, coberta
pelo `.gitignore`).

Limitações do `SmtpClient`: suporta STARTTLS (587) e SMTP interno, mas **não** TLS implícito (465)
nem OAuth2 (Microsoft 365/Gmail modernos). Se o provedor exigir, o envio pode ser trocado por MailKit
implementando `IEnviadorEmail`, sem mexer no resto. Em Windows Server 2012 R2 o TLS 1.2 depende do
SChannel do sistema (validar no servidor).

## 5. Exemplo de configuração do fluxo (sem segredos)

```json
{
  "Pastas": { "Entrada": "C:\\Envia xml", "Processados": "Processados", "Erro": "Erro", "Estado": "Estado", "OrganizacaoErro": "PorCategoria" },
  "Pacote": {
    "IntervaloVarreduraSegundos": 5, "EstabilizacaoSegundos": 3,
    "ModoJanela": "Silencio", "SilencioSegundos": 20, "JanelaMaximaSegundos": 180, "JanelaColetaSegundos": 10,
    "TimeoutArquivoSegundos": 300, "BackoffMaximoSegundos": 120, "MaxTransportesConcorrentes": 1
  },
  "Limpeza": { "Habilitada": true, "DiasRetencao": 30 }
}
```

## 6. Monitoramento / Resumo semanal

O agente coleta telemetria de uso e saúde e envia, por e-mail, um **resumo semanal** do uso do
sistema (frequência, performance, chamadas ao WMS, erros e disponibilidade). Tudo roda **dentro do
Worker** (sem Task Scheduler), em horário **local** do servidor. A seção de configuração é
`Monitoramento` no `appsettings.json`.

### 6.1. O que é coletado e onde fica

- **`telemetria.jsonl`** — uma linha por **pacote fechado** (totais por status, média de notas por
  pacote, tempos médios, tentativas, chamadas ao WMS e erros por categoria). Desde 12/11/2026 também
  traz os tempos medidos: `EsperaJanelaMs`, `LeituraMs`, `IntegracaoWmsMs` (fase de integração, tempo
  de parede), `ChamadasWmsMs` (soma das chamadas I50/I10/I30/I60), `TempoRelatorioMs` (geração e
  gravação do HTML+PDF, que não cabe no próprio relatório) e `Ondas` (por onda TSP: notas,
  transportes, duração). Os campos são **opcionais**: linhas antigas continuam sendo lidas, com 0/vazio.
  O resumo semanal ganha a linha **"Integração no WMS por nota"** (soma de `ChamadasWmsMs` ÷ notas,
  só dos pacotes com medição); ela não aparece enquanto nenhum pacote tiver medição.
- **`servico.jsonl`** — eventos de **saúde** do serviço (ex.: `servico-iniciado` na partida, com a
  versão do assembly).

Os arquivos ficam **ao lado do `Estado`**, na pasta `telemetria` (`<Estado>\telemetria`), **fora** de
`Processados`/`Erro`. A pasta é criada sob demanda e nunca é tocada pela limpeza. A escrita é append +
flush (padrão do diário do pacote) e a leitura é tolerante a uma linha truncada no fim.

> As **chamadas ao WMS** são contadas de forma **aproximada** (estimadas pelo histórico textual de cada
> nota, por interface I50/I10/I30); o resumo sinaliza quando a contagem é aproximada.

### 6.2. Agendamento, idempotência e slot perdido

- Envio **fixo**: toda **segunda-feira às 12:00** (horário local). Configurável em
  `Monitoramento:DiaDaSemana` e `Monitoramento:Hora`.
- A cada ciclo do Worker o agendador calcula o **slot** da semana corrente (o instante dia+hora
  configurados). Envia quando `agora >= slot` e aquele slot ainda não foi enviado.
- **Idempotência**: o último slot enviado é gravado em `<telemetria>\ultimo-resumo.txt`; o mesmo slot
  **não** é reenviado. Na semana seguinte um novo slot reabre o envio.
- **Slot perdido**: se o serviço estava parado no horário do slot e voltou **depois** (ainda na mesma
  semana), o resumo é enviado com atraso no primeiro ciclo após a volta — nenhuma semana é pulada por
  uma parada curta.

### 6.3. Faixas do dia

A frequência de uso é distribuída por dia da semana e por **faixa do dia** (horário local, bordas
fixas):

- **Manhã**: 06:00–11:59
- **Tarde**: 12:00–17:59
- **Noite**: 18:00–05:59 (atravessa a meia-noite)

### 6.4. Configuração (seção `Monitoramento`)

A seção guarda **apenas** parâmetros e **o caminho** do arquivo de destinatários — **nunca** a lista de
e-mails. O SMTP é **reaproveitado** do bloco `Email` (mesmo servidor/credenciais do e-mail de
fechamento). Campos:

- `Habilitado` (padrão `true`): liga a coleta e o resumo.
- `DiaDaSemana` (padrão `Monday`) e `Hora` (`"HH:mm"`, padrão `"12:00"`): quando enviar.
- `PeriodoDias` (padrão `7`): janela do resumo.
- `AssuntoPrefixo` (padrão `"[KitWms]"`): prefixo do assunto.
- `CaminhoTelemetria` (vazio = `<Estado>\telemetria`): onde a telemetria é gravada.
- `CaminhoDestinatarios` (vazio = `<telemetria>\destinatarios.txt`): o arquivo da lista de
  destinatários (fora do git).

### 6.5. Destinatários (arquivo txt editável a quente)

A lista de destinatários **não** fica no `appsettings.json`: vive num arquivo txt dedicado
(`<telemetria>\destinatarios.txt` por padrão, ou o caminho em `CaminhoDestinatarios`), que **não** é
versionado. Use `docs/exemplos/destinatarios-resumo.exemplo.txt` como modelo. O arquivo é **relido a
cada envio**, então editá-lo tem efeito **no próximo envio**, sem recompilar nem reiniciar o serviço.

Formato: **um e-mail por linha**; linhas em branco são ignoradas; linhas iniciadas por `#` são
comentários. Exemplo:

```text
# Destinatarios do resumo semanal — um e-mail por linha. '#' comenta.
ti@friozem.com.br
gestor@friozem.com.br
```

**Incluir** um destinatário: acrescente uma linha com o e-mail e salve. **Excluir**: apague a linha (ou
comente-a com `#`) e salve. Se o arquivo estiver **ausente, vazio ou ilegível**, o resumo é enviado ao
padrão mínimo `ti@friozem.com.br` e um aviso é registrado no log. Não há subcomando de gerência: o txt é
o único mecanismo.

### 6.6. Fallback em disco (SMTP desligado)

Se o SMTP não estiver configurado (bloco `Email` desabilitado ou sem `Host`/`Remetente`) ou o envio
falhar, o resumo **não falha**: o HTML e o PDF são gravados em `<telemetria>\resumos\` como
`resumo_<yyyyMMdd_HHmm>.html` e `.pdf`, e o fato é registrado no log.

## 7. Suposições e pontos em aberto

- O texto da resposta da I50 para duplicata contém "já existe" (não verificado no WMS). Se for outro,
  ajuste só `ClassificadorRetorno.EhJaExiste`.
- Um reprocesso "já existe" vai para `Processados`, mas aparece no relatório como não integrado, com
  a mensagem "Já existia no WMS (reprocesso)".
- Nota tardia de um transporte já enviado no mesmo pacote vai em lote posterior com o mesmo
  `nroagrupseparacao`; o WMS pode bloquear se a onda já saiu de "editando".
- `Pastas:Estado` e `Relatorio:PastaSaida` não podem ficar iguais nem dentro de `Processados`/`Erro` (a limpeza apagaria o diário e os relatórios); o serviço não inicia nesse caso (erro no log).
- Valores padrão de janela de coleta, backoff e timeout são estimativas a validar em operação.
- Não validado contra WMS ou SMTP reais (somente testes automatizados com fakes).

## 8. Puxada e Puxada TSP (ZIP por pasta)

Desde 12/11/2026 a entrada tem duas pastas de depósito. O colaborador salva **somente o ZIP**
(sem e-mail, sem Outlook). Escopo e decisões: [`ESCOPO-PUXADA-TSP.md`](ESCOPO-PUXADA-TSP.md).
Desenho: [`ARQUITETURA.md`](ARQUITETURA.md), §2.2.

| Pasta | Aceita | Tipo | Onda no WMS (`nroagrupseparacao`) |
|---|---|---|---|
| `Puxada` | ZIP e XML solto | `PUXADA` | Número do transporte de cada nota (como sempre). |
| `PuxadaTSP` | ZIP e XML solto | `TSP` | Uma por ZIP: `TSP-AAAAMMDD-NN-NOME`. Os XMLs soltos do pacote formam uma onda `TSP-AAAAMMDD-NN` (sem título). |
| raiz da entrada | XML/ZIP solto | `PUXADA` (Origem `raiz`) | Número do transporte. |

### 8.1. Configuração

Na seção `Pastas` e na nova seção `Zip` do `appsettings` (override por env com `__`, ex.:
`Pastas__AceitarRaiz`):

| Chave | Padrão | Efeito |
|---|---|---|
| `Pastas:Puxada` | `Puxada` | Nome da subpasta da puxada normal. |
| `Pastas:PuxadaTsp` | `PuxadaTSP` | Nome da subpasta da puxada TSP. |
| `Pastas:AceitarRaiz` | `true` | `true`: XML/ZIP solto na raiz sobe como `PUXADA` com Origem `raiz`. `false`: fica parado na entrada, sem erro e sem processamento. |
| `Zip:MaxArquivos` | `1000` | Máximo de arquivos dentro de um ZIP. |
| `Zip:MaxTamanhoMb` | `500` | Máximo, em MB, do conteúdo descompactado de um ZIP. |

O serviço cria `Puxada` e `PuxadaTSP` na entrada se faltarem. Os nomes das duas pastas não podem
repetir nem coincidir com `Processados`, `Erro` ou `Estado`; configuração inválida impede o início
(erro no log). Os dois `appsettings` versionados já trazem as chaves.

### 8.2. Regras do ZIP

- O ZIP só é aberto quando está pronto (mesmo detector de arquivo pronto dos XMLs).
- Entram só arquivos `.xml`; outro tipo vira `ExtensaoInvalida`. ZIP dentro de ZIP não é aberto.
  Nomes com `..` ou caminho absoluto são ignorados.
- ZIP corrompido, com senha, sem XML ou acima dos limites: `Erro\pacote_*\ZipInvalido` + `.motivo.txt`.
- O mesmo XML repetido em dois ZIPs é processado uma vez; o repetido aparece como "Arquivo ignorado
  (XML repetido)".
- Os XMLs e o ZIP original ficam em `Processados\pacote_*\`.
- XML solto na `PuxadaTSP` é aceito e sobe como `TSP`, com Origem `PuxadaTSP` e sem ZIP. Todos os XMLs soltos
  do mesmo pacote formam **uma onda** `TSP-AAAAMMDD-NN` (sem título, sequencial do dia compartilhado com
  as ondas de ZIP). Não há reaproveitamento por hash: se o colaborador errou, apaga a onda no WMS e refaz
  o processo, e um novo sequencial é gerado. Arquivo que não seja ZIP nem XML vai para `ExtensaoInvalida`.

### 8.3. Nome da onda da TSP

Formato `TSP-AAAAMMDD-NN-NOME`, por exemplo `TSP-20261111-01-SOROCABA` (`XML'S SOROCABA.zip`) ou
`TSP-20261111-02-SJC` (`XML'S SJC.zip`).

- Data do relógio do servidor; `NN` é o sequencial do dia (reinicia a cada dia).
- `NOME`: nome do ZIP sem extensão, sem as palavras `XML`/`XMLS` e apóstrofos, maiúsculas, sem acento,
  só letras, números e hífen, **cortado em 14 caracteres** (a parte fixa tem 16; o WMS aceita até 30).
- Sem nome aproveitável (e também nos XMLs soltos): `TSP-AAAAMMDD-NN`.
- **Reprocesso:** o mesmo ZIP (mesmo conteúdo, por hash) reaproveita a mesma onda, então reenviar não
  cria uma segunda onda. Um ZIP diferente com o mesmo nome ganha novo `NN`.
- O DocCarga continua sendo um por nota. Nota de TSP sem transporte sobe normalmente.

### 8.3.1. Placa do veículo (Puxada com placa, TSP sem placa)

A **Puxada TSP sempre vai ao WMS sem placa** (`placaVeiculo` em branco na I50), seja ZIP ou XML solto em
`PuxadaTSP` (decisão de 13/11/2026). A chave é `I50:EnviarPlacaVeiculoTsp` (padrão `false`; override por env
`I50__EnviarPlacaVeiculoTsp`). A Puxada normal (pasta `Puxada` e raiz) continua com `I50:EnviarPlacaVeiculo`
(configurada como `true`: a Puxada normal **vai com a placa** lida do XML; `false` envia em branco). O `false` de 13/11/2026 foi só no teste local.

### 8.4. O que o relatório e o e-mail mostram

- Colunas **Tipo** (`PUXADA` ou `TSP`) e **Origem** (`Puxada`, `PuxadaTSP` ou `raiz`) em cada nota.
- PUXADA agrupada por transporte; TSP agrupada por **onda**, com a quantidade de notas e de
  transportes distintos; a coluna Transporte mostra o transporte de cada nota ("(sem)" se não houver).
- Resumo do relatório e e-mail de fechamento: notas por tipo (PUXADA e TSP) e "Notas da raiz". O resumo
  semanal soma as notas por tipo.
- Cabeçalho do relatório: `Pacote <id> · PUXADA`, `· TSP` ou `· PUXADA + TSP` (pacote misto).
- Bloco "Tempo de integração": na TSP, tabela por onda (onda, notas, transportes, tempo da onda), que
  substitui os "chips" de ondas; na PUXADA, só o resumo e as etapas (sem listar transportes).
- **Pasta errada:** o sistema não detecta nem bloqueia. Conferir Tipo e Origem no relatório; para
  corrigir, ajustar a onda no WMS (a nota já subiu) e orientar o colaborador sobre a pasta certa.
  Notas com Origem `raiz` entram no relatório justamente para análise.

### 8.5. Pontos a validar no homolog

- Na TSP o `numeroPlanejamento` da I50 repete o nome da onda (como na puxada repete o transporte).
  Confirmar que o WMS aceita. Roteiro: [`ROTEIRO-TESTE-PUXADA-TSP.md`](ROTEIRO-TESTE-PUXADA-TSP.md).
- Ainda sem teste com ZIP real no homolog (os testes automatizados usam ZIPs sintéticos, sem WMS).

## 9. Devolução pela I40: tela de chaves (Plano B)

Recurso **desligado** (`Devolucao:Habilitada=false`). Nada foi ligado em produção. Quando ligado, o
Worker abre uma página web simples na porta `Devolucao:Porta` (padrão 8085), com um login simples (só identifica quem envia), onde o
colaborador digita ou bipa a chave de NF-e, ou pesquisa pelo número da nota + série (até 30 notas por envio). O sistema localiza o XML da venda em
`Processados` (retenção de 30 dias), monta a I40 (`tipoNota=DE`) e envia ao WMS, mostrando o
resultado por chave.

- **Sem placa:** a placa e o motorista foram removidos da tela e do código (10/11/2026). O envio vai
  sempre como `IMP` (`Devolucao:TipoOperacaoNota`), com `placaVeiculoPrevistoNota` e `nomeMotorista` em branco
  (validado no homolog: "Registrado com sucesso" e recebimento concluído).
- **Busca por número + série:** `GET /api/devolucao/buscar`. Lê só os nomes dos arquivos
  `NFE<chave>.XML` em `Processados` e `pacote_*` (nunca `Erro`), filtra pelo CNPJ de
  `Operacional:CnpjDepositante` e, havendo mais de uma chave para o mesmo número e série, a tela pede
  a escolha (nada é enviado sozinho). Sem resultado: "Nota não encontrada na retenção de 30 dias."
- **Auditoria:** `<Estado>\devolucao\devolucao_yyyyMMdd.log` (ou `Devolucao:PastaAuditoria`), uma linha por
  chave com data, IP de origem, **usuário do WMS informado na tela**, chave, nota, status, transação e mensagem
  (linhas antigas têm 7 campos, sem o usuário). Sem senha. Cada chave também aparece em `logs\worker.out.log`
  com `usuario=`.
- **Login simples (13/11/2026):** o usuário digita o login do WMS e uma senha antes de enviar. O login serve
  só para registrar quem enviou; a senha não é verificada nem guardada (a página nem a envia). A busca
  funciona sem login, mas "Enviar devolução" só libera com o usuário confirmado. O WMS continua sendo
  chamado com a conta de serviço.
- **Sem estado:** a tela não guarda histórico além da auditoria. Se a mesma nota for enviada duas
  vezes, quem decide é o WMS.
- **Isolamento:** falha da tela (porta ocupada, erro) é registrada e não derruba o ciclo de pacotes.
- **Segurança:** decisão do usuário (13/11/2026): link aberto na rede interna, sem restrição de firewall por
  origem. Risco aceito: quem tiver o link pode enviar, e a identificação é autodeclarada. Não exponha a
  porta fora da rede interna (`docs/INSTALACAO-SERVIDOR.md`, seção 3.12).
- **Ligar/desligar:** `Devolucao__Habilitada=true|false` e reiniciar o serviço (a devolução não consta nos manuais oficiais).
- **Verificar:** `GET http://<servidor>:<porta>/api/saude` deve responder `{"status":"ok"}`.

## 10. Retorno de separação (I51) e relatório diário da I60

- Chaves (todas `false` por padrão): `I51__Habilitada`, `I60__Habilitada`. Demais chaves em `appsettings.json`, seções `I51`, `I60` (padrões e `TpAcaoReenvioImp`) e `RelatorioI60`.
- Quantidade separada: `I51__CampoQuantidadeSeparada` = `Embalagem` (padrão, usa `qtdeEmbalagemSep`, a unidade da NF-e) ou `Produto` (`qtdeProdutoSep`, em unidades, comportamento antigo). Caso 5006566 (1 embalagem = 10 unidades): a I51 devolveu 180 unidades e 18 embalagens para nota de 18; com `Produto` a I60 saía com 180. Sem `qtdeEmbalagemSep` usa a soma de `detalhes[].qtdeCaixaSep`; sem ela, `qtdeProdutoSep` com Observacao na nota. Órfãos antigos guardam unidades. O relatório diário mostra o campo usado em "Ajustes de quantidade".
- Estado em `Estado\i51\` (`notas`, `xml`, `orfaos`, `brutos\pendentes|processados|falhos`, `comandos`, `consulta.json`). Retenção: `I51__DiasRetencaoEstado` (30).
- Comandos: `--consultar-i51 --tipo UNICO --cnpj <cnpj> --numero <n>`; `--reenfileirar-i60 --chave <c>|--motivo <MotivoI60>` (o Worker em execução aplica no ciclo seguinte); `--relatorio-i60 [--enviar]`.
- Relatório diário às 12:00 em `Relatorio:PastaSaida\i60`; destinatários em `destinatarios-i60.txt` (telemetria), com fallback na lista do resumo semanal.
- **Alerta imediato (`I60:AlertaImediato`, padrão `true`):** a cada ciclo da I51, depois do passo da I60, o Worker varre as notas e avisa **uma vez por nota e evento**: `Rejeitada` (qualquer motivo), `ENC/IMP` e `Pendente` (I60 aceita mas não associada), `NaoReconhecida` (resposta do WMS que o integrador não reconhece, ainda em tentativas) e `Atrasada`. `Associada` nunca alerta. Todas as notas do ciclo vão em um e-mail só, assunto `[KitWms] I60 precisa de atenção: N nota(s)`, para a mesma lista do relatório diário (`destinatarios-i60.txt`, relido a cada envio). O carimbo fica na nota (`AlertaI60Em`/`AlertaAtrasoEm`), então reiniciar o serviço não repete; `--reenfileirar-i60` libera um novo alerta. Sem SMTP ou com `Email:Habilitado=false` grava arquivo e log e não envia. `false` desliga e-mail, arquivo e log de alerta.
- **Arquivo de calibração:** `Estado\i51\alertas\AAAA-MM-DD.log`, uma linha por evento (colunas separadas por tabulação: horário local, evento, nota, série, transporte, onda, situação, motivo, texto do WMS em uma linha, até 500 caracteres). Limpo com `I51:DiasRetencaoEstado`. Log Warning: `I60 precisa de atencao: N nota(s) neste ciclo (e-mail: ...)` e `I60 atencao: nota ... serie ... situacao ... motivo ...`.
- **Como calibrar o ENC:** o texto real do WMS para doccarga encerrado ainda não foi capturado. Quando chegar um alerta `NaoReconhecida` (ou `ENC/IMP` com texto diferente do esperado), copie um trecho característico do texto do WMS do e-mail ou do arquivo `alertas` para `I60:PadroesDocCargaEncerrado` (lista separada por `;`, sem acento e sem diferenciar maiúsculas) no `appsettings.Production.json` e reinicie o serviço.
- **Relatório diário:** ganhou o bloco **Atenção** no topo (HTML, e-mail e PDF) com ENC/IMP, rejeitadas, respostas não reconhecidas, atrasadas e total (estado atual das notas); notas `Separada` com resposta não reconhecida aparecem em "I60 com problema".
- **Corpo do e-mail enxuto (18/11/2026):** o corpo do e-mail das 12:00 leva só o resumo (cartões por situação, saúde da consulta) e os problemas (Atenção, I60 com problema, ajustes de quantidade, atrasadas), com a linha "Detalhes completos no PDF anexo". As listas do que deu certo (aguardando, separadas, I60 pendentes, associadas, aguardando confirmação, visão por pacote, candidatas à I40) ficam só no PDF `relatorio-i60.pdf`, que continua completo, e no HTML gravado em disco.
- Logs não trazem token, senha nem corpo de nota. Roteiro de teste: `ROTEIRO-TESTE-I51-I60.md`.

## 11. Release 2026.11.13-1 (o que muda na operação)
Release preparada e **não publicada**; substituída pela 2026.11.16-1 (seção 12), que inclui tudo isto. Checklist vigente: `.agents\tasks\checklist-release-2026-11-16.md`.
- **Janela de silêncio (`Pacote:ModoJanela=Silencio`):** a coleta do pacote fecha depois de 15 s sem arquivo novo (`SilencioSegundos`; 20 s a partir da release de 16/11/2026, ver seção 12), com teto de 180 s (`JanelaMaximaSegundos`). Lotes grandes deixam de ser divididos em vários pacotes. Log: "Pacote aberto" e "Fim da coleta por silêncio|teto da janela|janela fixa". `ModoJanela=Fixa` volta à janela fixa de `JanelaColetaSegundos` sem trocar a release.
- **Placa:** Puxada normal envia a placa do XML (`I50:EnviarPlacaVeiculo=true`); Puxada TSP vai sem placa (`I50:EnviarPlacaVeiculoTsp=false`).
- **I60:** `QtdeVolumeZero` e `QtdeTotalNotaZero` em `true` (validado no homolog em 13/11/2026: 7 de 7 notas associadas). I51/I60 seguem desligadas até o OK do usuário e dos pré-requisitos do WMS de produção.
- **Retenção de 30 dias** em `Processados`, `Erro` e `Estado\i51` (era 60). A tela de devolução só acha notas dos últimos 30 dias.
- **Alerta imediato da I60** e bloco "Atenção" no relatório diário: ver seção 10.
- **Pendência:** texto real do ENC (doccarga encerrado) ainda não capturado; calibrar `I60:PadroesDocCargaEncerrado` com o primeiro alerta.
- **Verificação após publicar:** serviço Running, "Pacote aberto" no log, arquivo de teste (nunca nota real) em `Puxada` e `PuxadaTSP`, e-mail de fechamento com cabeçalho e tempo de integração.

## 12. Release de 16/11/2026: autenticação do WMS (401), tipos de separação e espera de coleta

- **Falha do GetToken nunca manda nota para `Erro`.** Se o `GET Integracao/GetToken` falhar (401, 403, 5xx,
  timeout, rede ou resposta sem token), o pacote é interrompido: as notas já integradas seguem para
  `Processados`, as demais **ficam na pasta de entrada** (XML e ZIP) e entram no próximo pacote. Log:
  "Pacote interrompido: autenticação do WMS indisponível".
- **Espera crescente (cooldown global):** após `Wms:TokenTentativasImediatas` (2) tentativas seguidas, nenhuma
  chamada ao WMS é feita por 1 min; se a próxima tentativa falhar, 2, 5, 10 e 15 min (teto), conforme
  `Wms:CooldownTokenSegundos` = `60;120;300;600;900`. O primeiro sucesso zera a escada. Enquanto o cooldown
  vale, o serviço não abre pacote e registra uma vez "Aguardando autenticação do WMS até HH:mm:ss".
- **Validade máxima do token:** `Wms:ValidadeMaximaTokenMinutos` (3) renova o token a cada 3 min mesmo que o
  `exp` do JWT seja maior (`0` desliga). Se a renovação falhar e o token atual ainda estiver dentro do `exp`,
  ele continua sendo usado. 401 no POST continua renovando o token uma vez.
- **Diagnóstico no log:** status, `WWW-Authenticate`, id da requisição (`X-Request-Id`, `Request-Id`,
  `X-Correlation-Id` ou `traceparent`) e até 200 caracteres do corpo da resposta. Nunca token, usuário, senha
  ou header `Authorization`.
- **Alerta por e-mail:** um e-mail quando a autenticação fica indisponível e um quando volta
  (`Wms:AlertaAutenticacao=true`; respeita `Email:Habilitado`). Desde o diagnóstico (seção 13) o alerta vai **somente** aos
  destinatários de diagnóstico (TI), nunca aos do fechamento. O
  relatório e o e-mail do pacote mostram "Falhas de autenticação (GetToken): N" e o aviso de pacote
  interrompido só quando houve falha.
- **Teste manual:** `KitWmsIntegrador.Worker.exe --testar-token` faz um GetToken com a configuração do serviço
  e imprime só `GetToken: HTTP <código> OK|FALHA (<host>, porta <n>)` (exit 0 = ok, 1 = falha ou credenciais ausentes).
  O host e a porta são os efetivos (`friozem.assistsoftware.com.br, porta 443` = produção; `porta 8888` = homologação);
  nunca aparecem usuário, senha nem token. Todas as CLIs manuais usam a mesma configuração do serviço: `appsettings.json`,
  `appsettings.Production.json`, variáveis de ambiente, linha de comando e `email.settings.json`, lidos da pasta do
  executável (não do diretório atual).
- **Reprocesso das notas que já foram para `Erro` por 401** (ex.: 15/11/2026): `deploy\reprocessar-erro-401.ps1`
  (em `<RaizInstalacao>\tools\deploy`). Rode primeiro com `-WhatIf`. Só move XMLs cujo `.motivo.txt` cita 401,
  devolve para a pasta de origem (linha `Origem:` dos sidecars novos) ou para `-DestinoPadrao` (`Puxada`,
  `PuxadaTSP` ou `Raiz`) nos antigos, renomeia o sidecar para `.reprocessado-<carimbo>` e grava o log em
  `Estado\logs\reprocessar-erro-401-<data>.log` (só nomes e contagens). Usar só com OK do responsável.
- **I50:** `I50:TipoSeparacao` = `PIC;FEF;PLL` (era `RES;FEF;PLI`) e `I50:TipoSeparacao2` = `AGL;FEF;PLL`, no
  cabeçalho e em cada item.
- **Espera de coleta:** `Pacote:SilencioSegundos` = 20 (era 15); `JanelaMaximaSegundos` 180 e
  `EstabilizacaoSegundos` 3 sem mudança. Override sem release: `Pacote__SilencioSegundos`.

### 12.1. Runbook do 401 (GetToken rejeitado)
**Confirmação da Assist (16/11/2026) e o que o integrador faz hoje**
- A API do WMS roda em **3 servidores atrás de um balanceador**, o token **não tem tempo de expiração** e a orientação é
  **pedir um token novo a cada envio**. Isso explica o 401 em janelas: um dos nós rejeita o `GetToken` (resposta de 6 a 9 ms)
  e o cookie de sessão mantinha o pacote inteiro nesse nó.
- `Wms:TokenPorEnvio=true` (padrão): cada POST (I50, I60, I40 e I51) faz o próprio `GetToken` e usa o token só nele. O cookie de
  afinidade do balanceador vale apenas para o par `GetToken + POST` do mesmo envio; envios diferentes não ficam presos a um nó.
- `GetToken` com 401: repete na hora, até `Wms:TokenTentativasImediatas` (3) vezes, em **conexão nova e sem o cookie** anterior, para
  o balanceador escolher outro servidor. Se as 3 falharem: cooldown global (1, 2, 5, 10 e 15 min), alerta por e-mail e as
  notas ficam na entrada (nunca em `Erro`), como antes.
- `Wms:MaxGetTokenPorMinuto` (300) é o teto de chamadas ao `GetToken` por minuto. Acima dele a chamada espera a janela liberar
  e o log mostra "GetToken do WMS limitado". `0` desliga o teto.
- **Impacto:** cada nota passa a custar um `GetToken` a mais, cerca de **+120 ms por nota** (um pacote de 188 notas ganha
  cerca de 23 s). O número de chamadas ao WMS dobra (GetToken + POST por nota).
- **Diagnóstico por servidor:** cada `GetToken` que falha é logado (`worker.out.log`) com `status`, `latenciaMs`, `servidor`
  (nome do cookie de afinidade e hash curto do valor, ou o cabeçalho `Server`) e `detalhe` (cabeçalhos `Server`/`X-*`); nunca
  token, usuário nem senha. Em Debug o sucesso também é logado. O relatório do pacote, na linha "Falhas de autenticação
  (GetToken)", lista as tentativas rejeitadas por servidor (`nome#hash=N`): é isso que se mostra à Assist para apontar o nó
  com problema. Se o balanceador não expõe cookie nem `Server`, o servidor aparece como "(sem identificador)".
- **Como voltar ao comportamento antigo (cache de token), sem release:** definir `Wms__TokenPorEnvio=false` (variável de ambiente
  de máquina e, se for o caso, no `AppEnvironmentExtra` do NSSM, como nas credenciais) e reiniciar o serviço em janela
  combinada. Só nesse modo valem `Wms:ValidadeMaximaTokenMinutos` (3) e `Wms:MargemRenovacaoTokenSegundos`.
- Para amostrar os servidores e levar à Assist: `KitWmsIntegrador.Worker.exe --testar-token --vezes 10` (máximo 20, 2 s entre
  as tentativas, conexão nova em cada uma). Imprime uma linha por tentativa com status, host e porta, `servidor=` (hash do cookie
  de afinidade) e `latenciaMs`; o código de saída segue a última tentativa.

**Sintomas**
- E-mail "ALERTA: autenticação do WMS indisponível (GetToken)" e, quando volta, "RECUPERADO: autenticação do WMS (GetToken)" (só para a TI, destinatários de diagnóstico).
- Log `worker.out.log`: "GetToken falhou" com status (401 em geral), "Pacote interrompido: autenticação do WMS
  indisponível" e "Aguardando autenticação do WMS até HH:mm:ss".
- Notas paradas na pasta de entrada (`Puxada`/`PuxadaTSP`/raiz) e **nada** novo em `Erro`. Relatório do pacote com a
  linha "Falhas de autenticação (GetToken): N".

**O que fazer, na ordem**
1. Não mexer nos arquivos da entrada. O serviço retoma sozinho quando o GetToken voltar (antes disso tenta 3 vezes em conexões novas; depois cooldown de 1, 2, 5, 10 e 15 min).
2. No servidor, teste uma vez (um único GET, sem token no resultado):
   ```powershell
   & 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --testar-token
   ```
   `GetToken: HTTP 200 OK (friozem.assistsoftware.com.br, porta 443)` = a credencial e a rede estão boas; o serviço volta
   sozinho no fim do cooldown. Confira o host impresso: `porta 8888` significaria URL de homologação.
   `FALHA` com 401 = anotar hora e status e seguir para o passo 4. "credenciais ausentes" = conferir `WMS__Usuario`/`WMS__Senha`
   (ver manual técnico, seção 4).
3. Não repetir `--testar-token` em sequência sem necessidade (cada uso é uma chamada ao WMS). Para colher evidência para a Assist, use uma vez `--testar-token --vezes 10` (2 s entre as chamadas) e envie as linhas (sem segredos).
4. Se o 401 durar mais de 15 min (o cooldown já está no teto) ou voltar a cada dia: acionar a Assist (fornecedor do WMS)
   com os horários, o IP do servidor e as perguntas abaixo. Não trocar a senha por conta própria antes de saber se o
   usuário foi bloqueado.
5. Se algum pacote antigo foi para `Erro` por 401 (releases até 2026.11.13-1): reprocessar só **depois** de o
   `--testar-token` dar 200 e com OK do responsável. Sempre primeiro com `-WhatIf`:
   ```powershell
   cd C:\Friozem\importacao_notas\tools\deploy
   .\reprocessar-erro-401.ps1 -WhatIf
   .\reprocessar-erro-401.ps1 -DestinoPadrao Puxada    # use PuxadaTSP para notas da TSP
   ```

**Troca (rotação) de senha do WMS**
O serviço lê as credenciais de **duas** fontes: a variável de máquina `WMS__Usuario`/`WMS__Senha` e o parâmetro NSSM
`AppEnvironmentExtra` (`HKLM\SYSTEM\CurrentControlSet\Services\Friozem-ImportacaoNotas\Parameters`, `REG_MULTI_SZ`; existe porque
o SCM não vê variável de máquina nova sem reiniciar o servidor). Troque as duas e só então reinicie:
1. `cd C:\Friozem\importacao_notas\tools\deploy` e `.\configurar-segredos.ps1 -Fase Producao -WhatIf` (confira o que será gravado).
2. Rode sem `-WhatIf` e informe usuário/senha sem eco. O script grava a env de máquina **e** o `AppEnvironmentExtra`
   (preserva as outras entradas; `-SemNssm` pula o segundo). Nunca imprime a senha.
3. Reinicie o serviço em janela combinada com o responsável: `.\servico.ps1 -Acao Restart`.
4. Confirme com `KitWmsIntegrador.Worker.exe --testar-token` (esperado `HTTP 200 OK` em `friozem.assistsoftware.com.br, porta 443`).
Um shell/sessão WinRM aberto antes da troca pode ainda enxergar a senha antiga (a sessão herda o ambiente na hora em que abre);
abra uma sessão nova antes de testar.
**Perguntas para a Assist** (base: `.agents\tasks\investigacao-401.md`)
1. O usuário de integração tem bloqueio temporário por tentativas, limite de sessões ou token único por usuário? Qual a
   janela e como é liberado?
2. Houve manutenção, deploy, replicação de contas ou reinício do serviço de autenticação nos horários informados
   (em 15/11/2026: 17:27 a 17:38 e por volta de 18:34; em 06/11/2026: 13:56 a 14:01, 17:01 a 17:08 e 17:57)?
3. Qual dos 3 servidores rejeita o GetToken (mostrar os hashes do relatório/`--vezes`) e por quê? O usuário é compartilhado entre homologação (`:8888`) e produção? Uma operação em um ambiente invalida o outro?
4. ~~Qual o tempo de vida do token?~~ Respondido em 16/11/2026: sem expiração; pedir um token novo a cada envio. Resta saber se o GetToken novo revoga o anterior.
5. Existe limite de requisições ao GetToken por IP ou usuário? Qual código retorna (hoje 401 em 6 a 9 ms)?
6. Qual o motivo da rejeição nos logs deles para os GetToken do IP do servidor nesses horários?
7. É possível criar um usuário exclusivo de produção?

**Causa:** a investigação (somente leitura) indicava estado de autenticação do lado do WMS/Assist, em janelas de
cerca de 10 min, sem falha de credencial, codificação, URL, TLS ou concorrência do nosso lado. A confirmação da Assist
(3 servidores com balanceador, token sem expiração) aponta um nó com problema. O token por envio com nova tentativa em
outra conexão contorna o nó ruim; a correção do nó é do fornecedor. A release 2026.11.16-1 já tornava o 401 inofensivo
(sem nota em `Erro`, sem rajada de chamadas, com alerta).

## 13. Diagnóstico agente integrador (e-mail técnico diário da TI)

E-mail técnico **somente para a TI**, enviado todos os dias às 14:00 (inclusive sábado e domingo), com título "Diagnóstico agente integrador". Ele resume as últimas 24 horas antes do horário do envio (janela do slot: das 14:00 do dia anterior às 14:00 do dia). Não substitui o relatório do pacote nem o relatório diário da I60; é uma leitura de saúde do integrador.

- **Agendamento:** `DiagnosticoWorker` verifica a cada 60 s (atraso inicial de 30 s) e usa a mesma regra de slot do relatório da I60. Um slot é enviado uma vez; reiniciar o serviço não reenvia; se o serviço estava parado às 14:00, o slot perdido é enviado uma vez ao voltar. A marca fica em `<telemetria>\ultimo-diagnostico.txt`. Falha de coleta ou de disco não marca o slot e tenta de novo no minuto seguinte; falha de e-mail só é logada e o slot é marcado.
- **Chaves (seção `Diagnostico`):**

| Chave | Padrão | O que faz |
|---|---|---|
| `Diagnostico:Habilitado` | `true` | Liga ou desliga **só o relatório diário**. O diário de eventos e o alerta de token não dependem dela |
| `Diagnostico:HoraDoDia` | `14:00` | Horário local do envio (`HH:mm`; valor inválido cai em 14:00) |
| `Diagnostico:AssuntoPrefixo` | `[KitWms]` | Prefixo do assunto: `[KitWms] Diagnóstico agente integrador — dd/MM/aaaa` |
| `Diagnostico:CaminhoDestinatarios` | vazio | TXT com um e-mail por linha (`#` comenta), relido a cada envio. Vazio = `<telemetria>\destinatarios-diagnostico.txt`. Em produção: `C:\Friozem\importacao_notas\config\destinatarios-diagnostico.txt` |
| `Diagnostico:Destinatarios` | `ti@friozem.com.br` | Fallback, separado por `;` |
| `Diagnostico:MaxLinhasPorSecao` | `100` | Teto de linhas das listas (aceita 10 a 1000); o excedente vira "N não exibidas" |
| `Diagnostico:MaxGruposMensagem` | `10` | Quantas mensagens distintas do WMS (gatilhos I10/I30) aparecem; o resto vai em "outros" (1 a 100) |
| `Diagnostico:IntervaloAmostraMinutos` | `15` | De quantos em quantos minutos o integrador mede memória e grava no diário (1 a 1440; `0` desliga a amostragem e o alerta de memória) |
| `Diagnostico:AlertaMemoriaLivreMb` | `500` | Alerta por e-mail à TI quando a memória física livre do servidor ficar abaixo deste valor por 2 amostras seguidas, no máximo 1 e-mail por hora (`0` desliga o alerta) |

- **Destinatários (precedência):** TXT (`CaminhoDestinatarios`) > `Diagnostico:Destinatarios` > constante `ti@friozem.com.br` (com aviso no log). Valem para o relatório e para o alerta de falha/recuperação do GetToken. O e-mail respeita `Email:Habilitado` e SMTP configurado; sem eles, o HTML só é gravado.
- **HTML e PDF:** `Relatorio:PastaSaida\diagnostico\diagnostico_aaaaMMdd_HHmm.html` e `.pdf` (completo), gravados antes do e-mail (mesma identidade visual do relatório de integração). O e-mail leva o PDF anexo (`diagnostico.pdf`) e o **corpo enxuto**: cartões de resumo e problemas de cada seção (falhas por classe, quedas, erros da I10/I30, falhas da I51, alertas da I60, notas não associadas) e a memória, com a linha "Detalhes completos no PDF anexo". Tabelas de detalhe (por servidor do balanceador, gatilhos I10/I30 por mensagem, I60 por desfecho, devolução por usuário, saúde) ficam só no PDF e no HTML em disco.
- **Sob demanda:** `KitWmsIntegrador.Worker.exe --diagnostico` gera o HTML e o PDF (janela das últimas 24 h até agora) e imprime o caminho; `--diagnostico --enviar` também tenta o e-mail. Não mexe na marca do slot. Saída 0 = ok, 1 = erro.
- **Diário de eventos:** o integrador grava um evento por linha (JSONL) em `<Pastas:CaminhoEstado>\diagnostico\AAAAMMDD.jsonl`, pelo dia local do evento. A gravação nunca derruba o fluxo (erro de disco só é logado). Retenção: os mesmos `Limpeza:DiasRetencao` (30), aplicada na limpeza diária, quando `Limpeza:Habilitada=true`. O texto é sanitizado: Bearer, Basic, JWT e `senha=` são mascarados; nunca há token, senha nem corpo de nota.
- **Eventos:** `gettoken` (por tentativa), `auth-queda` (início/escalada, com cooldown), `auth-recuperada`, `auth-pacote-interrompido`, `cadastro-gatilho` (mensagem da I50 que disparou I10/I30), `cadastro-chamada` (resultado da I10/I30), `i51-consulta`, `i51-ciclo`, `i60-desfecho`, `i60-alerta`, `arquivos-ignorados` e `limpeza`.

### 13.1. Como ler cada seção do e-mail
1. **Login do WMS (GetToken):** tentativas, falhas por classe (HTTP, timeout, rede, sem-token) e por backend; janelas de queda com início, fim e duração ("em andamento" ou "início antes da janela" quando é o caso); cooldowns aplicados; pacotes interrompidos e notas que ficaram aguardando. Erro de token às 09:48 e volta às 09:56 aparece aqui como uma janela de 8 min.
2. **Pacotes e notas:** resumo do período vindo da telemetria, arquivos ignorados e lotes divididos (
ão coletado).
3. **Cadastros automáticos (I10 e I30):** quantos erros da I50 geraram chamadas de I10 e I30 (agrupados por mensagem do WMS), quantas chamadas foram feitas e quantas delas deram erro (`ja-existe` conta como ok).
4. **Separação (I51) e associação (I60):** consultas da I51 por status, notas separadas e atrasadas, I60 por desfecho (enviada, associada, ENC/IMP, rejeitada, comunicação), alertas I60 por evento e a **lista de notas não associadas** (a TI recebe só o resumo; o detalhe continua no relatório da I60).
5. **Devolução pela I40:** total, sucessos e falhas por usuário, lidos da auditoria; sem chave nem nota.
6. **Saúde do serviço:** versão, último início e reinícios, resultado da última limpeza, tamanho de `Processados`, `Erro` e `Estado`, espaço livre da entrada e do disco do aplicativo.
7. **Memória do integrador e do servidor:** número de amostras, pico e média do working set do integrador, pico de memória privada, de handles e de threads, **mínimo de memória física livre do servidor** (e a hora), pico de memória virtual comprometida (RAM + arquivo de paginação), alertas de memória enviados e as tabelas dos **5 processos que mais usam memória** no momento do pico do integrador e no momento do mínimo de memória livre. Processos com o mesmo nome (vários `node.exe`) são somados. Só o nome do processo e os MB; nunca linha de comando. Sem amostras no período, a seção avisa.
- **"não coletado":** itens sem fonte hoje: "Warning/Error do log" e "lotes divididos". Aparecem assim de propósito, não são falha.

### 13.2. Roteamento de alertas e e-mails
| E-mail | Destinatários |
|---|---|
| Alerta e recuperação do GetToken (`Wms:AlertaAutenticacao`) | **Somente** diagnóstico (TXT > `Diagnostico:Destinatarios` > `ti@friozem.com.br`) |
| Diagnóstico agente integrador (14:00) | Somente diagnóstico |
| Alerta de memória física livre baixa do servidor (`Diagnostico:AlertaMemoriaLivreMb`) | **Somente** diagnóstico |
| Alerta imediato da I60 | `destinatarios-i60.txt` (como antes) |
| Relatório diário da I60 (12:00) | `destinatarios-i60.txt` (como antes) |
| Fechamento do pacote | `destinatarios-fechamento.txt` (como antes) |
| Resumo semanal | `destinatarios-resumo.txt` (como antes) |

A TI recebe dos alertas da I60 apenas o resumo, dentro do Diagnóstico.

### 13.3. Release 2026.11.18-1: log HTTP menor, limpeza de logs, memória e e-mails enxutos
Contexto de 18/11/2026: o SRVAPPALC02 travou duas vezes por memória virtual baixa (evento 2004). Os maiores consumidores eram `node.exe` de outras aplicações e o gateway do Power BI; o integrador usava cerca de 155 MB. As falhas de token das 09:48 às 09:56 foram timeouts do servidor sem memória, não 401. Esta release traz o que permite ver isso sem entrar no servidor.
- **Log HTTP menor (`Logging:LogLevel`):** `System.Net.Http.HttpClient` e `Microsoft.AspNetCore` passam a `Warning` (antes, cada chamada ao WMS gerava 4 linhas Information e cada acesso à tela 8085 também). Os logs próprios do integrador (envio concluído, falhas, ciclo da I51) continuam em Information. Para voltar ao detalhe sem release: `Logging__LogLevel__System.Net.Http.HttpClient=Information` na variável de ambiente e reiniciar o serviço.
- **Limpeza dos logs rotacionados do NSSM:** a limpeza diária (e a da partida) apaga `worker.out-*.log` e `worker.err-*.log` com mais de `Limpeza:DiasRetencaoLogs` dias (padrão **30**, mínimo 1; valor inválido não apaga nada e vai para o log). **Nunca** apaga o arquivo atual (`worker.out.log`, `worker.err.log`). Pasta: `Limpeza:PastaLogs`; vazio = `<pasta do app>\..\..\logs`, o que em produção é `C:\Friozem\importacao_notas\logs` (o exemplo de produção já aponta para ele). Pasta inexistente é ignorada; raiz de drive é recusada; links simbólicos não são seguidos. Só entram no cálculo arquivos que casam com o padrão do NSSM; qualquer outro arquivo da pasta fica.
- **Brutos da I51:** `Estado\i51\brutos\processados` já era limpo no ciclo diário da I51 por `I51:DiasRetencaoEstado` (padrão 30). Confirmado por teste; nada mudou.
- **Amostra de memória:** a cada `Diagnostico:IntervaloAmostraMinutos` (15) o serviço grava no diário (`saude-amostra`): working set e memória privada do processo, handles, threads, memória física livre e total do servidor, memória virtual comprometida (RAM + arquivo de paginação, via `GlobalMemoryStatusEx`) e os 5 processos que mais usam memória (nome e MB). Compatível com Windows Server 2012 R2, sem pacote novo. Falha de coleta nunca derruba o serviço. A "paginação" mostrada é a memória virtual comprometida, o número que o Windows usa no aviso de memória virtual baixa (evento 2004); não é a ocupação do arquivo `pagefile.sys` em si.
- **Alerta de memória:** com a memória física livre abaixo de `Diagnostico:AlertaMemoriaLivreMb` (500 MB) em 2 amostras seguidas (30 min com o intervalo padrão), a TI recebe 1 e-mail ("memória livre do servidor baixa") com a memória livre, a do integrador e os 5 maiores consumidores; no máximo 1 por hora, inclusive depois de reiniciar o serviço (o último alerta fica no diário). Cada alerta também grava `saude-alerta` no diário e aparece no Diagnóstico das 14:00. Com `Email:Habilitado=false` só é registrado.

## 14. Atualização das empresas já cadastradas (I10 com `tpacao=U`): `--atualizar-i10`

Contexto: até 04/12/2026 a I10 (empresa) ia sempre com `ie="ISENTO"`. A release 2026.12.04-1 corrigiu as notas novas (a IE vem de `dest/IE` do XML; CPF, `indIEDest` 2 ou 9 e IE ausente continuam `ISENTO`). Esta CLI corrige as empresas que o integrador já tinha cadastrado, reenviando a I10 com `tpacao=U`.

```powershell
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --atualizar-i10 --csv <retrato.csv> [--simular] [--limite N] [--intervalo-ms 300] [--saida <resultado.csv>] [--pular-ok <resultado-anterior.csv>]
```

- **Entrada (`--csv`):** o retrato das empresas (separador `;`, UTF-8 com ou sem BOM, cabeçalho `Documento;Tipo;Nome;IndIEDest;IeXml;IeCorreta;PrecisaUpdate;...;Chave;...`). Só as linhas com `PrecisaUpdate=SIM` entram; as demais são ignoradas. Documento repetido é enviado uma vez (as repetições saem como `PULADO`).
- **XML:** para cada linha, procura `NFE<Chave>.XML` (sem diferenciar maiúsculas) em `Processados` e `Erro`, em qualquer subpasta, e usa o mais recente. O payload é o mesmo da I10 do serviço (mesmo `ConstrutorI10`), só com `tpacao=U`, e a IE sai pela regra nova. Sem XML, a linha vira `SEM_XML` e nada é enviado.
- **Configuração e envio:** usa a mesma configuração do serviço (`appsettings`, ambiente, `WMS__Usuario`/`WMS__Senha`) e o mesmo cliente WMS (token por envio e proteção contra falha de autenticação). Não manda e-mail de alerta. Nunca imprime token, usuário nem senha.
- **`--simular`:** não chama o WMS. Mostra, por linha, documento, nome e a IE que seria enviada (status `SIMULADO`).
- **`--limite N`:** processa no máximo N linhas (use `--limite 1` como canário antes do lote). **`--intervalo-ms`:** pausa entre os envios (padrão 300).
- **Resultado:** CSV `Documento;Nome;IeEnviada;Status;Transacao;Mensagem;DataHora` (UTF-8 com BOM), por padrão ao lado do `--csv` com o nome `<csv>-resultado-<data-hora>.csv` (ou o caminho de `--saida`). Status: `OK` (resposta `sucesso=S` ou "Registrado com sucesso"), `ERRO`, `SIMULADO`, `SEM_XML`, `PULADO`. A mensagem é cortada em 300 caracteres. No fim, imprime o resumo (total, OK, ERRO, SEM_XML).
- **Reexecução segura:** `--pular-ok <resultado-anterior.csv>` pula os documentos que já estão `OK` naquele resultado. Se a autenticação do WMS ficar indisponível, a execução para com uma mensagem clara e as linhas não processadas continuam pendentes: rode de novo com `--pular-ok`.
- **Código de saída:** 0 sem `ERRO`; 1 com `ERRO` ou com a execução interrompida pela autenticação; 2 para uso inválido (parâmetro errado, CSV ausente, credenciais ausentes fora do `--simular`).
- **Ordem recomendada:** `--simular` no lote inteiro, depois `--limite 1` (canário), conferir o cadastro no WMS e então o lote completo. O CSV do retrato e o de resultado trazem dados de clientes: não versionar nem enviar por e-mail.
