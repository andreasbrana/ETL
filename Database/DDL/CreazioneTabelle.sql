IF TRY_CONVERT(INT, SERVERPROPERTY('ProductMajorVersion')) < 16
	OR TRY_CONVERT(INT, SERVERPROPERTY('ProductMajorVersion')) IS NULL THROW 51000
	,N'Richiesto SQL Server 2022 (16.x) o successivo, previa approvazione DBA.'
	,1;
	IF NOT EXISTS (
			SELECT 1
			FROM sys.databases
			WHERE database_id = DB_ID()
				AND compatibility_level = 160
			) THROW 51000
		,N'Compatibility level 160 richiesto. Nessuna modifica automatica.'
		,1;
		IF SCHEMA_ID(N'tari_utenti_sepi') IS NULL THROW 51000
			,N'Lo schema [tari_utenti_sepi] non esiste nel database corrente. Crearlo prima di eseguire lo script.'
			,1;
		BEGIN TRY
			BEGIN TRANSACTION;

			CREATE TABLE tari_utenti_sepi.UTENTI (
				id INT IDENTITY(1, 1) NOT NULL
				,codice_soggetto NVARCHAR(8) COLLATE Latin1_General_100_CS_AS_WS NULL
				,cognome_denominazione NVARCHAR(128) COLLATE Latin1_General_100_CS_AS_WS NULL
				,nome NVARCHAR(64) COLLATE Latin1_General_100_CS_AS_WS NULL
				,codice_fiscale NVARCHAR(32) COLLATE Latin1_General_100_CS_AS_WS NULL
				,partita_iva NVARCHAR(16) COLLATE Latin1_General_CI_AS NULL
				,indirizzo_residenza NVARCHAR(128) COLLATE Latin1_General_CI_AS NULL
				,comune_residenza NVARCHAR(64) COLLATE Latin1_General_CI_AS NULL
				,cap_residenza NVARCHAR(16) COLLATE Latin1_General_CI_AS NULL
				,provincia_residenza NVARCHAR(4) COLLATE Latin1_General_CI_AS NULL
				,ui NVARCHAR(16) COLLATE Latin1_General_CI_AS NULL
				,specie NVARCHAR(16) COLLATE Latin1_General_CI_AS NULL
				,denominazione_via NVARCHAR(64) COLLATE Latin1_General_CI_AS NULL
				,civico NVARCHAR(8) COLLATE Latin1_General_CI_AS NULL
				,bis NVARCHAR(16) COLLATE Latin1_General_CI_AS NULL
				,cap_ui NVARCHAR(16) COLLATE Latin1_General_CI_AS NULL
				,domestica_non_domestica NVARCHAR(4) COLLATE Latin1_General_CI_AS NULL
				,data_inizio_occupazione NVARCHAR(16) COLLATE Latin1_General_CI_AS NULL
				,data_fine_occupazione NVARCHAR(10) COLLATE Latin1_General_CI_AS NULL
				,codice_tessera NVARCHAR(32) COLLATE Latin1_General_CI_AS NULL
				,tessera_piattaforma NVARCHAR(32) COLLATE Latin1_General_CI_AS NULL
				,codice_via NVARCHAR(8) COLLATE Latin1_General_CI_AS NULL
				,categoria NVARCHAR(8) COLLATE Latin1_General_CI_AS NULL
				,sub_categoria NVARCHAR(8) COLLATE Latin1_General_CI_AS NULL
				,descrizione_categoria NVARCHAR(64) COLLATE Latin1_General_CI_AS NULL
				,pap BIT NULL
				,CONSTRAINT pk_UTENTI PRIMARY KEY CLUSTERED (id) WITH (
					PAD_INDEX = OFF
					,IGNORE_DUP_KEY = OFF
					,STATISTICS_NORECOMPUTE = OFF
					,ALLOW_ROW_LOCKS = ON
					,ALLOW_PAGE_LOCKS = ON
					)
				) ON [PRIMARY];

			CREATE NONCLUSTERED INDEX ix_UTENTI_Codice_Fiscale ON tari_utenti_sepi.UTENTI (codice_fiscale)
				WITH (
						PAD_INDEX = OFF
						,DROP_EXISTING = OFF
						,STATISTICS_NORECOMPUTE = OFF
						,SORT_IN_TEMPDB = OFF
						,ONLINE = OFF
						,ALLOW_ROW_LOCKS = ON
						,ALLOW_PAGE_LOCKS = ON
						) ON [PRIMARY];

			COMMIT TRANSACTION;

			PRINT N'Tabelle create con successo.';
		END TRY

BEGIN CATCH
	IF XACT_STATE() <> 0
		ROLLBACK TRANSACTION;

	THROW;
END CATCH;
GO


