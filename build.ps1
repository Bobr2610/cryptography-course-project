$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet build src/Web/Web.csproj -c Release
    if ($LASTEXITCODE) { throw 'Browser build failed' }
    $source = 'src/Web/bin/Release/net10.0/wwwroot/_framework'
    $destination = 'src/Server/wwwroot/_framework'
    New-Item -ItemType Directory -Force $destination | Out-Null
    Get-ChildItem -LiteralPath $source -File | Where-Object Extension -NotIn '.gz','.map' |
        Copy-Item -Destination $destination -Force
    dotnet build src/Server/Server.csproj -c Release
    if ($LASTEXITCODE) { throw 'Server build failed' }
} finally { Pop-Location }

