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

-- Controlla l'esistenza delle tabelle 'tari_utenti_sepi.UTENTI' e 'tari_utenti_sepi.UTENTI_AGGIORNAMENTI' nel database corrente interrogando i metadati di sistema.
-- Se OBJECT_ID restituisce NULL per almeno una delle due tabelle (filtrate per tipo 'U' = User Table), lo script viene bloccato prima di aprire qualsiasi transazione.
IF OBJECT_ID(N'tari_utenti_sepi.UTENTI', N'U') IS NULL
   OR OBJECT_ID(N'tari_utenti_sepi.UTENTI_AGGIORNAMENTI', N'U') IS NULL
    THROW 51000, N'Una o entrambe le tabelle [tari_utenti_sepi].[UTENTI] e [tari_utenti_sepi].[UTENTI_AGGIORNAMENTI] non esistono nel database corrente.', 1;


-- ============================================================================
-- 2. CREAZIONE DELLE STRUTTURE DATI IN TRANSAZIONE ATOMICA
-- ============================================================================

-- Avvia il blocco di gestione delle eccezioni per intercettare eventuali errori durante la creazione degli oggetti.
BEGIN TRY

    -- Avvia una transazione esplicita: se anche una sola istruzione DDL fallisce, tutte le modifiche precedenti vengono annullate.
    BEGIN TRANSACTION;

    -- P0.06. Il solo modulo di preparazione opera come proprietario dello schema.
    -- Il testo del modulo è fisso. Non riceve nomi di oggetti o istruzioni dal chiamante.
    EXEC sys.sp_executesql N'
        CREATE OR ALTER PROCEDURE tari_utenti_sepi.PreparaCaricamento
        WITH EXECUTE AS OWNER
        AS
        BEGIN
            SET NOCOUNT ON;
            IF XACT_STATE() <> 1
                THROW 51003, N''Transazione di caricamento mancante.'', 1;

            DECLARE @risorsa nvarchar(255) = CONCAT(N''ETL.TariUtentiSepi:UTENTI:'',
                OBJECT_ID(N''tari_utenti_sepi.UTENTI'', N''U''));
            IF ISNULL(APPLOCK_MODE(N''public'', @risorsa, N''Transaction''), N'''') <> N''Exclusive''
                THROW 51004, N''Blocco esclusivo di caricamento mancante.'', 1;

            DELETE FROM tari_utenti_sepi.UTENTI WITH (TABLOCKX);
            DBCC CHECKIDENT (N''tari_utenti_sepi.UTENTI'', RESEED, 0) WITH NO_INFOMSGS;
        END;';

    -- Il DBA assegna separatamente gli utenti. Nessun login o segreto nello script.
    IF DATABASE_PRINCIPAL_ID(N'etl_tari_caricamento') IS NULL
        CREATE ROLE etl_tari_caricamento AUTHORIZATION dbo;
    IF NOT EXISTS (SELECT 1 FROM sys.database_principals
        WHERE name = N'etl_tari_caricamento' AND type = 'R' AND is_fixed_role = 0)
        THROW 51005, N'Nome del ruolo ETL già in uso.', 1;

    GRANT SELECT, INSERT ON OBJECT::tari_utenti_sepi.UTENTI TO etl_tari_caricamento;
    GRANT SELECT, INSERT ON OBJECT::tari_utenti_sepi.UTENTI_AGGIORNAMENTI TO etl_tari_caricamento;
    GRANT EXECUTE ON OBJECT::tari_utenti_sepi.PreparaCaricamento TO etl_tari_caricamento;

    -- Conferma definitivamente tutte le operazioni eseguite nella transazione
    COMMIT TRANSACTION;

    -- Restituisce un messaggio informativo nei log di esecuzione del client
    PRINT N'Procedura e ruolo di caricamento predisposti.';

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
