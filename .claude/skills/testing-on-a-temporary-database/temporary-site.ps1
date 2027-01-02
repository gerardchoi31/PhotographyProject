#Requires -Version 7.4
<#
Runs the site on a temporary database with made-up data and email turned off.
  start  -Folder <scratch folder>               creates both and prints the address and sign-in details
  query  -Folder <scratch folder> -Sql <text>   runs SQL that can reach only the temporary database
  stop   -Folder <scratch folder>               stops the site, drops the database and deletes its files
#>
param(
    [Parameter(Mandatory, Position = 0)][ValidateSet('start', 'query', 'stop')][string]$Action,
    [Parameter(Mandatory)][string]$Folder,
    [string]$Sql
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$work = Join-Path ([IO.Path]::GetFullPath($Folder)) 'temporary-site'
$stateFile = Join-Path $work 'state.json'

# The only names this script creates, opens or drops. They match the database tests' names.
function Assert-TemporaryName([string]$Name) {
    if ($Name -cnotmatch '\ABadCousinsTests_[0-9a-f]{32}\z') { throw "'$Name' is not a temporary database." }
}

function Invoke-Sql([string]$Database, [string]$Text) {
    $file = Join-Path $work "$([guid]::NewGuid().ToString('N')).sql"
    Set-Content $file $Text -Encoding utf8BOM
    try {
        # -X and -x turn off sqlcmd's own commands and variables, so only SQL runs.
        sqlcmd -S localhost -E -C -b -I -X -x -W -s '|' -d $Database -i $file
        if ($LASTEXITCODE -ne 0) { throw "SQL failed in $Database." }
    }
    finally { Remove-Item $file }
}

function Read-State {
    if (-not (Test-Path $stateFile)) { throw "No temporary site was started in $Folder." }
    $state = Get-Content $stateFile -Raw | ConvertFrom-Json -DateKind String
    Assert-TemporaryName $state.Database
    $state
}

# The same format as ASP.NET Core Identity: version, SHA-512, iterations, salt length, salt, key.
function Get-PasswordHash([string]$Password) {
    $salt = [Security.Cryptography.RandomNumberGenerator]::GetBytes(16)
    $key = [Security.Cryptography.Rfc2898DeriveBytes]::Pbkdf2($Password, $salt, 210000, 'SHA512', 32)
    $numbers = foreach ($number in 2, 210000, 16) {
        $bytes = [BitConverter]::GetBytes([uint32]$number)
        [Array]::Reverse($bytes)
        $bytes
    }
    [Convert]::ToBase64String([byte[]](@(1) + $numbers + $salt + $key))
}

function Stop-Site {
    $state = Read-State
    if ($state.ProcessId) {
        # Windows reuses process IDs, so the start time must match too.
        $process = Get-Process -Id $state.ProcessId -ErrorAction Ignore
        if ($process -and $process.StartTime.Ticks -eq $state.Started) {
            $process.Kill($true)
            $process.WaitForExit()
        }
    }
    Invoke-Sql master @"
IF DB_ID(N'$($state.Database)') IS NOT NULL
BEGIN
    ALTER DATABASE [$($state.Database)] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$($state.Database)];
END
"@
    Remove-Item $work -Recurse -Force
    "Stopped the site and dropped $($state.Database)."
}

