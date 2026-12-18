# Solo su una VM Windows effimera di GitHub Actions.
$ErrorActionPreference = 'Stop'
if ($env:TIPO_RUNNER -ne 'github-hosted' -or $env:RUNNER_OS -ne 'Windows') {
    throw 'Installazione riservata al runner Windows ospitato da GitHub.'
}
if (Get-Service -Name 'MSSQL$SEPITEST' -ErrorAction SilentlyContinue) {
    throw 'Istanza SEPITEST già presente.'
}

$pacchetto = Join-Path $env:RUNNER_TEMP 'SQLEXPR_x64_ENU.exe'
$cartella = Join-Path $env:RUNNER_TEMP 'Sql2022Express'
$uri = 'https://download.microsoft.com/download/3/8/d/38de7036-2433-4207-8eae-06e247e17b25/SQLEXPR_x64_ENU.exe'
Invoke-WebRequest -Uri $uri -OutFile $pacchetto -MaximumRetryCount 2
if ((Get-FileHash $pacchetto -Algorithm SHA256).Hash -ne '2e61c8bbde6021f9026c54ad9db4bbb1227e68761d4c00a6a50a2c70fe7afe05') {
    throw 'SHA-256 del pacchetto SQL Server Express inatteso.'
}

$estrazione = Start-Process $pacchetto -ArgumentList "/Q /X:`"$cartella`"" -Wait -PassThru
if ($estrazione.ExitCode -ne 0) { throw "Estrazione fallita ($($estrazione.ExitCode))." }

# Autenticazione mista per il login SQL temporaneo dell'ETL. Solo memoria condivisa.
$passwordSa = 'Aa1!' + [guid]::NewGuid().ToString('N')
Write-Host "::add-mask::$passwordSa"
$parametri = @(
    '/Q', '/ACTION=Install', '/FEATURES=SQLEngine', '/INSTANCENAME=SEPITEST',
    '/IACCEPTSQLSERVERLICENSETERMS', '/UPDATEENABLED=False', '/SQLSVCSTARTUPTYPE=Automatic',
    '/ADDCURRENTUSERASSQLADMIN=True', '/SECURITYMODE=SQL', "/SAPWD=$passwordSa",
    '/TCPENABLED=0', '/NPENABLED=0', '/BROWSERSVCSTARTUPTYPE=Disabled'
)
$setup = Start-Process (Join-Path $cartella 'setup.exe') -ArgumentList $parametri -Wait -PassThru
if ($setup.ExitCode -notin 0, 3010) {
    $riepilogo = "$env:ProgramFiles\Microsoft SQL Server\160\Setup Bootstrap\Log\Summary.txt"
    if (Test-Path $riepilogo) {
        Select-String -Path $riepilogo -Pattern '^\s*(Final result|Exit message|Error description|Exception message):' |
            ForEach-Object { Write-Host $_.Line }
    }
    throw "Installazione SQL Server fallita ($($setup.ExitCode))."
}
(Get-Service -Name 'MSSQL$SEPITEST').WaitForStatus('Running', [TimeSpan]::FromMinutes(2))
