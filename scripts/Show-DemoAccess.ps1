#Requires -Version 7.0
param([switch]$Reveal)
$secretPath = Join-Path $env:APPDATA 'Microsoft/UserSecrets/cruce-server-auth/secrets.json'
$config = Get-Content -LiteralPath $secretPath -Raw | ConvertFrom-Json -AsHashtable
foreach ($role in @('pr','periodista')) {
    foreach ($number in 1..3) {
        $key = "$role$number"
        if (-not $config["DemoUsers:${key}:Subject"]) { continue }
        [pscustomobject]@{ Cuenta = $config["DemoUsers:${key}:Email"]; Perfil = $role;
            Password = $(if ($Reveal) { $config["DemoUsers:${key}:Password"] } else { '(oculta; usa -Reveal solo en tu terminal local)' }) }
    }
}
