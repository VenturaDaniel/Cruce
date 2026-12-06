#Requires -Version 7.0
. (Join-Path $PSScriptRoot 'Common.ps1')
$secretPath = Join-Path $env:APPDATA 'Microsoft/UserSecrets/cruce-server-auth/secrets.json'
if (-not (Test-Path -LiteralPath $secretPath)) { throw 'Configura Auth0 antes de crear las cuentas de demostración.' }
$config = Get-Content -LiteralPath $secretPath -Raw | ConvertFrom-Json -AsHashtable
$domain = $config['Auth0:Domain']
$clientId = $config['Auth0:ClientId']
if (-not $domain -or -not $clientId) { throw 'Falta la configuración de Auth0.' }
if ($domain -ne 'dev-psb3jg4bfdfxfpjl.us.auth0.com') { throw 'Este script solo crea ejemplos en el tenant de desarrollo de CRUCE.' }
foreach ($role in @('pr','periodista')) {
    foreach ($number in 1..3) {
        $key = "$role$number"
        $email = "$key@demo.cruce.test"
        if ($config["DemoUsers:${key}:Subject"]) { Write-Host "$email ya está registrado para la demostración."; continue }
        $password = $config["DemoUsers:${key}:Password"]
        if (-not $password) {
            $password = 'Cx!' + [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(18)) + 'a9$'
            @{ "DemoUsers:${key}:Password" = $password; "DemoUsers:${key}:Email" = $email } |
                ConvertTo-Json -Compress | & dotnet user-secrets set --project $CruceProject | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'No se pudo guardar la credencial de demostración.' }
        }
        $body = @{ client_id = $clientId; email = $email; password = $password; connection = 'Username-Password-Authentication'; name = "Demo $key" } | ConvertTo-Json -Compress
        try { $created = Invoke-RestMethod -Method Post -Uri "https://$domain/dbconnections/signup" -ContentType 'application/json' -Body $body }
        catch { throw "No se pudo registrar $email. Revisa la conexión de contraseña de Auth0. No se modifican cuentas existentes." }
        $id = if ($created.user_id) { [string]$created.user_id } else { 'auth0|' + [string]$created._id }
        if ($id -notmatch '^auth0\|[a-zA-Z0-9]+$') { throw 'Auth0 no devolvió una identidad válida. Revisa el usuario en el panel antes de repetir.' }
        @{ "DemoUsers:${key}:Subject" = $id; "DemoUsers:${key}:Email" = $email } |
            ConvertTo-Json -Compress | & dotnet user-secrets set --project $CruceProject | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo guardar el identificador de demostración.' }
        Write-Host "$email creado en Auth0. Contraseña guardada en User Secrets."
        $password = $null; $body = $null
    }
}
Write-Host 'Ejecuta scripts/Seed-Demo.ps1 para crear perfiles y contenido en PostgreSQL.'
