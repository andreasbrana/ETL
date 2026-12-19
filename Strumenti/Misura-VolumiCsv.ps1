#requires -Version 5.1
# Stima i volumi per P1.01. Non estrae file e non crea manifest.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Archivio,
    [ValidateSet('.csv', '.txt')][string]$Estensione = '.csv',
    [ValidateSet('windows-1252', 'utf-8')][string]$Codifica = 'windows-1252'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$encoding = if ($Codifica -eq 'utf-8') {
    [Text.UTF8Encoding]::new($true, $true)
} else {
    [Text.Encoding]::GetEncoding(1252)
}

$zip = $null
try {
    $percorso = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Archivio)
    $zip = [IO.Compression.ZipFile]::OpenRead($percorso)
    $conteggi = [Collections.Generic.List[long]]::new()
    $massimoByte = 0L
    foreach ($voce in $zip.Entries) {
        if ([IO.Path]::GetExtension($voce.Name) -ne $Estensione -or $voce.Name -like '._*' -or $voce.FullName -like '__MACOSX/*') {
            continue
        }

        $lettore = [IO.StreamReader]::new($voce.Open(), $encoding, $false)
        try {
            if ([string]::IsNullOrWhiteSpace($lettore.ReadLine())) { throw 'Intestazione assente.' }
            # Il tracciato SEPi ha un record per riga fisica. Il parser ignora le righe bianche.
            $righe = 0L
            while ($null -ne ($riga = $lettore.ReadLine())) {
                if (-not [string]::IsNullOrWhiteSpace($riga)) { $righe++ }
            }
            $conteggi.Add($righe)
            $massimoByte = [Math]::Max($massimoByte, $voce.Length)
        }
        finally {
            $lettore.Dispose()
        }
    }
}
catch {
    throw 'Lettura incompleta. Verificare archivio, accesso, codifica e intestazioni. Nessun riepilogo prodotto.'
}
finally {
    if ($null -ne $zip) { $zip.Dispose() }
}

if ($conteggi.Count -eq 0) { throw 'Nessun file con l''estensione selezionata nello ZIP.' }
$statistiche = $conteggi | Measure-Object -Minimum -Average -Maximum
[pscustomobject]@{
    File = $conteggi.Count
    RigheMinime = $statistiche.Minimum
    RigheMedie = [Math]::Round($statistiche.Average, 2)
    RigheMassime = $statistiche.Maximum
    ByteMassimi = $massimoByte
}
