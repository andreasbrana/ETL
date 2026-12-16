-- ============================================================================
-- 1. CONTROLLI PRELIMINARI E PREREQUISITI DI SISTEMA
-- ============================================================================

-- Verifica che la versione principale (Major Version) dell'istanza SQL Server sia almeno la 16 (SQL Server 2022).
-- TRY_CONVERT evita errori se SERVERPROPERTY restituisce un tipo inatteso; se inferiore a 16 o NULL, interrompe l'esecuzione con errore personalizzato 51000.
IF TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) < 16 OR TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) IS NULL
    THROW 51000, N'Richiesto SQL Server 2022 (16.x) o successivo, previa approvazione DBA.', 1;

-- Verifica che il database corrente abbia il livello di compatibilità impostato esattamente a 160 (SQL Server 2022).
-- Impedisce l'esecuzione su database migrati ma lasciati in modalità compatibilità precedente, senza alterare configurazioni in automatico.
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND compatibility_level = 160)
    THROW 51000, N'Compatibility level 160 richiesto. Nessuna modifica automatica.', 1;

-- Controlla l'esistenza dello schema 'tari_utenti_sepi' nel database corrente interrogando i metadati di sistema.
-- Se SCHEMA_ID restituisce NULL, lo schema non esiste e lo script viene bloccato prima di aprire qualsiasi transazione.
IF SCHEMA_ID(N'tari_utenti_sepi') IS NULL
    THROW 51000, N'Lo schema [tari_utenti_sepi] non esiste nel database corrente. Crearlo prima di eseguire lo script.', 1;


-- ============================================================================
-- 2. CREAZIONE DELLE STRUTTURE DATI IN TRANSAZIONE ATOMICA
-- ============================================================================

