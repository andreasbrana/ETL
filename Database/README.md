# Database – ETL TARI Utenti SEPi

## 1. Introduzione

Questa cartella contiene gli script SQL che predispongono il database per **ETL.TariUtentiSepi**, l'applicativo dedicato all'acquisizione e all'aggiornamento dei dati delle utenze della Tassa sui Rifiuti (TARI) del Comune di Pisa gestite da SEPi.

Lo schema dedicato `tari_utenti_sepi` separa gli oggetti applicativi dalle altre strutture presenti nello stesso database.

## 2. Requisiti di sistema

| Requisito | Specifica |
|---|---|
| DBMS | Microsoft SQL Server |
| Versione minima | SQL Server 2022 (16.x) |
| Livello di compatibilità | 160 |
| Linguaggio | Transact-SQL (T-SQL) |
| Schema | `tari_utenti_sepi` |
| Proprietario dello schema | `dbo` |
| Filegroup di destinazione | `PRIMARY` |

Per le versioni successive di SQL Server è prevista l'approvazione del DBA. Gli script richiedono il livello di compatibilità esattamente pari a 160 anche sulle versioni successive. Se i requisiti di versione o compatibilità non sono soddisfatti, l'esecuzione si interrompe senza modificare la configurazione del database o dell'istanza.

## 3. Organizzazione della cartella

```text
Database/
├── DDL/
│   ├── CreazioneSchema.sql
│   ├── CreazioneTabelle.sql
│   └── CreazioneStoredProcedure.sql
└── README.md
```

La cartella `DDL` (Data Definition Language) contiene gli script per la definizione degli oggetti del database.

| File | Descrizione |
|---|---|
| [CreazioneSchema.sql](DDL/CreazioneSchema.sql) | Crea lo schema applicativo e la relativa proprietà estesa. |
| [CreazioneTabelle.sql](DDL/CreazioneTabelle.sql) | Crea tabelle, chiavi primarie, indici, vincoli e proprietà estese. |
| [CreazioneStoredProcedure.sql](DDL/CreazioneStoredProcedure.sql) | Verifica i prerequisiti per le stored procedure, ancora in fase di sviluppo. |

## 4. Modello dei dati

### 4.1 UTENTI

La tabella `[tari_utenti_sepi].[UTENTI]` raccoglie i dati delle utenze TARI acquisiti dal gestionale SEPi.

Le informazioni comprendono:

- Identificativi, dati anagrafici e fiscali dei contribuenti.
- Indirizzi di residenza o sede legale.
- Identificativi, indirizzi e riferimenti catastali delle unità immobiliari.
- Tipologia e classificazione tariffaria delle utenze.
- Date di inizio e fine occupazione.
- Identificativi delle tessere per il conferimento dei rifiuti.
- Numero dei componenti familiari (NCF) e fonte dell'aggiornamento.
- Superficie imponibile e indicazione del servizio di raccolta Porta a Porta (PaP).

| Proprietà | Valore |
|---|---|
| Numero di colonne | 32 |
| Chiave primaria clustered | `pk_UTENTI` su `id` |
| Generazione identificativo | `int IDENTITY(1,1)` |
| Indice secondario | `ix_UTENTI_Codice_Fiscale` su `codice_fiscale` |
| Tipo di indice secondario | Nonclustered, non univoco |

La chiave `id` identifica il record nel database. Per identificare le utenze nel gestionale SEPi occorre fare riferimento ai dati della sorgente.

Le date di occupazione, la superficie e il numero dei componenti familiari sono memorizzati come testo. Prima di ordinare cronologicamente le date o aggregare i valori numerici, verificare il formato del CSV e convertire i campi nel tipo appropriato.

### 4.2 UTENTI_AGGIORNAMENTI

La tabella `[tari_utenti_sepi].[UTENTI_AGGIORNAMENTI]` registra i lotti di aggiornamento elaborati dal processo ETL.

| Colonna | Tipo | Ammette NULL | Descrizione |
|---|---|---|---|
| `aggiornamento` | `char(8)` | No | Identificativo univoco del lotto. |
| `cardinalita` | `int` | Sì | Numero di record elaborati o caricati. |
| `data_ora` | `datetime2(7)` | No | Data e ora di registrazione del lotto. |

La chiave primaria clustered `pk_UTENTI_AGGIORNAMENTI` impedisce di registrare due lotti con lo stesso valore di `aggiornamento`. Il formato `YYYYMMDD` è un esempio di codifica. La tabella non verifica la validità della data contenuta nel codice.

