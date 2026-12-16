param([switch]$AppOnly)
$ErrorActionPreference = 'Stop'

$source = $PSScriptRoot
if (!(Test-Path "$source\app\ClipHop.exe")) { throw 'Please extract the release archive first and run Install.cmd from there.' }
if (Get-Process -Name ClipHop -ErrorAction SilentlyContinue) { throw 'Please close ClipHop and try again.' }

$app = Join-Path $env:LOCALAPPDATA 'Programs\ClipHop'
$plugin = Join-Path $env:LOCALAPPDATA 'Microsoft\PowerToys\PowerToys Run\Plugins\ClipHop'
$link = Join-Path ([Environment]::GetFolderPath('Programs')) 'ClipHop.lnk'
if ((Test-Path -LiteralPath $app) -and !(Test-Path "$app\ClipHop.exe")) { throw "Directory already exists: $app" }
if (!$AppOnly -and (Test-Path -LiteralPath $plugin)) {
    if ((Get-Content "$plugin\plugin.json" -Raw | ConvertFrom-Json).ID -ne 'E79958A5301D410D95D568B0BCB4D51C') {
        throw "Another plugin is installed at $plugin"
    }
    if (Get-Process -Name PowerToys.PowerLauncher -ErrorAction SilentlyContinue) {
        throw 'Please exit PowerToys before updating the plugin.'
    }
}

New-Item -ItemType Directory -Path $app -Force | Out-Null
Copy-Item -Path "$source\app\*" -Destination $app -Recurse -Force
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
$shortcut.TargetPath = "$app\ClipHop.exe"
$shortcut.WorkingDirectory = $app
$shortcut.IconLocation = "$app\ClipHop.exe,0"
$shortcut.Description = 'ClipHop - Clipboard history'
$shortcut.Save()
Write-Host "Installed ClipHop: $app"
if (!$AppOnly) {
    New-Item -ItemType Directory -Path $plugin -Force | Out-Null
    Copy-Item -Path "$source\plugin\*" -Destination $plugin -Force
    Write-Host "Installed PowerToys Run plugin: $plugin"
    Write-Host 'Restart PowerToys to activate the v: keyword.'
}
Write-Host 'Use Win+V to enable Windows clipboard history if needed.'
