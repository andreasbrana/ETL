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

# Certificato temporaneo limitato alla VM effimera. L'ETL verifica catena e nome.
$istanza = Get-ItemPropertyValue 'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL' -Name SEPITEST
$rete = "HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\$istanza\MSSQLServer\SuperSocketNetLib"
$servizio = Get-CimInstance Win32_Service -Filter 'Name="MSSQL$SEPITEST"'
$fqdn = [Net.Dns]::GetHostEntry($env:COMPUTERNAME).HostName
$nomi = @($fqdn, $env:COMPUTERNAME, 'localhost') | Select-Object -Unique
$opzioni = @{
    Type = 'SSLServerAuthentication'
    DnsName = $nomi
    CertStoreLocation = 'Cert:\LocalMachine\My'
    Provider = 'Microsoft RSA SChannel Cryptographic Provider'
    KeySpec = 'KeyExchange'
    KeyLength = 2048
    KeyExportPolicy = 'NonExportable'
    KeyAlgorithm = 'RSA'
    HashAlgorithm = 'SHA256'
    NotAfter = (Get-Date).AddDays(1)
}
$certificato = New-SelfSignedCertificate @opzioni
$chiave = Join-Path "$env:ProgramData\Microsoft\Crypto\RSA\MachineKeys" $certificato.PrivateKey.CspKeyContainerInfo.UniqueKeyContainerName
$acl = Get-Acl -LiteralPath $chiave
$acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new(
    $servizio.StartName, 'Read', 'Allow'))
Set-Acl -LiteralPath $chiave -AclObject $acl
$pubblico = Join-Path $env:RUNNER_TEMP 'SEPITEST.cer'
Export-Certificate -Cert $certificato -FilePath $pubblico | Out-Null
Import-Certificate -FilePath $pubblico -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
Set-ItemProperty -Path $rete -Name Certificate -Value $certificato.Thumbprint.ToLowerInvariant()
Write-Host "Certificato TLS per $fqdn, account del servizio $($servizio.StartName)"
Stop-Service -Name 'MSSQL$SEPITEST' -Force
(Get-Service -Name 'MSSQL$SEPITEST').WaitForStatus('Stopped', [TimeSpan]::FromMinutes(1))
try {
    Start-Service -Name 'MSSQL$SEPITEST'
    (Get-Service -Name 'MSSQL$SEPITEST').WaitForStatus('Running', [TimeSpan]::FromMinutes(2))
}
catch {
    $log = "$env:ProgramFiles\Microsoft SQL Server\$istanza\MSSQL\Log\ERRORLOG"
    if (Test-Path $log) {
        Select-String -Path $log -Pattern 'certificate|failed|error:|TDSSNI' |
            Select-Object -Last 15 | ForEach-Object { Write-Host $_.Line }
    }
    throw
}
