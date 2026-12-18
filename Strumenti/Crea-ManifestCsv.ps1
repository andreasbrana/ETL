# Eseguire esclusivamente all'origine, dopo l'esportazione definitiva e prima del trasferimento.
# RecordAttesi deve provenire dall'estrazione sul gestionale, indipendentemente dal CSV.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Csv,
    [Parameter(Mandatory)][ValidatePattern('^[0-9]{8}$')][string]$Lotto,
    [Parameter(Mandatory)][ValidateRange(1, 2147483647)][int]$RecordAttesi
)

$ErrorActionPreference = 'Stop'
$cultura = [Globalization.CultureInfo]::InvariantCulture
$data = [datetime]::MinValue
if (-not [datetime]::TryParseExact($Lotto, 'yyyyMMdd', $cultura, [Globalization.DateTimeStyles]::None, [ref]$data) -or
    -not [IO.Path]::GetFileName($Csv).Contains($Lotto)) {
    throw 'Lotto non valido o assente dal nome del CSV.'
}

$percorso = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Csv)
$destinazione = $percorso + '.manifest'
$temporaneo = $destinazione + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
$flusso = $null
$sha = $null
try {
    $flusso = [IO.File]::OpenRead($percorso)
    if ($flusso.Length -eq 0) { throw 'CSV vuoto.' }
    $sha = [Security.Cryptography.SHA256]::Create()
    $impronta = [BitConverter]::ToString($sha.ComputeHash($flusso)).Replace('-', '')
    $riga = 'SEPI1;' + $Lotto + ';' + $flusso.Length.ToString($cultura) + ';' + $RecordAttesi.ToString($cultura) + ';' + $impronta
    [IO.File]::WriteAllText($temporaneo, $riga + [Environment]::NewLine, [Text.Encoding]::ASCII)
    # La rinomina nella stessa cartella non sovrascrive un manifest esistente.
    [IO.File]::Move($temporaneo, $destinazione)
}
catch {
    throw 'Manifest non creato. Verificare il CSV, i permessi e la presenza di un manifest precedente.'
}
finally {
    if ($null -ne $sha) { $sha.Dispose() }
    if ($null -ne $flusso) { $flusso.Dispose() }
    [IO.File]::Delete($temporaneo)
}
