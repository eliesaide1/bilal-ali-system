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

Write-Host ''
Write-Host "Published to $Output"
Write-Host '1. Run Database\createDatabase.sql on the SQL Server (once).'
Write-Host '2. Check the connection string in Api\appsettings.json.'
Write-Host '3. Start SalonSystem.exe.'