Il vincolo `df_UTENTI_AGGIORNAMENTI_data_ora` assegna a `data_ora` il valore di `SYSDATETIME()` quando la colonna viene omessa in fase di inserimento.

## 5. Convenzioni di denominazione

| Oggetto | Convenzione | Esempio |
|---|---|---|
| Schema | Minuscolo con separatore `_` | `tari_utenti_sepi` |
| Tabella | Maiuscolo con separatore `_` | `UTENTI_AGGIORNAMENTI` |
| Colonna | Minuscolo con separatore `_` | `codice_fiscale` |
| Chiave primaria | Prefisso `pk_` | `pk_UTENTI` |
| Indice | Prefisso `ix_` | `ix_UTENTI_Codice_Fiscale` |
| Vincolo di default | Prefisso `df_` | `df_UTENTI_AGGIORNAMENTI_data_ora` |

## 6. Collation

Tutte le colonne testuali dello schema `tari_utenti_sepi` usano `Latin1_General_100_CI_AS_SC`. La regola si applica alle 30 colonne `nvarchar` di `UTENTI` e alla chiave `aggiornamento` di tipo `char(8)` di `UTENTI_AGGIORNAMENTI`.

- `CI` ignora le differenze tra maiuscole e minuscole nei confronti, anche per `codice_fiscale`, conservando la grafia originale.
- `AS` distingue le lettere accentate da quelle senza accento.
- `SC` supporta i caratteri Unicode supplementari nelle colonne `nvarchar`.

Lo script di creazione applica la collation alle nuove tabelle. Per le installazioni esistenti serve una migrazione dedicata. Prima di ricreare la chiave primaria, verificare che i codici di aggiornamento restino univoci secondo le nuove regole di confronto.

## 7. Installazione

### 7.1 Prerequisiti

Creare o selezionare il database di destinazione e verificare versione e compatibilità con la query della sezione 8.1. Utilizzare un account autorizzato a creare gli oggetti e a definirne le proprietà estese. Gli script operano sul database corrente e non contengono istruzioni `USE`.

> [!WARNING]
> Il controllo preliminare di `CreazioneSchema.sql` verifica la presenza di `claster_raw`, `claster_core` e `claster_serving` anziché di `tari_utenti_sepi`. Può quindi bloccare un'installazione valida o tentare di ricreare uno schema esistente. Prima dell'installazione verificare lo schema con la query della sezione 8.2 e correggere il controllo nello script.

### 7.2 Ordine di esecuzione

| Ordine | Script | Dipendenze |
|---|---|---|
| 1 | [CreazioneSchema.sql](DDL/CreazioneSchema.sql) | Database di destinazione |
| 2 | [CreazioneTabelle.sql](DDL/CreazioneTabelle.sql) | Schema `tari_utenti_sepi` |
| 3 | [CreazioneStoredProcedure.sql](DDL/CreazioneStoredProcedure.sql) | Tabelle `UTENTI` e `UTENTI_AGGIORNAMENTI` |

Eseguire gli script singolarmente e verificare l'esito di ciascuno prima di passare al successivo. Gli script sono destinati alla prima installazione. Per aggiornare strutture esistenti utilizzare script di migrazione dedicati.

> [!WARNING]
> Il terzo script stampa un messaggio di successo dopo la verifica delle dipendenze, ma al momento non crea alcuna stored procedure.

### 7.3 Impostazioni di sessione

```sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
```

`NOCOUNT ON` disabilita i messaggi sul numero di righe interessate dalle singole istruzioni. `XACT_ABORT ON` imposta l'annullamento dell'intera transazione per gli errori di esecuzione soggetti a questa opzione.

### 7.4 Gestione delle transazioni e degli errori

Ogni script apre una transazione nel blocco `TRY` e la conferma con `COMMIT TRANSACTION`. In caso di errore, il blocco `CATCH` verifica lo stato con `XACT_STATE()`, esegue il rollback se la transazione è ancora aperta e propaga l'errore originale con `THROW`.

L'atomicità riguarda il singolo script. Se la creazione delle tabelle fallisce, lo schema già creato e confermato dallo script precedente rimane nel database.

### 7.5 Codici di errore personalizzati

| Codice | Descrizione |
|---:|---|
| `51000` | Requisiti di sistema o dipendenze applicative non soddisfatti. |
| `51002` | Presenza di oggetti rilevati dai controlli di prima installazione. |

Gli errori nativi di SQL Server mantengono il proprio codice identificativo.

