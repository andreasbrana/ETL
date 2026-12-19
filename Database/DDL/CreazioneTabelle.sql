-- Disabilita l'invio al client dei messaggi sul numero di righe interessate da ciascuna istruzione.
SET NOCOUNT ON;

-- Imposta il rollback dell'intera transazione in caso di errore di esecuzione.
SET XACT_ABORT ON;

-- ============================================================================
-- 1. CONTROLLI PRELIMINARI E PREREQUISITI DI SISTEMA
-- ============================================================================

-- Verifica che la versione principale (Major Version) dell'istanza SQL Server sia almeno la 16 (SQL Server 2022).
-- TRY_CONVERT evita errori se SERVERPROPERTY restituisce un tipo inatteso; se inferiore a 16 o NULL, interrompe l'esecuzione con errore personalizzato 51000.
IF TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) < 16 OR TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) IS NULL
    THROW 51000, N'Richiesto SQL Server 2022 (16.x) o successivo, previa approvazione DBA.', 1;

-- Verifica che il database corrente abbia un livello di compatibilità almeno pari a 160 (SQL Server 2022).
-- Impedisce l'esecuzione su database migrati ma lasciati in modalità compatibilità precedente, senza alterare configurazioni in automatico.
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND compatibility_level >= 160)
    THROW 51000, N'Compatibility level almeno pari a 160 richiesto. Nessuna modifica automatica.', 1;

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

    -- Verifica che la tabella 'tari_utenti_sepi.UTENTI' non sia già presente nel database corrente.
    -- In caso affermativo, blocca l'installazione iniziale per evitare sovrascritture o conflitti sulle proprietà estese.
    IF OBJECT_ID(N'tari_utenti_sepi.UTENTI', N'U') IS NOT NULL
        THROW 51002, N'La tabella [tari_utenti_sepi].[UTENTI] esiste già nel database corrente. Installazione iniziale non consentita.', 1;

    -- ------------------------------------------------------------------------
    -- Tabella principale dell'anagrafe utenti TARI importata da SEPi
    -- Le colonne testuali adottano esplicitamente la collation di progetto Latin1_General_100_CI_AS_SC.
    -- ------------------------------------------------------------------------
    CREATE TABLE tari_utenti_sepi.UTENTI (
      -- Chiave primaria surrogata auto-incrementale (parte da 1, incrementa di 1)
      id int IDENTITY(1, 1) NOT NULL,

      -- Identificativo univoco del contribuente nel gestionale SEPi
      codice_soggetto nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Cognome (persona fisica) o ragione sociale (persona giuridica)
      cognome_denominazione nvarchar(128) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Nome di battesimo (valorizzato per persone fisiche)
      nome nvarchar(64) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Codice fiscale del soggetto
      codice_fiscale nvarchar(32) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Partita IVA (per utenze non domestiche)
      partita_iva nvarchar(16) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Dati anagrafici relativi alla residenza o sede legale del contribuente
      indirizzo_residenza nvarchar(128) COLLATE Latin1_General_100_CI_AS_SC NULL,
      comune_residenza nvarchar(64) COLLATE Latin1_General_100_CI_AS_SC NULL,
      cap_residenza nvarchar(16) COLLATE Latin1_General_100_CI_AS_SC NULL,
      provincia_residenza nvarchar(4) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Identificativo dell'Unità Immobiliare (UI) soggetta a tributo TARI
      ui nvarchar(16) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Componenti normalizzate dell'indirizzo dell'utenza (es. specie = 'VIA', denominazione = 'ROMA', civico = '10', bis = 'A')
      specie nvarchar(16) COLLATE Latin1_General_100_CI_AS_SC NULL,
      denominazione_via nvarchar(64) COLLATE Latin1_General_100_CI_AS_SC NULL,
      civico nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,
      bis nvarchar(16) COLLATE Latin1_General_100_CI_AS_SC NULL,
      cap_ui nvarchar(16) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Tipologia di utenza TARI (es. 'D' = Domestica, 'ND' = Non Domestica)
      domestica_non_domestica nvarchar(4) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- L'occupazione può iniziare e terminare nello stesso giorno.
      data_inizio_occupazione date NOT NULL,
      data_fine_occupazione date NULL,

      -- Codici identificativi delle tessere/badge per il conferimento ai cassonetti stradali o centri di raccolta
      codice_tessera nvarchar(32) COLLATE Latin1_General_100_CI_AS_SC NULL,
      tessera_piattaforma nvarchar(32) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Codice stradario comunale e classificazione merceologica/tariffaria dell'utenza
      codice_via nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,
      categoria nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,
      sub_categoria nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,
      descrizione_categoria nvarchar(64) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Estremi catastali dell'immobile (foglio, particella/numero, subalterno)
      foglio nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,
      numero nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,
      subalterno nvarchar(8) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Numero Componenti Familiari (NCF) del nucleo e relativa fonte di aggiornamento del dato
      ncf smallint NULL,
      fonte_aggiornamento_ncf nvarchar(32) COLLATE Latin1_General_100_CI_AS_SC NULL,

      -- Superficie imponibile dell'unità immobiliare in metri quadrati
      superficie decimal(10,2) NULL,

      -- Per NCF e superficie l'ETL converte gli zeri del CSV in NULL prima del caricamento.
      -- I vincoli CHECK rifiutano i valori zero o negativi anche in caso di scrittura diretta.

      -- Il numero di componenti familiari può essere NULL. Se indicato, deve essere almeno 1.
      CONSTRAINT ck_UTENTI_ncf CHECK (ncf IS NULL OR ncf > 0),

      -- La superficie imponibile può essere NULL. Il valore minimo ammesso è 0,01 metri quadrati.
      CONSTRAINT ck_UTENTI_superficie CHECK (superficie IS NULL OR superficie > 0),

      -- La data di fine occupazione può essere NULL. Se presente, deve essere uguale o successiva alla data di inizio.
      CONSTRAINT ck_UTENTI_date_occupazione CHECK (
          data_fine_occupazione IS NULL OR data_fine_occupazione >= data_inizio_occupazione
      ),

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

    -- Verifica che la tabella 'tari_utenti_sepi.UTENTI_AGGIORNAMENTI' non sia già presente nel database corrente.
    -- In caso affermativo, blocca l'esecuzione ed esegue il rollback delle operazioni precedenti nella transazione.
    IF OBJECT_ID(N'tari_utenti_sepi.UTENTI_AGGIORNAMENTI', N'U') IS NOT NULL
        THROW 51002, N'La tabella [tari_utenti_sepi].[UTENTI_AGGIORNAMENTI] esiste già nel database corrente. Installazione iniziale non consentita.', 1;

    -- ------------------------------------------------------------------------
    -- Tabella di log/audit dei caricamenti ETL effettuati
    -- ------------------------------------------------------------------------
    CREATE TABLE tari_utenti_sepi.UTENTI_AGGIORNAMENTI (
      -- Codice identificativo del lotto/flusso di aggiornamento (es. formato YYYYMMDD), usato come chiave primaria
      aggiornamento char(8) COLLATE Latin1_General_100_CI_AS_SC NOT NULL,

      -- Numero totale di record elaborati o caricati in quel singolo aggiornamento
      cardinalita int NULL,

      -- Timestamp ad alta precisione (100ns) dell'esecuzione, valorizzato automaticamente con l'ora di sistema corrente
      data_ora datetime2(7) CONSTRAINT df_UTENTI_AGGIORNAMENTI_data_ora DEFAULT SYSDATETIME() NOT NULL,

      -- Identifica il singolo tentativo di pubblicazione anche se manca la risposta al COMMIT.
      id_esecuzione uniqueidentifier NULL,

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

    -- ------------------------------------------------------------------------
    -- Proprietà estese (metadati documentali) per le colonne di UTENTI
    -- ------------------------------------------------------------------------
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Chiave primaria surrogata auto-incrementale del record utenza', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'id';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice identificativo univoco del contribuente nel gestionale SEPi', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'codice_soggetto';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Cognome (persona fisica) o ragione sociale (persona giuridica) del contribuente', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'cognome_denominazione';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Nome di battesimo del contribuente (valorizzato per persone fisiche)', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'nome';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice fiscale del soggetto intestatario dell''utenza TARI', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'codice_fiscale';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Partita IVA del soggetto (valorizzata per utenze non domestiche)', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'partita_iva';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Indirizzo di residenza o sede legale del contribuente', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'indirizzo_residenza';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Comune di residenza o sede legale del contribuente', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'comune_residenza';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice di Avviamento Postale (CAP) di residenza o sede legale', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'cap_residenza';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Sigla della provincia di residenza o sede legale del contribuente', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'provincia_residenza';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Identificativo dell''Unità Immobiliare (UI) soggetta a tributo TARI', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'ui';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Qualificatore toponomastico dell''indirizzo dell''utenza (es. VIA, PIAZZA, CORSO)', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'specie';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Denominazione della via o area di circolazione dell''unità immobiliare', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'denominazione_via';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Numero civico dell''unità immobiliare', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'civico';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Esponente o suffisso del numero civico dell''unità immobiliare (es. A, B, BIS)', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'bis';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice di Avviamento Postale (CAP) dell''unità immobiliare', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'cap_ui';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Tipologia di utenza TARI (Domestica o Non Domestica)', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'domestica_non_domestica';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Data di inizio occupazione obbligatoria', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'data_inizio_occupazione';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Data di fine occupazione facoltativa, uguale o successiva alla data di inizio', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'data_fine_occupazione';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice identificativo della tessera/badge per il conferimento ai cassonetti stradali', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'codice_tessera';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice identificativo della tessera abilitata per l''accesso ai centri di raccolta/piattaforme ecologiche', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'tessera_piattaforma';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice numerico della via nello stradario comunale', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'codice_via';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice della categoria tariffaria o merceologica TARI', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'categoria';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice della sottocategoria tariffaria o merceologica TARI', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'sub_categoria';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Descrizione testuale della categoria tariffaria assegnata all''utenza', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'descrizione_categoria';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Estremo catastale: numero di foglio di mappa', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'foglio';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Estremo catastale: numero di particella o mappale', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'numero';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Estremo catastale: numero di subalterno dell''unità immobiliare', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'subalterno';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Numero di componenti familiari (NCF), positivo se presente', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'ncf';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Fonte di provenienza dell''ultimo aggiornamento del Numero Componenti Familiari (es. Anagrafe, Dichiarazione)', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'fonte_aggiornamento_ncf';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Superficie imponibile TARI in metri quadrati, positiva se presente', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI', @level2type = N'COLUMN', @level2name = N'superficie';

    -- ------------------------------------------------------------------------
    -- Proprietà estese (metadati documentali) per le colonne di UTENTI_AGGIORNAMENTI
    -- ------------------------------------------------------------------------
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Codice identificativo univoco del lotto o flusso di aggiornamento ETL (es. formato YYYYMMDD)', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI_AGGIORNAMENTI', @level2type = N'COLUMN', @level2name = N'aggiornamento';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Numero totale di record elaborati o caricati nello specifico lotto di aggiornamento', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI_AGGIORNAMENTI', @level2type = N'COLUMN', @level2name = N'cardinalita';
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Data e ora esatta di esecuzione e registrazione del caricamento ETL', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI_AGGIORNAMENTI', @level2type = N'COLUMN', @level2name = N'data_ora';

    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Identificativo del tentativo di pubblicazione del lotto, assente per lo storico precedente a P0.05-bis', @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi', @level1type = N'TABLE', @level1name = N'UTENTI_AGGIORNAMENTI', @level2type = N'COLUMN', @level2name = N'id_esecuzione';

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
