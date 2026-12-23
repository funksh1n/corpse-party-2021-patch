param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('Save', 'Restore', 'List')]
    [string] $Action,

    [Parameter(Position = 1)]
    [string] $Name,

    [Parameter(Position = 2)]
    [ValidatePattern('^(CPCAP[1-5]DATA(0[1-9]|10)|CPTEMP[1-5]|CPTEMPExtra|CPTEMP7|CPTEMP8)$')]
    [string] $Slot,

    [switch] $Restart
)

$ErrorActionPreference = 'Stop'
$saveRoot = Join-Path $env:APPDATA 'CorpseParty'
$pointRoot = Join-Path $PSScriptRoot 'dev-savepoints'
$gameExe = Join-Path $PSScriptRoot 'CorpseParty.exe'

function Assert-GameStopped {
    if (Get-Process -Name 'CorpseParty' -ErrorAction SilentlyContinue) {
        throw 'Close Corpse Party before saving or restoring a checkpoint. This avoids racing the game while it writes saves.'
    }
}

if ($Action -eq 'List') {
    if (Test-Path $pointRoot) {
        Get-ChildItem $pointRoot -Directory | ForEach-Object {
            $metaPath = Join-Path $_.FullName 'checkpoint.json'
            if (Test-Path $metaPath) { Get-Content $metaPath -Raw | ConvertFrom-Json }
        } | Format-Table Name, Slot, Captured
    }
    exit
}

if ([string]::IsNullOrWhiteSpace($Name)) { throw 'Provide a checkpoint name.' }
if ($Name -notmatch '^[\w.-]{1,64}$') { throw 'Checkpoint names may contain letters, digits, dot, underscore, and dash (up to 64 characters).' }
if ([string]::IsNullOrWhiteSpace($Slot)) { throw 'Provide a game slot, such as CPCAP1DATA01.' }
Assert-GameStopped

$slotFile = Join-Path $saveRoot ($Slot + '.bin')
$systemFile = Join-Path $saveRoot 'CPSYSTEM.bin'
$checkpointDir = Join-Path $pointRoot $Name

if ($Action -eq 'Save') {
    if (-not (Test-Path $slotFile)) { throw "Save slot not found: $slotFile. Save once in-game first, then capture it." }
    New-Item -ItemType Directory -Path $checkpointDir -Force | Out-Null
    Copy-Item -LiteralPath $slotFile -Destination (Join-Path $checkpointDir ($Slot + '.bin')) -Force
    if (Test-Path $systemFile) { Copy-Item -LiteralPath $systemFile -Destination (Join-Path $checkpointDir 'CPSYSTEM.bin') -Force }
    [pscustomobject]@{ Name = $Name; Slot = $Slot; Captured = (Get-Date).ToString('o') } |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $checkpointDir 'checkpoint.json') -Encoding UTF8
    Write-Host "Captured '$Name' from $Slot."
    exit
}

$checkpointSlot = Join-Path $checkpointDir ($Slot + '.bin')
if (-not (Test-Path $checkpointSlot)) { throw "Checkpoint '$Name' does not contain $Slot." }
New-Item -ItemType Directory -Path $saveRoot -Force | Out-Null
Copy-Item -LiteralPath $checkpointSlot -Destination $slotFile -Force
$checkpointSystem = Join-Path $checkpointDir 'CPSYSTEM.bin'
if (Test-Path $checkpointSystem) { Copy-Item -LiteralPath $checkpointSystem -Destination $systemFile -Force }
Write-Host "Restored '$Name' to $Slot. Launch the game and load that slot."
if ($Restart) { Start-Process -FilePath $gameExe -WorkingDirectory $PSScriptRoot }
