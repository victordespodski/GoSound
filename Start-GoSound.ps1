$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0' }
    $launch = Get-Content (Join-Path $PSScriptRoot 'GoSound.Web/Properties/launchSettings.json') -Raw | ConvertFrom-Json
    $address = [uri]$launch.profiles.GoSound.applicationUrl
    $listeners = @(Get-NetTCPConnection -LocalPort $address.Port -State Listen -ErrorAction SilentlyContinue)
    if ($listeners.Count -gt 0) {
        $owners = ($listeners.OwningProcess | Sort-Object -Unique) -join ', '
        Write-Host "Port $($address.Port) is already in use by process $owners. If GoSound is running, use $address or stop it before starting another instance."
        return
    }
    Write-Host 'Database connection: 1 = installed LocalDB, 2 = custom SQL Server connection'
    $choice = Read-Host 'Choose 1 or 2'
    if ($choice -eq '1') { $connection = 'Server=(localdb)\MSSQLLocalDB;Database=GoSound;Trusted_Connection=True;TrustServerCertificate=True;' }
    elseif ($choice -eq '2') {
        $secure = Read-Host 'Enter your local connection string (hidden input)' -AsSecureString
        $connection = [System.Net.NetworkCredential]::new('', $secure).Password
    } else { throw 'Invalid choice.' }
    $env:ConnectionStrings__DefaultConnection = $connection
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:Demo__Enabled = 'true'
    Write-Host 'Demo mode adds an original three-second tone and creator@example.test only when the demo account is absent.'
    $secureDemo = Read-Host 'Demo password (8+ chars, upper/lowercase, digit, symbol; reused account keeps old password)' -AsSecureString
    $env:Demo__Password = [System.Net.NetworkCredential]::new('', $secureDemo).Password
    dotnet restore GoSound.sln
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed.' }
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Tool restore failed.' }
    dotnet ef database update --project GoSound.Data --startup-project GoSound.Web
    if ($LASTEXITCODE -ne 0) { throw 'Database setup failed. Check whether SQL Server is running and the connection is correct.' }
    dotnet build GoSound.sln
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    Write-Host "Open $address after the app starts. Ctrl+C stops the app."
    Start-Process $address.AbsoluteUri
    dotnet run --project GoSound.Web/GoSound.Web.csproj --no-build --launch-profile GoSound
} finally {
    Remove-Item Env:ConnectionStrings__DefaultConnection,Env:Demo__Enabled,Env:Demo__Password -ErrorAction SilentlyContinue
    Pop-Location
}
