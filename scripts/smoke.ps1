<#
.SYNOPSIS
  Smoke test del stack desplegado (nginx + API).

.DESCRIPTION
  1. GET /health -> 200
  2. Login de administrador01 (contraseña desde la variable de entorno ADMIN_PASSWORD) -> JWE de 5 partes
  3. GET /api/services/app/Welcome/GetSummary con el token -> 200
  4. POST /api/TokenAuth/Logout y el mismo token -> 401
  Sale con código 0 si todo pasa y 1 si algo falla. Nunca imprime la contraseña ni el token.

.EXAMPLE
  $env:ADMIN_PASSWORD = '...'; ./scripts/smoke.ps1 http://localhost:4200
#>
param(
    [string]$BaseUrl = 'http://localhost:4200',
    [string]$UserName = 'administrador01',
    [int]$TimeoutSec = 30
)

$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')
$failures = 0

function Write-Result([bool]$ok, [string]$message) {
    if ($ok) { Write-Host "[OK]    $message" -ForegroundColor Green }
    else { Write-Host "[FALLA] $message" -ForegroundColor Red; $script:failures++ }
}

# Devuelve el código HTTP sin lanzar excepción en 4xx/5xx (compatible con Windows PowerShell 5.1 y PowerShell 7).
function Invoke-Http([string]$Method, [string]$Path, [string]$Token, [string]$Body) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $params = @{ Uri = "$BaseUrl$Path"; Method = $Method; Headers = $headers; TimeoutSec = $TimeoutSec; UseBasicParsing = $true }
    if ($Body) { $params['Body'] = $Body; $params['ContentType'] = 'application/json' }
    try {
        $r = Invoke-WebRequest @params
        return [pscustomobject]@{ Status = [int]$r.StatusCode; Content = $r.Content }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -ne $resp) { return [pscustomobject]@{ Status = [int]$resp.StatusCode; Content = $null } }
        return [pscustomobject]@{ Status = 0; Content = $null }
    }
}

Write-Host "Smoke contra $BaseUrl"

# 1. Health
$r = Invoke-Http GET '/health'
Write-Result ($r.Status -eq 200) "GET /health -> $($r.Status)"

# 2. Login
if ([string]::IsNullOrEmpty($env:ADMIN_PASSWORD)) {
    Write-Result $false 'La variable de entorno ADMIN_PASSWORD no está definida'
    exit 1
}
$loginBody = @{ userNameOrEmailAddress = $UserName; password = $env:ADMIN_PASSWORD; rememberClient = $false } | ConvertTo-Json -Compress
$r = Invoke-Http POST '/api/TokenAuth/Authenticate' $null $loginBody
$loginBody = $null
$token = $null
if ($r.Status -eq 200 -and $r.Content) {
    try { $token = ($r.Content | ConvertFrom-Json).result.accessToken } catch { $token = $null }
}
Write-Result ($null -ne $token) "POST /api/TokenAuth/Authenticate ($UserName) -> $($r.Status)"
if (-not $token) { Write-Host "Resultado: $failures falla(s)"; exit 1 }
$parts = $token.Split('.').Count
Write-Result ($parts -eq 5) "El token es JWE de 5 partes (partes: $parts)"

# 3. Endpoint autenticado
$r = Invoke-Http GET '/api/services/app/Welcome/GetSummary' $token
Write-Result ($r.Status -eq 200) "GET Welcome/GetSummary con token -> $($r.Status)"

# 4. Logout y token revocado
$r = Invoke-Http POST '/api/TokenAuth/Logout' $token
Write-Result ($r.Status -eq 200 -or $r.Status -eq 204) "POST /api/TokenAuth/Logout -> $($r.Status)"
$r = Invoke-Http GET '/api/services/app/Welcome/GetSummary' $token
Write-Result ($r.Status -eq 401) "El mismo token tras el logout -> $($r.Status) (se espera 401)"
$token = $null

if ($failures -gt 0) { Write-Host "Resultado: $failures falla(s)" -ForegroundColor Red; exit 1 }
Write-Host 'Resultado: smoke OK' -ForegroundColor Green
exit 0
