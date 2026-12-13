# Run on Windows from your local repository. No installer or settings are changed.
$ErrorActionPreference = 'Stop'
$solution = Join-Path $PSScriptRoot 'GoSound.sln'
Start-Process $solution
$documentation = Join-Path $PSScriptRoot 'Documentation'
if (Test-Path $documentation) {
    $doc = Get-ChildItem $documentation -Filter '*.docx' | Select-Object -First 1
    if ($doc) { Start-Process $doc.FullName }
} else { Start-Process 'https://github.com/victordespodski/GoSound/blob/main/docs/Chapter2.md' }
$ssms = Get-Command ssms.exe -ErrorAction SilentlyContinue
if (-not $ssms) {
    $ssms = Get-ChildItem 'C:\Program Files (x86)\Microsoft SQL Server Management Studio*','C:\Program Files\Microsoft SQL Server Management Studio*' -Filter Ssms.exe -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
}
if ($ssms) { $ssmsPath = if ($ssms.Source) { $ssms.Source } else { $ssms.FullName }; Start-Process $ssmsPath -ArgumentList '-S "(localdb)\MSSQLLocalDB" -E -d GoSound' }
else { Write-Host 'SSMS not found. In Visual Studio: View > SQL Server Object Explorer > (localdb)\MSSQLLocalDB > Databases > GoSound.' }
Write-Host 'For a Docker/custom SQL Server connect in SSMS to your actual host and port. Then run Start-GoSound.ps1 to prepare the database and app.'
