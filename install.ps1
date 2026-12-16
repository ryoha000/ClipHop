param([switch]$AppOnly)
$ErrorActionPreference = 'Stop'

$source = $PSScriptRoot
if (!(Test-Path "$source\app\ClipHop.exe")) { throw 'Please extract the release archive first and run Install.cmd from there.' }
$app = Join-Path $env:LOCALAPPDATA 'Programs\ClipHop'
$exe = Join-Path $app 'ClipHop.exe'
$name = 'ClipHop - Clipboard History'
$old = Get-Process -Name ClipHop -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
if ($old) { throw 'Quit ClipHop from its tray menu before installing.' }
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
Write-Host 'ClipHop records text and images locally. Use the tray icon to pause, clear history or quit.'
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'ClipHop.lnk'
try {
    $who = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    $existing = Get-ScheduledTask -TaskName $name -TaskPath '\' -ErrorAction SilentlyContinue
    if ($existing -and ($existing.Actions.Count -ne 1 -or $existing.Actions[0].Execute -ne $exe)) {
        throw 'A different task already uses this name.'
    }
    $action = New-ScheduledTaskAction -Execute $exe -Argument '--background' -WorkingDirectory $app
    $trigger = New-ScheduledTaskTrigger -AtLogOn -User $who
    $recovery = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) -RepetitionInterval (New-TimeSpan -Minutes 1)
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
        -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
    $principal = New-ScheduledTaskPrincipal -UserId $who -LogonType Interactive -RunLevel Limited
    Register-ScheduledTask -TaskName $name -Action $action -Trigger @($trigger, $recovery) -Settings $settings -Principal $principal `
        -Description 'Start ClipHop clipboard history in the user tray and retry if the app crashes.' -Force | Out-Null
    Remove-ItemProperty -LiteralPath 'HKCU:\Volatile Environment' -Name 'ClipHop_ExitRequested' -ErrorAction SilentlyContinue
    Start-ScheduledTask -TaskName $name
    if ((Test-Path -LiteralPath $startup) -and (New-Object -ComObject WScript.Shell).CreateShortcut($startup).TargetPath -eq $exe) {
        Remove-Item -LiteralPath $startup
    }
    Write-Host "Enabled login and crash recovery: $name"
} catch {
    Write-Warning "Scheduled recovery unavailable: $_"
    $auto = (New-Object -ComObject WScript.Shell).CreateShortcut($startup)
    if ($auto.TargetPath -and $auto.TargetPath -ne $exe) { throw "Shortcut already exists: $startup" }
    $auto.TargetPath = $exe
    $auto.Arguments = '--background'
    $auto.WorkingDirectory = $app
    $auto.Save()
    Start-Process -FilePath $exe -ArgumentList '--background' -WindowStyle Hidden
    Write-Host 'Startup shortcut installed. Automatic crash recovery is unavailable.'
}
