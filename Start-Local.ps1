# Windows developer launcher. Run in a dedicated PowerShell session.
[CmdletBinding()]
param([switch]$Initialize)

$ErrorActionPreference = 'Stop'
$api = Join-Path $PSScriptRoot 'backend/LogisticsAI.Api'
$web = Join-Path $PSScriptRoot 'frontend'
$ai = Join-Path $PSScriptRoot 'ai-service'
$processes = @()
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousUrls = $env:ASPNETCORE_URLS
Push-Location $api
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = 'http://localhost:5281'
    if (!(Test-Path -LiteralPath (Join-Path $web 'node_modules/vite/bin/vite.js'))) {
        npm.cmd --prefix $web ci
        if ($LASTEXITCODE) { throw 'Frontend installation failed.' }
    }
    dotnet build -m:1 --disable-build-servers
    if ($LASTEXITCODE) { throw 'Backend build failed.' }
    $dll = 'bin/Debug/net11.0/LogisticsAI.Api.dll'
    if ($Initialize) {
        if (!$env:Bootstrap__Email) { $env:Bootstrap__Email = Read-Host 'First administrator email' }
        if (!$env:Bootstrap__Password) {
            $secret = Read-Host 'Administrator password (12 to 128 characters)' -AsSecureString
            $env:Bootstrap__Password = [System.Net.NetworkCredential]::new('', $secret).Password
        }
        dotnet $dll --initialize
        if ($LASTEXITCODE) { throw 'Database initialization failed.' }
    }
    $env:Bootstrap__Password = $null
    $env:Bootstrap__Email = $null

    $processes += Start-Process -FilePath python -ArgumentList 'service.py' -WorkingDirectory $ai -WindowStyle Hidden -PassThru
    $processes += Start-Process -FilePath dotnet -ArgumentList $dll -WorkingDirectory $api -WindowStyle Hidden -PassThru
    $processes += Start-Process -FilePath node -ArgumentList 'node_modules/vite/bin/vite.js' -WorkingDirectory $web -WindowStyle Hidden -PassThru
    foreach ($url in 'http://127.0.0.1:8010/health','http://localhost:5281/openapi/v1.json','http://localhost:5173/') {
        $ready = $false
        for ($i = 0; $i -lt 30; $i++) {
            if ($processes.HasExited -contains $true) { throw 'A service exited. Check local ports and run the services individually for logs.' }
            try {
                $null = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 3
                $ready = $true
                break
            } catch { Start-Sleep -Seconds 1 }
        }
        if (!$ready) { throw "Timed out waiting for $url" }
    }
    Write-Host 'Open http://localhost:5173/ in your browser. Press Ctrl+C to stop all three services.'
    while ($processes.HasExited -notcontains $true) { Start-Sleep -Seconds 1 }
    throw 'A service stopped unexpectedly.'
} finally {
    foreach ($process in $processes) {
        if (!$process.HasExited) { Stop-Process -InputObject $process -ErrorAction SilentlyContinue }
    }
    $env:Bootstrap__Password = $null
    $env:Bootstrap__Email = $null
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    $env:ASPNETCORE_URLS = $previousUrls
    Pop-Location
}
