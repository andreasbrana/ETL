# Verifica su Windows il formato binario usato da AccessoDatabase e la rotazione senza sovrascrittura.
$ErrorActionPreference = 'Stop'
$file = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N') + '.dpapi')
$script = Join-Path $PSScriptRoot '..\..\Strumenti\Proteggi-PasswordSql.ps1'
$testo = [guid]::NewGuid().ToString('N') + ';=è!'
$password = ConvertTo-SecureString $testo -AsPlainText -Force
$byte = $null
try {
    & $script -Percorso $file -Password $password
    $byte = [Security.Cryptography.ProtectedData]::Unprotect(
        [IO.File]::ReadAllBytes($file), $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
    if ([Text.Encoding]::Unicode.GetString($byte) -cne $testo) { throw 'Formato DPAPI non valido.' }

    $rifiuto = $false
    try { & $script -Percorso $file -Password $password }
    catch [IO.IOException] { $rifiuto = $true }
    if (-not $rifiuto) { throw 'File DPAPI sovrascritto.' }
    Write-Host 'Protezione DPAPI CurrentUser e rifiuto della sovrascrittura verificati.'
}
finally {
    if ($null -ne $byte) { [Array]::Clear($byte, 0, $byte.Length) }
    $password.Dispose()
    [IO.File]::Delete($file)
}
