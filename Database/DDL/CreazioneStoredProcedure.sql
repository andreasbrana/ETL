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

    -- Esegue la stored procedure

    -- Conferma definitivamente tutte le operazioni eseguite nella transazione
    COMMIT TRANSACTION;

    -- Restituisce un messaggio informativo nei log di esecuzione del client
    PRINT N'Stored procedure create con successo.';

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
