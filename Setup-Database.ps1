$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet restore GoSound.sln
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed.' }
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Tool restore failed.' }
    dotnet ef database update --project GoSound.Data --startup-project GoSound.Web
    if ($LASTEXITCODE -ne 0) { throw 'Database update failed.' }
    Write-Host 'Database ready.'
} finally { Pop-Location }
