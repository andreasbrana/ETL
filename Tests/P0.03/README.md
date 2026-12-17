# Test di regressione P0.03

Programma console di collaudo con sorgenti applicativi collegati, senza pacchetti NuGet aggiuntivi.
Utilizza esclusivamente dati sintetici in memoria, non legge INI operativi e non apre connessioni SQL.

Da Developer Command Prompt di Visual Studio 2022 v17.14, nella radice del repository:

```bat
msbuild Tests\P0.03\VerificaP003.csproj /t:Rebuild /p:Configuration=Release
Tests\P0.03\bin\Release\VerificaP003.exe
```

Il risultato è riportato per ciascun test. L'exit code del programma di test è 0 se tutti i test superano le verifiche, 1 in caso contrario. Non si tratta dell'exit code dell'applicazione ETL (intervento P0.04).

## Verifiche di integrazione ancora da eseguire

In un database SQL Server di collaudo isolato, con dati esclusivamente sintetici:

| Scenario | Risultato atteso |
|---|---|
| CSV privo di dati con UTENTI già popolata | Nessuna cancellazione e nessuna registrazione del lotto |
| Record non conforme dopo uno o più record validi | Nessuna modifica alle due tabelle |
| Soglia configurata e riduzione superiore al limite | Transazione annullata prima del DELETE |
| Soglia configurata e riduzione uguale al limite | Caricamento ammesso, se gli altri controlli riescono |
| Soglia omessa e CSV valido | Controllo percentuale disabilitato; gli altri controlli rimangono obbligatori |
| Primo snapshot con storico e UTENTI entrambi vuoti | Caricamento ammesso con soglia configurata |
| Nessuno storico ma UTENTI popolata, con soglia configurata | Aggiornamento bloccato |
| Ultimo lotto con cardinalità NULL o 0, con soglia configurata | Aggiornamento bloccato |
| Errore nella query di cardinalità, con soglia configurata | Rollback prima del DELETE |

Verificare lo stato di entrambe le tabelle prima e dopo ciascun caso negativo. Non eseguire questi test con le credenziali o i flussi di produzione.
