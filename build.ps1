param([string]$PowerToysDir)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $options = @()
    if ($PowerToysDir) { $options += "-p:PowerToysDir=$PowerToysDir" }
    dotnet build ClipHop.slnx -c Release @options
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet run --project tests -c Release --no-build
    if ($LASTEXITCODE) { throw 'Tests failed.' }
    dotnet run --project tests -c Release --no-build -- --clipboard
    if ($LASTEXITCODE) { throw 'Clipboard checks failed.' }

    $dest = Join-Path $PSScriptRoot 'out\ClipHop-win-x64'
    # Package from a fresh directory so files left by a previous build cannot enter the ZIP.
    $stage = Join-Path $PSScriptRoot ("out\stage-" + [Guid]::NewGuid().ToString("N"))
    dotnet publish src/ClipHop -c Release -r win-x64 --self-contained true -o "$stage\app" -p:DebugType=None -p:SatelliteResourceLanguages=ja
    if ($LASTEXITCODE) { throw 'Publish failed.' }
    $plugin = 'src\ClipHop.Run\bin\Release\net10.0-windows10.0.19041.0'
    New-Item "$stage\plugin" -ItemType Directory -Force | Out-Null
    foreach ($file in 'ClipHop.Run.dll', 'ClipHop.Run.deps.json', 'ClipHop.png', 'plugin.json') {
        Copy-Item -LiteralPath "$plugin\$file" -Destination "$stage\plugin" -Force
    }
    Copy-Item -LiteralPath 'install.ps1', 'Install.cmd' -Destination $stage -Force
    Compress-Archive -Path "$stage\*" -DestinationPath "$dest.zip" -Force
    if ((Resolve-Path -LiteralPath $stage).Path -eq $stage -and
        (Split-Path $stage) -eq (Join-Path $PSScriptRoot 'out')) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
    Write-Host "Package: $dest.zip"
} finally {
    Pop-Location
}