function Start-Site {
    if (Test-Path $work) { throw "$work already exists. Run stop first." }
    $schema = (Get-Content "$root/create_tables.sql" -Raw) -replace '\A\s*USE\s+Photography_Project\s*;?\s*\r?\nGO[ \t]*\r?\n', ''
    if ($schema -match '\bUSE\b|Photography_Project|Gec_Practice') {
        throw 'create_tables.sql still has the word USE or names a real database, so it was not run.'
    }

    $database = "BadCousinsTests_$([guid]::NewGuid().ToString('N'))"
    Assert-TemporaryName $database
    New-Item -ItemType Directory $work | Out-Null
    $state = [ordered]@{ Database = $database; ProcessId = 0; Started = 0 }
    $state | ConvertTo-Json | Set-Content $stateFile

    try {
        # Run from a copy, so the site does not lock the files that builds write.
        $output = dotnet publish "$root/src/BadCousins.Web" -c Debug -o "$work/site" --nologo -v quiet 2>&1
        if ($LASTEXITCODE -ne 0) { throw "The site did not build:`n$($output | Out-String)" }

        $password = "Test-$([guid]::NewGuid().ToString('N'))"
        $hash = Get-PasswordHash $password
        Invoke-Sql master "CREATE DATABASE [$database];"
        Invoke-Sql $database $schema
        Invoke-Sql $database @"
SET NOCOUNT ON;
SET XACT_ABORT ON;
-- Used by query: a user without a login cannot open any other database.
CREATE USER tester WITHOUT LOGIN;
ALTER ROLE db_owner ADD MEMBER tester;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @today DATE = SYSDATETIME();
INSERT dbo.Photographers (FirstName, LastName, Email, Phone, Location, PasswordHash, MustChangePassword) VALUES
    (N'Main', N'Brand', N'brand@example.com', NULL, NULL, NULL, 0),
    (N'Temporary', N'Alpha', N'alpha@example.com', N'0000000001', N'Test City', N'$hash', 0),
    (N'Temporary', N'Beta', N'beta@example.com', NULL, NULL, N'$hash', 1);
INSERT dbo.EventType (PhotographerID, Name, Hours) VALUES (2, N'Portrait', 2), (2, N'Wedding', 8);
INSERT dbo.Rates (PhotographerID, EventTypeID, Price) VALUES (2, 1, 1500), (2, 2, 9000);
INSERT dbo.Customers (PhotographerID, FirstName, LastName, Email, Phone, EventType) VALUES
    (2, N'Pending', N'Customer', N'pending@example.com', N'0000000002', N'Portrait'),
    (2, N'Approved', N'Customer', N'approved@example.com', NULL, N'Portrait'),
    (2, N'Cancelled', N'Customer', N'cancelled@example.com', NULL, N'Portrait'),
    (2, N'Past', N'Customer', N'past@example.com', NULL, N'Portrait'),
    (3, N'Other', N'Customer', N'other@example.com', NULL, NULL);
INSERT dbo.Schedules
    (CustomerID, PhotographerID, ScheduleDate, ScheduleTime, ScheduleEndTime, ApprovedAt, CancelledAt, Price) VALUES
    (1, 2, DATEADD(DAY, 7, @today), '14:00', '16:00', NULL, NULL, 1500),
    (2, 2, DATEADD(DAY, 8, @today), '10:00', '12:00', SYSDATETIME(), NULL, 1500),
    (3, 2, DATEADD(DAY, 9, @today), '10:00', '12:00', NULL, SYSDATETIME(), 1500),
    (4, 2, DATEADD(DAY, -7, @today), '10:00', '12:00', SYSDATETIME(), NULL, 1500),
    (5, 3, DATEADD(DAY, 7, @today), '14:00', '16:00', NULL, NULL, NULL);
"@

        $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
        $listener.Start()
        $url = "http://localhost:$($listener.LocalEndpoint.Port)"
        $listener.Stop()

        # Outside Development, neither user secrets nor the real connection string are read. Arguments win over
        # every other setting, so nothing on this computer can turn email on or change the database.
        $arguments = @(
            'dotnet', "`"$work/site/BadCousins.Web.dll`"", '--environment', 'TemporaryTesting', '--urls', $url,
            "`"--ConnectionStrings:PhotographyProject=Server=localhost;Database=$database;Trusted_Connection=True;TrustServerCertificate=True`"",
            '--Email:Host=', '--Email:UserName=', '--Email:Password=', '--Email:FromAddress=')
        # cmd writes the log. Redirecting here instead would let the site hold this script's output open, and a
        # caller reading that output would wait until the site stops.
        $process = Start-Process cmd "/d /s /c `"$arguments > `"$work\site.log`" 2>&1`"" `
            -WorkingDirectory "$work/site" -WindowStyle Hidden -PassThru
        $state.ProcessId = $process.Id
        $state.Started = $process.StartTime.Ticks
        $state | ConvertTo-Json | Set-Content $stateFile

        $homePage = $null
        foreach ($attempt in 1..60) {
            if ($process.HasExited) { break }
            try { $homePage = (Invoke-WebRequest $url -TimeoutSec 5).Content; break } catch { Start-Sleep -Milliseconds 500 }
        }
        # Only the made-up data has this name, so it proves which database the site uses.
        if ($homePage -notmatch 'Temporary\s+Alpha') {
            throw "The site did not start on the temporary database:`n$(Get-Content "$work/site.log" -Tail 30 | Out-String)"
        }
    }
    catch {
        $problem = $_
        Stop-Site | Out-Null
        throw $problem
    }

    @"
Address:   $url
Database:  $database
Sign in:   alpha@example.com, or beta@example.com who must change the password first
Password:  $password
Log:       $work/site.log
"@
}

switch ($Action) {
    'start' { Start-Site }
    'stop' { Stop-Site }
    'query' {
        if (-not $Sql) { throw 'Give the SQL to run with -Sql.' }
        Invoke-Sql (Read-State).Database "EXECUTE AS USER = 'tester' WITH NO REVERT;`nGO`n$Sql"
    }
}
