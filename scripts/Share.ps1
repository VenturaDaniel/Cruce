#Requires -Version 7.0
param([switch]$SkipBuild)

. (Join-Path $PSScriptRoot 'Common.ps1')
$shareDir = Join-Path $CruceRoot '.tools/tunnel'
$connector = Join-Path $shareDir 'cloudflared.exe'
$tunnel = $null
$server = $null

try {
    Assert-CruceTools
    foreach ($port in @(7240, 7241)) {
        if (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) {
            throw "El puerto $port ya está ocupado. Detén la terminal de CRUCE con Ctrl+C antes de compartir."
        }
    }
    if (-not $SkipBuild) {
        & (Join-Path $PSScriptRoot 'Setup.ps1')
    }
    if (-not (Test-Path -LiteralPath (Join-Path $CruceRoot 'src/Cruce.Server/wwwroot/index.html'))) {
        throw 'Ejecuta scripts/Setup.ps1 antes de compartir.'
    }
    New-Item -ItemType Directory -Path $shareDir -Force | Out-Null
    if (-not (Test-Path -LiteralPath $connector)) {
        Write-Host 'Descargando el conector oficial de Cloudflare en .tools (fuera de Git)...'
        $release = Invoke-RestMethod 'https://api.github.com/repos/cloudflare/cloudflared/releases/latest'
        $asset = $release.assets | Where-Object name -eq 'cloudflared-windows-amd64.exe'
        if ($asset.digest -notmatch '^sha256:[a-f0-9]{64}$') { throw 'No se recibió la suma SHA256 oficial.' }
        Invoke-WebRequest $asset.browser_download_url -OutFile $connector
        $hash = (Get-FileHash -LiteralPath $connector -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($asset.digest -ne "sha256:$hash") {
            Remove-Item -LiteralPath $connector
            throw 'El conector no coincide con la suma SHA256 oficial.'
        }
    }
    $runId = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
    $tunnelLog = Join-Path $shareDir "tunnel-$runId.log"
    $tunnel = Start-Process -FilePath $connector -ArgumentList @('tunnel', '--no-autoupdate', '--url', 'http://127.0.0.1:7241') -WindowStyle Hidden -PassThru -RedirectStandardError $tunnelLog -RedirectStandardOutput (Join-Path $shareDir "tunnel-$runId.out.log")
    $deadline = [DateTime]::UtcNow.AddSeconds(45)
    $publicUrl = $null
    while ([DateTime]::UtcNow -lt $deadline -and -not $tunnel.HasExited) {
        if (Test-Path -LiteralPath $tunnelLog) {
            $logText = Get-Content -LiteralPath $tunnelLog -Raw
            if ($logText) {
                $found = [regex]::Match($logText, 'https://[a-z0-9-]+\.trycloudflare\.com')
                if ($found.Success) { $publicUrl = $found.Value; break }
            }
        }
        Start-Sleep -Milliseconds 500
    }
    if (-not $publicUrl) { throw "No se pudo crear el enlace. Revisa $tunnelLog" }
    $publicHost = ([uri]$publicUrl).DnsSafeHost
    $startInfo = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
    $startInfo.WorkingDirectory = $CruceRoot
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    foreach ($argument in @('run', '--project', $CruceProject, '--configuration', 'Release', '--no-build', '--no-launch-profile', '--', '--urls', 'https://localhost:7240;http://127.0.0.1:7241')) {
        $startInfo.ArgumentList.Add($argument)
    }
    $startInfo.Environment['ASPNETCORE_ENVIRONMENT'] = 'Development'
    $startInfo.Environment['LocalProxy__Enabled'] = 'true'
    $startInfo.Environment['AllowedHosts'] = "localhost;$publicHost"
    # Evitar registrar consultas de callback/códigos de autenticación y SQL de la demo.
    $startInfo.Environment['Logging__LogLevel__Microsoft.AspNetCore'] = 'Warning'
    $startInfo.Environment['Logging__LogLevel__Microsoft.EntityFrameworkCore'] = 'Warning'
    $server = [System.Diagnostics.Process]::Start($startInfo)
    $ready = $false
    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    while ([DateTime]::UtcNow -lt $deadline -and -not $server.HasExited) {
        try {
            $check = Invoke-RestMethod 'http://127.0.0.1:7241/health/ready' -Headers @{ Host = $publicHost; 'X-Forwarded-Proto' = 'https' } -TimeoutSec 3
            if ($check.ready) { $ready = $true; break }
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $ready) { throw 'El servidor no está listo. Comprueba PostgreSQL y Auth0 con scripts/Prepare-Demo.ps1.' }
    @{
        url = "$publicUrl/"; callback = "$publicUrl/callback"; logout = "$publicUrl/"
        createdAt = [DateTime]::UtcNow.ToString('o'); serverPid = $server.Id; tunnelPid = $tunnel.Id
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $shareDir 'current.json') -Encoding utf8
    Write-Host "`nEnlace público: $publicUrl/" -ForegroundColor Green
    Write-Host "Auth0 → Allowed Callback URLs: AGREGA $publicUrl/callback"
    Write-Host "Auth0 → Allowed Logout URLs: AGREGA $publicUrl/"
    Write-Host 'Conserva también las direcciones localhost. No uses comodines.'
    Write-Host 'Cada persona entra con su cuenta. Se utiliza la misma base local.'
    Write-Host 'Mantén el equipo encendido y esta terminal abierta. Ctrl+C detiene servidor y enlace.'
    while (-not $server.HasExited -and -not $tunnel.HasExited) { Start-Sleep -Seconds 1 }
    throw 'Se detuvo el servidor o el conector. El enlace ya no estará disponible.'
} finally {
    foreach ($child in @($server, $tunnel)) {
        if ($null -ne $child) {
            if (-not $child.HasExited) { $child.Kill($true); $child.WaitForExit() }
            $child.Dispose()
        }
    }
}