-- Avvia il blocco di gestione delle eccezioni per intercettare eventuali errori durante la creazione degli oggetti.
BEGIN TRY

    -- Avvia una transazione esplicita: se anche una sola istruzione DDL fallisce, tutte le modifiche precedenti vengono annullate.
    BEGIN TRANSACTION;

    -- ------------------------------------------------------------------------
    -- Tabella principale dell'anagrafe utenti TARI importata da SEPi
    -- ------------------------------------------------------------------------
    CREATE TABLE tari_utenti_sepi.UTENTI (
      -- Chiave primaria surrogata auto-incrementale (parte da 1, incrementa di 1)
      id int IDENTITY(1, 1) NOT NULL,

      -- Identificativo univoco del contribuente nel gestionale SEPi; collation CS_AS_WS (Case-Sensitive, Accent-Sensitive, Width-Sensitive)
      codice_soggetto nvarchar(8) COLLATE Latin1_General_100_CS_AS_WS NULL,

      -- Cognome (persona fisica) o ragione sociale (persona giuridica), sensibilizzato su maiuscole/minuscole
      cognome_denominazione nvarchar(128) COLLATE Latin1_General_100_CS_AS_WS NULL,

      -- Nome di battesimo (valorizzato per persone fisiche), sensibilizzato su maiuscole/minuscole
      nome nvarchar(64) COLLATE Latin1_General_100_CS_AS_WS NULL,

      -- Codice fiscale del soggetto; collation CS_AS_WS per confronti esatti senza ambiguità
      codice_fiscale nvarchar(32) COLLATE Latin1_General_100_CS_AS_WS NULL,

      -- Partita IVA (per utenze non domestiche); collation CI_AS (Case-Insensitive, Accent-Sensitive)
      partita_iva nvarchar(16) COLLATE Latin1_General_CI_AS NULL,

      -- Dati anagrafici relativi alla residenza o sede legale del contribuente
      indirizzo_residenza nvarchar(128) COLLATE Latin1_General_CI_AS NULL,
      comune_residenza nvarchar(64) COLLATE Latin1_General_CI_AS NULL,
      cap_residenza nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      provincia_residenza nvarchar(4) COLLATE Latin1_General_CI_AS NULL,

      -- Identificativo dell'Unità Immobiliare (UI) soggetta a tributo TARI
      ui nvarchar(16) COLLATE Latin1_General_CI_AS NULL,

      -- Componenti normalizzate dell'indirizzo dell'utenza (es. specie = 'VIA', denominazione = 'ROMA', civico = '10', bis = 'A')
      specie nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      denominazione_via nvarchar(64) COLLATE Latin1_General_CI_AS NULL,
      civico nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      bis nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      cap_ui nvarchar(16) COLLATE Latin1_General_CI_AS NULL,

      -- Tipologia di utenza TARI (es. 'D' = Domestica, 'ND' = Non Domestica)
      domestica_non_domestica nvarchar(4) COLLATE Latin1_General_CI_AS NULL,

      -- Date di inizio e fine occupazione dell'immobile (memorizzate come testo grezzo proveniente dal tracciato CSV)
      data_inizio_occupazione nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      data_fine_occupazione nvarchar(10) COLLATE Latin1_General_CI_AS NULL,

      -- Codici identificativi delle tessere/badge per il conferimento ai cassonetti stradali o centri di raccolta
      codice_tessera nvarchar(32) COLLATE Latin1_General_CI_AS NULL,
      tessera_piattaforma nvarchar(32) COLLATE Latin1_General_CI_AS NULL,

      -- Codice stradario comunale e classificazione merceologica/tariffaria dell'utenza
      codice_via nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      categoria nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      sub_categoria nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      descrizione_categoria nvarchar(64) COLLATE Latin1_General_CI_AS NULL,

      -- Estremi catastali dell'immobile (foglio, particella/numero, subalterno)
      foglio nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      numero nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      subalterno nvarchar(8) COLLATE Latin1_General_CI_AS NULL,

      -- Numero Componenti Familiari (NCF) del nucleo e relativa fonte di aggiornamento del dato
      ncf nvarchar(4) COLLATE Latin1_General_CI_AS NULL,
      fonte_aggiornamento_ncf nvarchar(32) COLLATE Latin1_General_CI_AS NULL,

      -- Superficie imponibile dell'unità immobiliare espressa in metri quadri (memorizzata come testo dal CSV)
      superficie nvarchar(16) COLLATE Latin1_General_CI_AS NULL,        

      -- Flag booleano (0/1) che indica se l'utenza è servita dalla raccolta Porta a Porta (PaP)
      pap bit NULL,

      -- Definizione della chiave primaria clusterizzata sulla colonna 'id' (ordina fisicamente i dati su disco)
      CONSTRAINT pk_UTENTI PRIMARY KEY CLUSTERED (id)
        WITH (
          PAD_INDEX = OFF,                  -- Non lascia spazio vuoto preallocato nei livelli intermedi dell'indice
          IGNORE_DUP_KEY = OFF,             -- Genera errore in caso di tentativo di inserimento di chiavi duplicate
          STATISTICS_NORECOMPUTE = OFF,     -- Abilita l'aggiornamento automatico delle statistiche dell'indice
          ALLOW_ROW_LOCKS = ON,             -- Consente i blocchi a livello di singola riga per alta concorrenza
          ALLOW_PAGE_LOCKS = ON             -- Consente i blocchi a livello di pagina dati
        )
    ) ON [PRIMARY];                         -- Alloca la tabella sul filegroup primario del database

    -- ------------------------------------------------------------------------
    -- Indice secondario per velocizzare le ricerche per Codice Fiscale
    -- ------------------------------------------------------------------------
    CREATE NONCLUSTERED INDEX ix_UTENTI_Codice_Fiscale ON tari_utenti_sepi.UTENTI
      (codice_fiscale)
    WITH (
      PAD_INDEX = OFF,                      -- Nessun padding sui nodi intermedi dell'indice
      DROP_EXISTING = OFF,                  -- Non sovrascrive un indice omonimo esistente (fallisce se già presente)
      STATISTICS_NORECOMPUTE = OFF,         -- Mantiene attivo l'aggiornamento automatico delle statistiche
      SORT_IN_TEMPDB = OFF,                 -- Esegue l'ordinamento durante la creazione nel filegroup di destinazione anziché in tempdb
      ONLINE = OFF,                         -- Acquisisce lock sulla tabella durante la creazione (compatibile con tutte le edizioni SQL)
      ALLOW_ROW_LOCKS = ON,                 -- Abilita lock di riga
      ALLOW_PAGE_LOCKS = ON                 -- Abilita lock di pagina
    )
    ON [PRIMARY];                           -- Memorizza l'indice sul filegroup primario

    -- ------------------------------------------------------------------------
    -- Tabella di log/audit dei caricamenti ETL effettuati
    -- ------------------------------------------------------------------------
    CREATE TABLE tari_utenti_sepi.UTENTI_AGGIORNAMENTI (
      -- Codice identificativo del lotto/flusso di aggiornamento (es. formato YYYYMMDD), usato come chiave primaria
      aggiornamento char(8) COLLATE Latin1_General_100_CS_AS_WS NOT NULL,

      -- Numero totale di record elaborati o caricati in quel singolo aggiornamento
      cardinalita int NULL,

      -- Timestamp ad alta precisione (100ns) dell'esecuzione, valorizzato automaticamente con l'ora di sistema corrente
      data_ora datetime2(7) CONSTRAINT df_UTENTI_AGGIORNAMENTI_data_ora DEFAULT SYSDATETIME() NOT NULL,

      -- Chiave primaria clusterizzata sul codice di aggiornamento
      CONSTRAINT pk_UTENTI_AGGIORNAMENTI PRIMARY KEY CLUSTERED (aggiornamento)
        WITH (
          PAD_INDEX = OFF,
          IGNORE_DUP_KEY = OFF,
          STATISTICS_NORECOMPUTE = OFF,
          ALLOW_ROW_LOCKS = ON,
          ALLOW_PAGE_LOCKS = ON
        )
    ) ON [PRIMARY];

    -- Conferma definitivamente tutte le operazioni DDL eseguite nella transazione
    COMMIT TRANSACTION;

    -- Restituisce un messaggio informativo nei log di esecuzione del client
    PRINT N'Tabelle create con successo.';

-- Chiude il blocco TRY e apre il blocco di gestione degli errori
END TRY
BEGIN CATCH

    -- Verifica se esiste una transazione ancora aperta (XACT_STATE() = 1 attiva, -1 non committabile, 0 nessuna)
    -- In caso affermativo, annulla tutte le modifiche parziali per lasciare il database pulito
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;

    -- Rilancia l'eccezione originale al chiamante mantenendo numero errore, gravità, stato e riga esatta
    THROW;

-- Chiude il blocco di gestione degli errori
END CATCH;
-- Terminatore di batch per i client SQL Server (SSMS, sqlcmd, Azure Data Studio)
GO
