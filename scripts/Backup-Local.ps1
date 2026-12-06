#Requires -Version 7.0
. (Join-Path $PSScriptRoot 'Common.ps1')
$backupDir = Join-Path $CruceRoot '.tools/backups'
New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
$backup = Join-Path $backupDir ('cruce-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.dump')
$start = [Diagnostics.ProcessStartInfo]::new()
$start.FileName = 'docker'
foreach ($argument in @('exec','cruce-postgres','pg_dump','-U','cruce','-d','cruce','--format=custom')) { $start.ArgumentList.Add($argument) }
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$process = [Diagnostics.Process]::Start($start)
$errors = $process.StandardError.ReadToEndAsync()
$output = [IO.File]::Create($backup)
try { $process.StandardOutput.BaseStream.CopyTo($output) } finally { $output.Dispose() }
$process.WaitForExit()
if ($process.ExitCode -ne 0 -or (Get-Item -LiteralPath $backup).Length -eq 0) { throw 'No se pudo crear el respaldo. Comprueba Docker y la base cruce.' }
Write-Host "Respaldo local creado: $backup"
$process.Dispose()
