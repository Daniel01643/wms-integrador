# Checklist da release 2026.12.04-2: CLI --atualizar-i10 e mensagem da I60 sem reenvio UPD

> **O DEPLOY NÃO FOI EXECUTADO.** O pacote só foi gerado localmente. Nada foi copiado, publicado ou alterado no servidor, e nada foi enviado ao remoto (sem push). Sem credenciais neste arquivo.

- Conteúdo: nova CLI `--atualizar-i10` (reenvia a I10 com `tpacao=U` e a IE do XML, a partir do CSV do retrato) e nova mensagem da I60 quando a nota já existe e o reenvio UPD está desligado. O serviço (Worker) não muda de comportamento no ciclo normal. Sem chaves novas de configuração.
- Pacote: `c:\wms-integrador\artifacts\2026.12.04-2\KitWmsIntegrador-2026.12.04-2-win-x64.zip` (46.821.548 bytes). A pasta `artifacts\` é ignorada pelo git.
- SHA-256: `3B8E0D23CA4D395CF9DEE5B0EBB0A0FF25704163599EF12382B41805B04AC97B`
- Scripts: pasta `c:\wms-integrador\deploy\` (copiar junto do zip).
- Manuais (Manual Técnico atualizado, seção 8.9; opcional): `c:\wms-integrador\artifacts\2026.12.04-2\manuais.zip`
- Versão: não fica em arquivo do código-fonte, é definida por `deploy\publicar.ps1 -Versao 2026.12.04-2`. Por isso não há commit de alteração de versão.
- Build Release: 0 avisos, 0 erros. Testes: 1141 aprovados, 0 falhas, 9 ignorados.
- Servidor: SRVAPPALC02 (200.200.200.213), PowerShell como Administrador. Release atual esperada: 2026.12.04-1.
- Executável do serviço: `C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe`
- CSV do retrato (entrada): `C:\Friozem\importacao_notas\data\i10-update\empresas-i10_20261204_1626.csv`
- Esforço: somente em horas (humanas e de IA), registrado por quem for atualizar `docs\CONTROLE-ESFORCO.md`.

## (a) Publicar o pacote

Copiar para o servidor e conferir o hash (mesmo método do checklist 2026.12.04-1):

```powershell
$zip = 'c:\wms-integrador\artifacts\2026.12.04-2\KitWmsIntegrador-2026.12.04-2-win-x64.zip'
$c = Import-Clixml "$env:USERPROFILE\.srv-cred.xml"
$s = New-PSSession -ComputerName 200.200.200.213 -Credential $c
Invoke-Command -Session $s { New-Item -ItemType Directory -Force C:\temp | Out-Null; Remove-Item C:\temp\KitWmsIntegrador-2026.12.04-2-win-x64.zip -ErrorAction SilentlyContinue }
Copy-Item 'c:\wms-integrador\deploy' -Destination C:\temp\deploy -ToSession $s -Recurse -Force
$tam = 4MB
$fs = [IO.File]::OpenRead($zip); $buf = New-Object byte[] $tam
while (($n = $fs.Read($buf,0,$tam)) -gt 0) {
  $parte = if ($n -eq $tam) { $buf } else { $buf[0..($n-1)] }
  Invoke-Command -Session $s -ArgumentList (,$parte) -ScriptBlock {
    param($b)
    $f = [IO.File]::Open('C:\temp\KitWmsIntegrador-2026.12.04-2-win-x64.zip','Append','Write'); $f.Write($b,0,$b.Length); $f.Close()
  }
}
$fs.Close()
```

No servidor:

```powershell
(Get-FileHash C:\temp\KitWmsIntegrador-2026.12.04-2-win-x64.zip -Algorithm SHA256).Hash -eq '3B8E0D23CA4D395CF9DEE5B0EBB0A0FF25704163599EF12382B41805B04AC97B'
Get-ChildItem C:\Friozem\importacao_notas\app\releases | Sort-Object LastWriteTime | Select-Object Name   # esperado: 2026.12.04-1 como atual

$dest = "C:\Friozem\importacao_notas\backup-config-$(Get-Date -Format yyyyMMdd-HHmm)"
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item C:\Friozem\importacao_notas\config\* $dest -Recurse
Copy-Item C:\Friozem\importacao_notas\app\current\appsettings*.json $dest -ErrorAction SilentlyContinue

