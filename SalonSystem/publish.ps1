<#
Builds the folder that gets copied to the salon's PC.

    .\publish.ps1                       # everything included: the PC needs nothing installed except SQL Server
    .\publish.ps1 -FrameworkDependent   # much smaller, but the PC needs the .NET 10 Desktop and ASP.NET Core runtimes

Result (in .\publish):

    SalonSystem.exe          <- the program the staff open
    appsettings.json         <- salon name, currency, address of the API
    Api\Salon.Api.exe        <- the API; SalonSystem.exe starts it by itself when it is not running
    Api\appsettings.json     <- the SQL Server connection string
    Database\createDatabase.sql
    Doc\Users.md             <- how the admin and the cashier accounts are created
    README.md                <- deploy steps and settings

If a feedback.key file is next to this script, its content is written into Api\appsettings.json
(Feedback:Key), so the published folder contains that secret.
#>
param(
    [string]$Output = (Join-Path $PSScriptRoot 'publish'),
    [switch]$FrameworkDependent
)
$ErrorActionPreference = 'Stop'
$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }

if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }

dotnet publish (Join-Path $PSScriptRoot 'src\Salon.Desktop') -c Release -r win-x64 --self-contained $selfContained -o $Output --nologo
if ($LASTEXITCODE -ne 0) { throw 'Publishing the desktop app failed.' }

dotnet publish (Join-Path $PSScriptRoot 'src\Salon.Api') -c Release -r win-x64 --self-contained $selfContained -o (Join-Path $Output 'Api') --nologo
if ($LASTEXITCODE -ne 0) { throw 'Publishing the API failed.' }

Copy-Item (Join-Path $PSScriptRoot 'Database') (Join-Path $Output 'Database') -Recurse
Copy-Item (Join-Path $PSScriptRoot 'Doc') (Join-Path $Output 'Doc') -Recurse
Copy-Item (Join-Path $PSScriptRoot 'README.md') $Output

# The key that lets the API collect feedback from the website (the same value as the website's
# FEEDBACK_KEY secret). It lives in feedback.key next to this script, which git ignores, and is
# written into the published settings so nothing has to be typed on the salon's PC.
$keyFile = Join-Path $PSScriptRoot 'feedback.key'
$hasKey = $false
if (Test-Path $keyFile) {
    $key = (Get-Content $keyFile -Raw).Trim()
    $settingsFile = Join-Path $Output 'Api\appsettings.json'
    $settings = Get-Content $settingsFile -Raw
    $pattern = '("Feedback"\s*:\s*\{[^}]*?"Key"\s*:\s*)""'
    if ($key -and $settings -match $pattern) {
        $settings = [regex]::Replace($settings, $pattern, { param($m) $m.Groups[1].Value + '"' + $key + '"' })
        Set-Content $settingsFile -Value $settings -NoNewline -Encoding utf8
        $hasKey = $true
    }
}

Write-Host ''
Write-Host "Published to $Output"
Write-Host '1. Run Database\createDatabase.sql on the SQL Server (once).'
Write-Host '2. Check the connection string in Api\appsettings.json.'
Write-Host '3. Start SalonSystem.exe.'
if ($hasKey) { Write-Host 'The feedback key is included: copy this folder to the salon PC directly, not through a public link.' }
else { Write-Host 'No feedback.key file: feedback from the website will not be collected until Feedback:Key is set.' }
