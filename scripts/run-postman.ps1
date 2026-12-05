<#
.SYNOPSIS
  Corre la colección Postman con newman contra el stack de docker compose.

.DESCRIPTION
  Las contraseñas salen de variables de entorno y se pasan a newman con --env-var:
    ADMIN_PASSWORD  contraseña de administrador01 (App__AdminPassword del .env)
    DEMO_PASSWORD   contraseña de los usuarios demo (App__DemoUserPassword del .env)
  Si no están definidas y existe .env en la raíz del repo, se leen de App__AdminPassword y App__DemoUserPassword.
  Nunca imprime los valores. Sale con el código de newman (0 = todo pasó).

.EXAMPLE
  ./scripts/run-postman.ps1
  ./scripts/run-postman.ps1 -Environment local -Newman E:\tools\newman\node_modules\.bin\newman.cmd
#>
param(
    [ValidateSet('docker', 'local')]
    [string]$Environment = 'docker',
    [string]$BaseUrl,
    [string]$Newman
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$postman = Join-Path $root 'postman'

function Get-DotEnvValue([string]$name) {
    $file = Join-Path $root '.env'
    if (-not (Test-Path $file)) { return $null }
    foreach ($line in Get-Content $file) {
        if ($line -match "^\s*$([regex]::Escape($name))\s*=(.*)$") { return $Matches[1].Trim() }
    }
    return $null
}

$adminPassword = if ($env:ADMIN_PASSWORD) { $env:ADMIN_PASSWORD } else { Get-DotEnvValue 'App__AdminPassword' }
$demoPassword = if ($env:DEMO_PASSWORD) { $env:DEMO_PASSWORD } else { Get-DotEnvValue 'App__DemoUserPassword' }
if (-not $adminPassword) { Write-Error 'Defina ADMIN_PASSWORD (o App__AdminPassword en .env).' }
if (-not $demoPassword) { Write-Error 'Defina DEMO_PASSWORD (o App__DemoUserPassword en .env); la colección usa los usuarios demo.' }

if (-not $Newman) {
    $cmd = Get-Command newman -ErrorAction SilentlyContinue
    $Newman = if ($cmd) { $cmd.Source } else { 'npx' }
}

$newmanArgs = @(
    'run', (Join-Path $postman 'GimnasioAtencion.postman_collection.json'),
    '-e', (Join-Path $postman "$Environment.postman_environment.json"),
    '--working-dir', $postman,
    '--env-var', "adminPassword=$adminPassword",
    '--env-var', "demoPassword=$demoPassword"
)
if ($BaseUrl) { $newmanArgs += @('--env-var', "baseUrl=$($BaseUrl.TrimEnd('/'))") }
if ($Newman -eq 'npx') { $newmanArgs = @('--yes', 'newman') + $newmanArgs }

Write-Host "newman: colección GimnasioAtencion, entorno $Environment"
& $Newman @newmanArgs
exit $LASTEXITCODE