## 8. Verifica dell'installazione

### 8.1 Versione e livello di compatibilità

Verificare il nome del database, la versione principale (almeno 16) e il livello di compatibilità (160).

```sql
SELECT
    SERVERPROPERTY('ProductVersion') AS versione_sql_server,
    SERVERPROPERTY('ProductMajorVersion') AS versione_principale,
    DB_NAME() AS database_corrente,
    compatibility_level AS livello_compatibilita
FROM sys.databases
WHERE database_id = DB_ID();
```

### 8.2 Schema

Dopo la creazione è attesa una riga con proprietario `dbo`.

```sql
SELECT s.name AS nome_schema, USER_NAME(s.principal_id) AS proprietario
FROM sys.schemas AS s
WHERE s.name = N'tari_utenti_sepi';
```

### 8.3 Tabelle

Verificare la presenza di `UTENTI` e `UTENTI_AGGIORNAMENTI`.

```sql
SELECT s.name AS nome_schema, t.name AS nome_tabella, t.create_date AS data_creazione
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON t.schema_id = s.schema_id
WHERE s.name = N'tari_utenti_sepi'
ORDER BY t.name;
```

### 8.4 Indici

Sono attesi due indici per le chiavi primarie e un indice non univoco sul codice fiscale.

```sql
SELECT
    t.name AS nome_tabella,
    i.name AS nome_indice,
    i.type_desc AS tipo_indice,
    i.is_primary_key AS chiave_primaria,
    i.is_unique AS univoco
FROM sys.indexes AS i
INNER JOIN sys.tables AS t ON i.object_id = t.object_id
INNER JOIN sys.schemas AS s ON t.schema_id = s.schema_id
WHERE s.name = N'tari_utenti_sepi'
    AND i.index_id > 0
ORDER BY t.name, i.index_id;
```

## 9. Documentazione dei metadati

Lo schema e le colonne delle tabelle sono documentati tramite la proprietà estesa `MS_Description`. Le descrizioni sono consultabili in SQL Server Management Studio (SSMS) o dalle viste di catalogo. La query seguente estrae il dizionario dei dati e include anche eventuali colonne prive di descrizione.

```sql
SELECT
    s.name AS nome_schema,
    t.name AS nome_tabella,
    c.column_id AS posizione,
    c.name AS nome_colonna,
    ty.name AS tipo_dato,
    c.is_nullable AS ammette_null,
    CAST(ep.value AS nvarchar(4000)) AS descrizione
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON t.schema_id = s.schema_id
INNER JOIN sys.columns AS c ON t.object_id = c.object_id
INNER JOIN sys.types AS ty ON c.user_type_id = ty.user_type_id
LEFT JOIN sys.extended_properties AS ep
    ON ep.class = 1
    AND ep.major_id = c.object_id
    AND ep.minor_id = c.column_id
    AND ep.name = N'MS_Description'
WHERE s.name = N'tari_utenti_sepi'
ORDER BY t.name, c.column_id;
```

## 10. Sicurezza e protezione dei dati personali

Il database contiene dati personali e identificativi fiscali dei contribuenti. Il trattamento deve rispettare il Regolamento (UE) 2016/679 (GDPR), la normativa applicabile e le disposizioni organizzative dell'Ente.

- Applicare il principio del privilegio minimo e limitare l'accesso ai soggetti autorizzati.
- Separare le autorizzazioni di installazione da quelle di esecuzione del processo ETL.
- Utilizzare dati sintetici o adeguatamente anonimizzati in sviluppo e collaudo.
- Proteggere le copie di sicurezza e i file di interscambio.
- Evitare di registrare dati personali nei log salvo necessità documentate.
- Tenere credenziali, stringhe di connessione riservate e flussi di dati reali fuori dal repository.

## 11. Manutenzione ed evoluzione

Gestire le modifiche successive mediante script di migrazione versionati per rendere gli aggiornamenti tracciabili e riproducibili, preservare i dati e mantenere allineati database e applicativo negli ambienti di sviluppo, collaudo e produzione.

Aggiornare le proprietà estese e la documentazione tecnica insieme alla struttura delle tabelle.

## 12. Licenza

Gli script SQL fanno parte del progetto **ETL.TariUtentiSepi** e sono distribuiti secondo i termini della GNU Affero General Public License, versione 3 o successiva (AGPL-3.0-or-later). Consultare il file [LICENSE](../LICENSE) nella radice del repository.

Copyright © 2026 Comune di Pisa.
