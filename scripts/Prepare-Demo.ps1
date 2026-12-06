#Requires -Version 7.0
param([switch]$Rebuild)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-CruceTools
$secretPath = Join-Path $env:APPDATA 'Microsoft/UserSecrets/cruce-server-auth/secrets.json'
if (-not (Test-Path -LiteralPath $secretPath)) { throw 'Falta la configuración local. Consulta README.' }
$config = Get-Content -LiteralPath $secretPath -Raw | ConvertFrom-Json -AsHashtable
foreach ($key in @('Auth0:Domain','Auth0:ClientId','Auth0:ClientSecret','ConnectionStrings:Cruce','Bootstrap:AdminSubject','Bootstrap:AdminIssuer')) {
    if (-not $config[$key]) { throw "Falta configurar $key. No se muestran valores de credenciales." }
}
foreach ($identity in @('pr1','pr2','pr3','periodista1','periodista2','periodista3')) {
    if (-not $config["DemoUsers:${identity}:Subject"]) { throw "Falta la cuenta de demostración $identity. Consulta docs/demostracion.md." }
}
try {
    $discovery = Invoke-RestMethod -Uri ('https://' + $config['Auth0:Domain'] + '/.well-known/openid-configuration') -TimeoutSec 10
    if ($discovery.issuer -ne ('https://' + $config['Auth0:Domain'] + '/')) { throw 'Emisor inesperado.' }
} catch { throw 'No se pudo contactar con Auth0. Comprueba la conexión a Internet antes de la demo.' }
Write-Host 'Auth0 responde correctamente.'
& (Join-Path $PSScriptRoot 'Database.ps1')
if ($Rebuild) { & (Join-Path $PSScriptRoot 'Setup.ps1') }
$compiled = Join-Path $CruceRoot 'src/Cruce.Server/bin/Release/net10.0/Cruce.Server.dll'
if (-not (Test-Path -LiteralPath $compiled)) { throw 'Ejecuta Prepare-Demo.ps1 -Rebuild para compilar.' }
& (Join-Path $PSScriptRoot 'Backup-Local.ps1')
try {
    $ready = Invoke-RestMethod -Uri 'https://localhost:7240/health/ready' -TimeoutSec 8
    if ($ready.ready) { Write-Host 'CRUCE ya está listo: https://localhost:7240/'; exit 0 }
} catch { }
if (Get-NetTCPConnection -LocalPort 7240 -State Listen -ErrorAction SilentlyContinue) {
    throw 'Hay un servidor en 7240 que no confirma disponibilidad. Revisa la terminal antes de iniciar otro.'
}
Write-Host 'Configuración comprobada y respaldo guardado. Iniciando CRUCE.'
& (Join-Path $PSScriptRoot 'Start.ps1') -SkipBuild
