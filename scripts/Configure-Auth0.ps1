#Requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Domain,
    [Parameter(Mandatory)][string]$ClientId
)

. (Join-Path $PSScriptRoot 'Common.ps1')
if ($Domain -notmatch '^[a-zA-Z0-9.-]+$' -or -not $Domain.Contains('.')) {
    throw 'Indica el dominio de Auth0 sin https://, rutas ni espacios.'
}
if ([string]::IsNullOrWhiteSpace($ClientId)) { throw 'Falta el Client ID.' }
$secureSecret = Read-Host 'Client Secret de la aplicación Regular Web de Auth0' -AsSecureString
$plainSecret = [System.Net.NetworkCredential]::new('', $secureSecret).Password
try {
    if ([string]::IsNullOrWhiteSpace($plainSecret)) { throw 'El Client Secret está vacío.' }
    $settings = @{
        'Auth0:Domain' = $Domain
        'Auth0:ClientId' = $ClientId
        'Auth0:ClientSecret' = $plainSecret
    }
    $settings | ConvertTo-Json -Compress | & dotnet user-secrets set --project $CruceProject | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron guardar las credenciales de Auth0.' }
    Write-Host 'Auth0 guardado en los secretos locales de este usuario. Reinicia CRUCE para aplicarlo.'
} finally {
    $plainSecret = $null
    $settings = $null
    $secureSecret.Dispose()
}
