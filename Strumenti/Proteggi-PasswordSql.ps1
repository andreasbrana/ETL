# Eseguire come identità Windows dell'ETL, nella macchina di destinazione.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Percorso,
    [Security.SecureString]$Password
)

$ErrorActionPreference = 'Stop'
if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'La protezione DPAPI richiede Windows.'
}
Add-Type -AssemblyName System.Security
$file = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Percorso)
if ($file.StartsWith('\\') -or [IO.Path]::GetExtension($file) -ne '.dpapi') {
    throw 'Indicare un file locale con estensione .dpapi.'
}

$interattiva = $null -eq $Password
$indirizzo = [IntPtr]::Zero
$byte = $null
try {
    if ($interattiva) { $Password = Read-Host 'Password SQL' -AsSecureString }
    if ($Password.Length -lt 1 -or $Password.Length -gt 128) {
        throw 'La password SQL deve contenere da 1 a 128 caratteri UTF-16.'
    }
    $indirizzo = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Password)
    $byte = [byte[]]::new(2 * $Password.Length)
    [Runtime.InteropServices.Marshal]::Copy($indirizzo, $byte, 0, $byte.Length)
    $cifrata = [Security.Cryptography.ProtectedData]::Protect(
        $byte, $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
}
finally {
    if ($null -ne $byte) { [Array]::Clear($byte, 0, $byte.Length) }
    if ($indirizzo -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($indirizzo) }
    if ($interattiva -and $null -ne $Password) { $Password.Dispose() }
}

# Per la rotazione generare un nuovo file e aggiornare l'INI dopo la verifica.
$destinazione = [IO.File]::Open($file, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
try { $destinazione.Write($cifrata, 0, $cifrata.Length) }
finally { $destinazione.Dispose() }
