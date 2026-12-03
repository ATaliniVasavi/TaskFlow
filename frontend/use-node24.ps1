$nodeHome = Join-Path $env:LOCALAPPDATA 'Programs\node-v24.22.3-win-x64'
$frontendRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

if (-not (Test-Path -LiteralPath (Join-Path $nodeHome 'node.exe'))) {
    throw "Node 24.22.3 was not found at $nodeHome."
}

if (-not (Test-Path -LiteralPath (Join-Path $frontendRoot 'node_modules\.bin\ng.cmd'))) {
    throw "Angular CLI is not installed in $frontendRoot. Run npm ci first."
}

$env:Path = "$nodeHome;$frontendRoot\node_modules\.bin;$env:Path"
Write-Host "Using Node $(& (Join-Path $nodeHome 'node.exe') --version)"
Write-Host 'Angular CLI is available. You can now run: ng serve -o'
