# =====================================================================
# Podklyuchenie Unity MCP servera k Koda Desktop
# Zapusk: dvazhdy kliknut na setup_unity_mcp.bat
# Skript zhdet zakrytiya Koda Desktop i dobavlyaet server unityMCP
# v ego konfiguraciyu (state.json). Rezervnaya kopiya sohranyaetsya
# ryadom s failom (state.json.bak-unitymcp).
# =====================================================================
param(
  [switch]$Now,
  [string]$StateFile = (Join-Path $env:APPDATA 'koda-app\state.json')
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

Write-Host ''
Write-Host '=== Koda Desktop: podklyuchenie Unity MCP ===' -ForegroundColor Cyan

if (-not (Test-Path $StateFile)) {
  Write-Host "FAIL: fail konfiguracii ne naiden: $StateFile" -ForegroundColor Red
  Write-Host 'Otkroyte Koda Desktop odin raz (lyuboy chat) i zapustite skript snova.'
  if (-not $Now) { Read-Host 'Enter dlya vyhoda' }
  exit 1
}

if (-not $Now) {
  Write-Host ''
  Write-Host 'ZAKROJTE Koda Desktop polnostyu (vse okna).' -ForegroundColor Yellow
  Write-Host 'Skript prodolzhen avtomaticheski, kak tolko vy ego zakroete...' -ForegroundColor Yellow
  while (Get-Process -Name 'Koda Desktop' -ErrorAction SilentlyContinue) { Start-Sleep -Milliseconds 500 }
  Write-Host 'Koda Desktop zakryt. Zhdu eshche 3 sekundy, kotory dosohranyat fail...'
  Start-Sleep -Seconds 3
}

# Rezervnaya kopiya
$backup = "$StateFile.bak-unitymcp"
Copy-Item $StateFile $backup -Force
Write-Host "Rezervnaya kopiya: $backup"

# Chitaem i menyaem
$raw = [System.IO.File]::ReadAllText($StateFile, [System.Text.Encoding]::UTF8)
$state = $raw | ConvertFrom-Json

if (-not $state.PSObject.Properties['settings']) {
  $state | Add-Member -NotePropertyName settings -NotePropertyValue ([pscustomobject]@{})
}
$settings = $state.settings
if (-not $settings.PSObject.Properties['mcpServers'] -or $null -eq $settings.mcpServers) {
  $settings | Add-Member -NotePropertyName mcpServers -NotePropertyValue ([pscustomobject]@{}) -Force
}

# Zapisan "super-set" poley, hodnyy i dlya formata CLI (httpUrl),
# i dlya formata ACP (type/url/headers), kotorym Desktop peredaet
# servery v agent. Lishnie poly bezopasno ignoriutsya.
$entry = [pscustomobject]([ordered]@{
  id        = 'unityMCP'
  name      = 'unityMCP'
  transport = 'http'
  type      = 'http'
  url       = 'http://127.0.0.1:8081/mcp'
  httpUrl   = 'http://127.0.0.1:8081/mcp'
  headers   = @()
  timeout   = 60000
  trust     = $true
  enabled   = $true
})
$settings.mcpServers | Add-Member -NotePropertyName unityMCP -NotePropertyValue $entry -Force

$json = $state | ConvertTo-Json -Depth 100
$tmp = "$StateFile.tmp-unitymcp"
[System.IO.File]::WriteAllText($tmp, $json, (New-Object System.Text.UTF8Encoding($false)))

# Proveryaem kopiyu pered zamenoy nastoyashchego faila
$null = [System.IO.File]::ReadAllText($tmp, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
Move-Item -Force $tmp $StateFile

Write-Host ''
Write-Host 'GOTOVO! Server unityMCP dobavlen v Koda Desktop.' -ForegroundColor Green
Write-Host '1. Otkroyte Koda Desktop.'
Write-Host '2. Otkroyte NOVYY chat (v starom tooly ne poyavyatsya).'
Write-Host '3. Proverka: Nastroyki -> MCP -> unityMCP = status "Dostupen".'
Write-Host ''
if (-not $Now) { Read-Host 'Nazhatite Enter dlya zahlopa okna' }