cd C:\temp\deploy
.\publicar-release.ps1 -ReleaseZip C:\temp\KitWmsIntegrador-2026.12.04-2-win-x64.zip -Versao 2026.12.04-2 -WhatIf
.\publicar-release.ps1 -ReleaseZip C:\temp\KitWmsIntegrador-2026.12.04-2-win-x64.zip -Versao 2026.12.04-2
.\servico.ps1 -Acao Status
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --testar-token
```

Antes do próximo passo, conferir:

- [ ] Hash `True` (se `False`, apagar o zip do servidor e copiar de novo; tamanho esperado 46.821.548 bytes).
- [ ] `-WhatIf` sem erro, publicação concluída, serviço `Running`.
- [ ] `--testar-token` com HTTP 200, host de produção, porta 443.
- [ ] `worker.out.log` sem exceção na partida (`Get-Content $log -Tail 200`).
- [ ] Anotar a pasta de backup de config e o carimbo.

## (b) Simulação (não chama o WMS, não exige credenciais)

```powershell
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --atualizar-i10 --csv C:\Friozem\importacao_notas\data\i10-update\empresas-i10_20261204_1626.csv --simular
```

O resultado vai para `...\data\i10-update\empresas-i10_20261204_1626-resultado-<aaaammdd-hhmmss>.csv` (mesma pasta do CSV de entrada). Para escolher o nome, acrescentar `--saida <caminho.csv>`.

Antes do próximo passo, conferir:

- [ ] A última linha do console é `Resumo: total=N OK=0 ERRO=0 SEM_XML=x SIMULADO=y PULADO=0`, e o código de saída é 0 (`$LASTEXITCODE`).
- [ ] `SIMULADO` é próximo do número de empresas com `PrecisaUpdate=SIM` (sem duplicados) no CSV de entrada.
- [ ] `SEM_XML` é zero ou explicável. Cada linha SEM_XML é uma empresa cujo XML não está em Processados/Erro (essa não será atualizada).
- [ ] Na coluna `IeEnviada` do resultado, amostrar algumas linhas: CNPJ com IE preenchida mostra a IE do XML; CPF mostra `ISENTO`.

## (c) Canário com 1 empresa (envio real)

```powershell
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --atualizar-i10 --csv C:\Friozem\importacao_notas\data\i10-update\empresas-i10_20261204_1626.csv --limite 1 --saida C:\Friozem\importacao_notas\data\i10-update\resultado-canario.csv
```

Antes do próximo passo, conferir:

- [ ] Resumo com `OK=1 ERRO=0`, código de saída 0.
- [ ] No `resultado-canario.csv`, a linha tem `Status=OK`, `Transacao` preenchida e `IeEnviada` coerente com o XML.
- [ ] No WMS, a empresa dessa linha (coluna `Documento`) está com a IE nova. Se não estiver, parar e não seguir.
- [ ] Se `Status=ERRO`, ler a coluna `Mensagem` (corte de 300 caracteres). Se for autenticação, o console avisa e a linha não é gravada; resolver o token (`--testar-token`) antes de repetir.

## (d) Execução completa

```powershell
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --atualizar-i10 --csv C:\Friozem\importacao_notas\data\i10-update\empresas-i10_20261204_1626.csv --saida C:\Friozem\importacao_notas\data\i10-update\resultado-completo.csv
```

Intervalo padrão entre envios: 300 ms (`--intervalo-ms N` altera, de 0 a 600000). Se quiser retomar sem repetir a empresa do canário, acrescentar `--pular-ok C:\Friozem\importacao_notas\data\i10-update\resultado-canario.csv`. Sem isso, a empresa do canário é reenviada (a atualização é idempotente).

Antes do próximo passo, conferir:

- [ ] Linha final `Resumo: ... OK=<n> ERRO=<e> SEM_XML=<s> ...`. Código de saída 0 só se `ERRO=0` e sem parada por autenticação (1 caso contrário).
- [ ] Contar por status: `Import-Csv C:\Friozem\importacao_notas\data\i10-update\resultado-completo.csv -Delimiter ';' | Group-Object Status | Select-Object Name, Count`
- [ ] Ver os erros: `Import-Csv ... -Delimiter ';' | Where-Object Status -ne 'OK' | Select-Object Documento, Nome, Status, Mensagem`
- [ ] Se apareceu "Autenticação do WMS indisponível", a execução parou; as linhas restantes ficam pendentes e vão para o passo (e).

## (e) Reexecução apenas do que faltou

```powershell
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --atualizar-i10 --csv C:\Friozem\importacao_notas\data\i10-update\empresas-i10_20261204_1626.csv --pular-ok C:\Friozem\importacao_notas\data\i10-update\resultado-completo.csv --saida C:\Friozem\importacao_notas\data\i10-update\resultado-reexecucao.csv
```

Linhas com `Status=OK` no arquivo de `--pular-ok` saem como `PULADO`; ERRO, SEM_XML e pendentes são tentadas de novo. Repetir encadeando o resultado mais recente em `--pular-ok` (os OK de execuções anteriores precisam estar no arquivo informado; se necessário, concatenar os resultados em um só CSV com o mesmo cabeçalho).

Como ler o resultado (`Documento;Nome;IeEnviada;Status;Transacao;Mensagem;DataHora`, separador `;`, UTF-8): `Status` é OK, ERRO, SEM_XML, PULADO ou SIMULADO. `Transacao` é o identificador devolvido pelo WMS. `Mensagem` traz o motivo de ERRO ou SEM_XML.

- [ ] Resumo final com `ERRO=0`. Para o que ficar em ERRO ou SEM_XML, decidir caso a caso (SEM_XML: XML fora de Processados/Erro, restaurar o arquivo e repetir).
- [ ] Guardar os CSVs de resultado fora do git (contêm dados de empresas).

## (f) Rollback para a 2026.12.04-1

```powershell
cd C:\Friozem\importacao_notas\tools\deploy
.\rollback.ps1 -Versao 2026.12.04-1 -WhatIf
.\rollback.ps1 -Versao 2026.12.04-1
.\servico.ps1 -Acao Status
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --testar-token
```

Restaurar o config do backup, se tiver sido alterado:

```powershell
$bk = 'C:\Friozem\importacao_notas\backup-config-<carimbo>'
.\servico.ps1 -Acao Stop
Copy-Item "$bk\appsettings.Production.json" C:\Friozem\importacao_notas\config\ -Force
.\servico.ps1 -Acao Start
```

- [ ] Serviço `Running` na 2026.12.04-1 e `--testar-token` com HTTP 200, host de produção, porta 443.
- [ ] A 2026.12.04-1 mantém a correção da I10 (IE do XML); só a CLI `--atualizar-i10` deixa de existir. As atualizações já enviadas ao WMS não são desfeitas pelo rollback.
- [ ] Alternativa: o `publicar-release.ps1` guarda o `current` anterior em `C:\Friozem\importacao_notas\backups\current_<carimbo>.zip`.
