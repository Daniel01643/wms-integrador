# Checklist da release 2026.12.04-1: hotfix da I10 (IE do destinatário)

> **O DEPLOY NÃO FOI EXECUTADO.** O pacote só foi gerado localmente. Nada foi copiado, publicado ou alterado no servidor, e nada foi enviado ao remoto (sem push). Sem credenciais neste arquivo.

- Conteúdo: a I10 passa a enviar a IE do destinatário (`dest/IE`) em vez de `ISENTO` fixo. CPF, `indIEDest` 2 ou 9, ou IE ausente continuam enviando `ISENTO`. Nenhuma outra interface mudou. Sem chaves novas de configuração.
- Pacote: `c:\wms-integrador\artifacts\2026.12.04-1\KitWmsIntegrador-2026.12.04-1-win-x64.zip` (46.814.189 bytes). A pasta `artifacts\` é ignorada pelo git.
- SHA-256: `C6BBA80CCFE386DB3922721F7850E33A1575AA0FB1BE4745E30EEC8F566C9398`
- Scripts: pasta `c:\wms-integrador\deploy\` (copiar junto do zip)
- Manuais (sem alteração nesta release; opcional): `c:\wms-integrador\artifacts\2026.12.04-1\manuais.zip` (SHA-256 `9CC5CB0570782832B2412363C90F7E2178F6FDD59F53F30770CA2FA5673E029F`)
- Servidor: SRVAPPALC02 (200.200.200.213), PowerShell como Administrador. Release atual esperada: 2026.11.18-1.
- Esforço: registrar somente em horas (humanas e de IA) em `docs\CONTROLE-ESFORCO.md`.

## 1. Copiar o pacote para o servidor (PSSession, em blocos de 4 MB)

```powershell
$zip = 'c:\wms-integrador\artifacts\2026.12.04-1\KitWmsIntegrador-2026.12.04-1-win-x64.zip'
$c = Import-Clixml "$env:USERPROFILE\.srv-cred.xml"
$s = New-PSSession -ComputerName 200.200.200.213 -Credential $c
Invoke-Command -Session $s { New-Item -ItemType Directory -Force C:\temp | Out-Null; Remove-Item C:\temp\KitWmsIntegrador-2026.12.04-1-win-x64.zip -ErrorAction SilentlyContinue }
Copy-Item 'c:\wms-integrador\deploy' -Destination C:\temp\deploy -ToSession $s -Recurse -Force
$tam = 4MB
$fs = [IO.File]::OpenRead($zip); $buf = New-Object byte[] $tam
while (($n = $fs.Read($buf,0,$tam)) -gt 0) {
  $parte = if ($n -eq $tam) { $buf } else { $buf[0..($n-1)] }
  Invoke-Command -Session $s -ArgumentList (,$parte) -ScriptBlock {
    param($b)
    $f = [IO.File]::Open('C:\temp\KitWmsIntegrador-2026.12.04-1-win-x64.zip','Append','Write'); $f.Write($b,0,$b.Length); $f.Close()
  }
}
$fs.Close()
```

(Alternativa, se o share administrativo funcionar: `Copy-Item $zip '\\200.200.200.213\C$\temp\' -Force`.)

- [ ] Zip e `deploy\` em `C:\temp` do servidor.

## 2. Conferir o hash SHA-256

Hash esperado: `C6BBA80CCFE386DB3922721F7850E33A1575AA0FB1BE4745E30EEC8F566C9398`

```powershell
# na máquina de build
(Get-FileHash 'c:\wms-integrador\artifacts\2026.12.04-1\KitWmsIntegrador-2026.12.04-1-win-x64.zip' -Algorithm SHA256).Hash

# no servidor
(Get-FileHash C:\temp\KitWmsIntegrador-2026.12.04-1-win-x64.zip -Algorithm SHA256).Hash -eq 'C6BBA80CCFE386DB3922721F7850E33A1575AA0FB1BE4745E30EEC8F566C9398'
```

- [ ] Resultado `True`. Se `False`, parar, apagar o zip do servidor e copiar de novo (tamanho esperado: 46.814.189 bytes).
- [ ] Anotar a release atual: `Get-ChildItem C:\Friozem\importacao_notas\app\releases | Sort-Object LastWriteTime | Select-Object Name` (esperado: 2026.11.18-1).

## 3. Backup da configuração

```powershell
$dest = "C:\Friozem\importacao_notas\backup-config-$(Get-Date -Format yyyyMMdd-HHmm)"
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item C:\Friozem\importacao_notas\config\* $dest -Recurse
Copy-Item C:\Friozem\importacao_notas\app\current\appsettings*.json $dest -ErrorAction SilentlyContinue
Get-ChildItem $dest -Recurse | Select-Object FullName, Length
```

- [ ] `appsettings.Production.json` presente no backup. Anotar o nome da pasta. Não copiar variáveis `WMS__*` para arquivos nem para o chat.

## 4. Publicar (`-WhatIf` e depois de verdade)

Avisar antes: o serviço reinicia. Conferir que não há pacote em processamento.

```powershell
cd C:\temp\deploy
.\publicar-release.ps1 -ReleaseZip C:\temp\KitWmsIntegrador-2026.12.04-1-win-x64.zip -Versao 2026.12.04-1 -WhatIf
.\publicar-release.ps1 -ReleaseZip C:\temp\KitWmsIntegrador-2026.12.04-1-win-x64.zip -Versao 2026.12.04-1
.\servico.ps1 -Acao Status
```

- [ ] `-WhatIf` sem erro; publicação real concluída; serviço `Running`.
- [ ] `& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --testar-token` com HTTP 200, host de produção, porta 443.

## 5. Conferir o log

```powershell
$log = (Get-ChildItem C:\Friozem\importacao_notas -Recurse -Filter worker.out.log | Select-Object -First 1).FullName
Get-Content $log -Tail 400
Get-Content $log -Tail 400 | Select-String 'I10|erro|falha|ISENTO'
```

- [ ] Serviço iniciou sem exceção no log.
- [ ] Na primeira nota nova com empresa nova, a I10 foi enviada sem erro e a empresa ficou cadastrada com a IE do XML (nota de CNPJ com IE preenchida) ou `ISENTO` (CPF ou sem IE). Conferir no WMS.
- [ ] As notas que já estavam nas pastas foram processadas normalmente.
- [ ] Não rodar a atualização em lote das empresas antigas (fora deste hotfix).

## 6. Rollback (volta para a 2026.11.18-1)

```powershell
cd C:\Friozem\importacao_notas\tools\deploy
.\rollback.ps1 -Versao 2026.11.18-1 -WhatIf
.\rollback.ps1 -Versao 2026.11.18-1
.\servico.ps1 -Acao Status
& 'C:\Friozem\importacao_notas\app\current\KitWmsIntegrador.Worker.exe' --testar-token
```

Restaurar o config do backup do §3 se ele tiver sido alterado:

```powershell
$bk = 'C:\Friozem\importacao_notas\backup-config-<carimbo do §3>'
.\servico.ps1 -Acao Stop
Copy-Item "$bk\appsettings.Production.json" C:\Friozem\importacao_notas\config\ -Force
.\servico.ps1 -Acao Start
```

- [ ] Serviço `Running` na 2026.11.18-1 e `--testar-token` com HTTP 200, host de produção, porta 443.
- [ ] Com o rollback, a I10 volta a enviar `ISENTO` para todas as empresas novas.
- [ ] O `publicar-release.ps1` guarda um zip do `current` anterior em `C:\Friozem\importacao_notas\backups\current_<carimbo>.zip` (alternativa de restauração).
