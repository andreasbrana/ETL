# P0.04-bis – Collaudo di integrazione automatizzato su SQL Server 2022

**Fase 1 · Prerequisito P0.04 · Estensione P0.05**

Il collaudo esegue il binario Release di `ETL.TariUtentiSepi` con il parser e le transazioni reali. Confronta il codice restituito a Windows, la diagnostica e i dati persistiti. Un test negativo riesce solo se la procedura si ferma per la causa prevista e conserva lo stato delle tabelle.

## Esito iniziale P0.04-bis

[GitHub Actions, esecuzione n. 3](https://github.com/andreasbrana/ETL.TariUtentiSepi/actions/runs/50358993326) ha superato **24 prove su 24** sul [commit `9c5998b`](https://github.com/andreasbrana/ETL.TariUtentiSepi/commit/9c5998b0a016557ffc9c8a6c3230dc5f9d0a9b30) con SQL Server 2022 Express 16.0.1000.6, compatibilità 160. In entrambe le modalità i due errori forzati hanno lasciato invariate le tabelle e il nuovo tentativo è riuscito. Dopo la verifica è stato rimosso l'avvio temporaneo sul push del ramo di sviluppo.

## Avvio e lettura dei risultati

1. In GitHub aprire **Actions → Integration Tests – SQL Server 2022 → Run workflow** e scegliere il ramo da verificare.
2. Avviare il workflow senza fornire parametri, credenziali o file.
3. Consultare **Summary** per gli scenari superati. Il job mostra anche versione del motore, script DDL eseguiti e ultima prova avviata. In caso di errore il collaudo si interrompe e il job fallisce.

Il [workflow](../../.github/workflows/integration-sql2022.yml) è separato dalla compilazione ordinaria. GitHub rende disponibile l'avvio manuale quando il file del workflow è presente sul ramo predefinito.

## Criteri di accettazione

I 12 scenari iniziali e i 10 di P0.05 si eseguono sia con `-a` sia con `-a -p`, su un database nuovo per ciascuna modalità. Sono richiesti **44 esiti conformi**. Ogni processo ha 60 secondi per terminare. Il collaudo controlla l'indicatore di lancio, il messaggio atteso nel log e un unico esito finale coerente per processo in console e nel log.

| Prova | Codice ETL | Riscontro SQL |
|---|---:|---|
| Prima acquisizione | 0 | Quattro utenti e primo lotto con cardinalità 4 |
| Nuovo snapshot al limite di riduzione del 25% | 0 | Tre utenti nuovi, secondo lotto con cardinalità 3 |
| Stesso lotto con contenuto diverso | 0 | Nessuna modifica |
| Cartella senza file | 1 | Nessuna modifica |
| File vuoto | 1 | Nessuna modifica |
| Sola intestazione | 1 | Nessuna modifica |
| Riga errata dopo una valida | 1 | Nessuna acquisizione parziale |
| Riduzione da tre a due utenti | 1 | Soglia superata, nessuna modifica |
| Lettura del registro negata | 1 | Errore SQL 229, nessuna modifica |
| Duplicato con indice univoco di prova | 1 | Fallimento di `SqlBulkCopy` dopo la cancellazione e ripristino dello snapshot |
| Inserimento nel registro negato | 1 | Fallimento dopo la copia e ripristino dello snapshot |
| Nuovo tentativo dello stesso lotto dopo il ripristino dei permessi | 0 | Tre utenti del terzo lotto e una sola registrazione aggiuntiva |

Per il lotto già acquisito e per ogni errore, la suite confronta tutte le colonne delle righe di `UTENTI` e `UTENTI_AGGIORNAMENTI` prima e dopo l'esecuzione, inclusi ID, valori nulli e date. Per le acquisizioni verifica codici soggetto, testo Windows-1252 con accenti e apostrofi, superficie normalizzata, numero di utenti e registrazione del lotto con cardinalità e data.

## P0.05 – Gestione della concorrenza e riconciliazione post-caricamento

Le [prove aggiuntive](ConcorrenzaERiconciliazione.cs) iniziano con tre lotti registrati e tre utenti pubblicati. Ogni anomalia deve produrre la diagnostica prevista e lasciare inalterate entrambe le tabelle.

| Prova | Codice ETL | Riscontro |
|---|---:|---|
| Lotto storico già acquisito | 0 | Nessuna modifica |
| Lotto inedito precedente allo snapshot | 1 | Lo snapshot più recente resta disponibile |
| Blocco esclusivo trattenuto dalla sessione di controllo | 1 | Timeout del blocco prima della cancellazione |
| Riga aggiunta dopo la cancellazione | 1 | Quattro righe SQL contro tre validate, rollback |
| Registrazione ignorata | 1 | Riga del lotto mancante, rollback |
| Cardinalità alterata nel registro | 1 | Valore 99 invece di 3, rollback |
| Riga di `UTENTI` eliminata durante la registrazione | 1 | Due righe SQL contro tre validate, rollback |
| Riprova dopo la rimozione delle anomalie | 0 | Un solo nuovo lotto con tre righe riconciliate |
| Due processi sullo stesso lotto | 0 e 0 | Un solo caricamento, un duplicato e un'unica nuova registrazione |
| Due processi su date diverse | 0 e 1 oppure 0 e 0 | Prevale lo snapshot più recente, con 10.001 righe distribuite in due batch di `SqlBulkCopy` |

Le quattro anomalie di riconciliazione sono provocate da trigger temporanei nel database di prova, con la soglia percentuale disattivata. Il collaudo ripristina la configurazione prima del nuovo tentativo.

Per le due prove concorrenti la sessione amministrativa trattiene il blocco applicativo. Prima di rilasciarlo verifica in `sys.dm_tran_locks` che **due sessioni distinte** attendano il blocco esclusivo della transazione. I processi condividono il file di log. Si controllano entrambi i codici di uscita, i due esiti in console e nel log comune, il contenuto finale e il numero di lotti registrati. Se la data precedente ottiene il blocco per prima, entrambi i caricamenti possono riuscire in ordine cronologico. Nell'ordine inverso il lotto più vecchio deve fallire.

## Isolamento

- Il runner GitHub `windows-2022` installa SQL Server 2022 Express dal pacchetto Microsoft verificato con SHA-256. L'istanza locale `SEPITEST` usa memoria condivisa, con TCP e named pipe disabilitati.
- Il collaudo verifica il motore 16.x e imposta la compatibilità a 160 solo sul database appena creato. Esegue i tre [script DDL del repository](../../Database/DDL/) nell'ordine di installazione.
- Una connessione Windows prepara il database e verifica i risultati. L'ETL usa un login SQL temporaneo dedicato. Il ruolo `db_ddladmin` serve per `DBCC CHECKIDENT` nel solo database di prova.
- Il programma genera CSV sintetici, INI e log in una cartella temporanea. Al termine rimuove i file, il login e il database. Il workflow non pubblica artefatti e GitHub elimina la macchina virtuale.

Restano da verificare separatamente la perdita di connessione durante il commit e il comportamento nell'ambiente operativo con i volumi effettivi.
