IF TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) < 16 OR TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) IS NULL
    THROW 51000, N'Richiesto SQL Server 2022 (16.x) o successivo, previa approvazione DBA.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND compatibility_level = 160)
    THROW 51000, N'Compatibility level 160 richiesto. Nessuna modifica automatica.', 1;

IF SCHEMA_ID(N'tari_utenti_sepi') IS NULL
    THROW 51000, N'Lo schema [tari_utenti_sepi] non esiste nel database corrente. Crearlo prima di eseguire lo script.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE tari_utenti_sepi.UTENTI (
      id int IDENTITY(1, 1) NOT NULL,
      codice_soggetto nvarchar(8) COLLATE Latin1_General_100_CS_AS_WS NULL,
      cognome_denominazione nvarchar(128) COLLATE Latin1_General_100_CS_AS_WS NULL,
      nome nvarchar(64) COLLATE Latin1_General_100_CS_AS_WS NULL,
      codice_fiscale nvarchar(32) COLLATE Latin1_General_100_CS_AS_WS NULL,
      partita_iva nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      indirizzo_residenza nvarchar(128) COLLATE Latin1_General_CI_AS NULL,
      comune_residenza nvarchar(64) COLLATE Latin1_General_CI_AS NULL,
      cap_residenza nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      provincia_residenza nvarchar(4) COLLATE Latin1_General_CI_AS NULL,
      ui nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      specie nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      denominazione_via nvarchar(64) COLLATE Latin1_General_CI_AS NULL,
      civico nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      bis nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      cap_ui nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      domestica_non_domestica nvarchar(4) COLLATE Latin1_General_CI_AS NULL,
      data_inizio_occupazione nvarchar(16) COLLATE Latin1_General_CI_AS NULL,
      data_fine_occupazione nvarchar(10) COLLATE Latin1_General_CI_AS NULL,
      codice_tessera nvarchar(32) COLLATE Latin1_General_CI_AS NULL,
      tessera_piattaforma nvarchar(32) COLLATE Latin1_General_CI_AS NULL,
      codice_via nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      categoria nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      sub_categoria nvarchar(8) COLLATE Latin1_General_CI_AS NULL,
      descrizione_categoria nvarchar(64) COLLATE Latin1_General_CI_AS NULL,
      pap bit NULL,
      CONSTRAINT pk_UTENTI PRIMARY KEY CLUSTERED (id)
        WITH (
          PAD_INDEX = OFF, IGNORE_DUP_KEY = OFF, STATISTICS_NORECOMPUTE = OFF,
          ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON)
    ) ON [PRIMARY];

    CREATE NONCLUSTERED INDEX ix_UTENTI_Codice_Fiscale ON tari_utenti_sepi.UTENTI
      (codice_fiscale)
    WITH (
      PAD_INDEX = OFF,
      DROP_EXISTING = OFF,
      STATISTICS_NORECOMPUTE = OFF,
      SORT_IN_TEMPDB = OFF,
      ONLINE = OFF,
      ALLOW_ROW_LOCKS = ON,
      ALLOW_PAGE_LOCKS = ON)
    ON [PRIMARY];
    
    COMMIT TRANSACTION;
    PRINT N'Tabelle create con successo.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
