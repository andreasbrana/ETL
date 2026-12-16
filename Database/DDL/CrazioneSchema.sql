IF TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) < 16 OR TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) IS NULL
    THROW 51000, N'Richiesto SQL Server 2022 (16.x) o successivo, previa approvazione DBA.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND compatibility_level = 160)
    THROW 51000, N'Compatibility level 160 richiesto. Nessuna modifica automatica.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    IF EXISTS (SELECT 1 FROM sys.schemas WHERE name IN (N'claster_raw',N'claster_core',N'claster_serving'))
      THROW 51002, N'Schema tari_utenti_sepi già presente: installazione iniziale non consentita. Usare verifica o migrazione.', 1;
    EXEC sys.sp_executesql N'CREATE SCHEMA [tari_utenti_sepi] AUTHORIZATION dbo;';
    EXEC sys.sp_addextendedproperty 
        @name = N'MS_Description', 
        @value = N'Schema contenente le tabelle degle utenti TARI gestita da SEPi', 
        @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi';
    COMMIT TRANSACTION;
    PRINT N'Schema creato con successo.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
