-- Eseguire nel database di destinazione a ETL fermo. Lo storico conserva NULL.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'tari_utenti_sepi.UTENTI_AGGIORNAMENTI', N'U') IS NULL
    THROW 51000, N'Registro UTENTI_AGGIORNAMENTI non disponibile.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'tari_utenti_sepi.UTENTI_AGGIORNAMENTI', N'id_esecuzione') IS NULL
    BEGIN
        ALTER TABLE tari_utenti_sepi.UTENTI_AGGIORNAMENTI ADD id_esecuzione uniqueidentifier NULL;
        EXEC sys.sp_addextendedproperty @name = N'MS_Description',
            @value = N'Identificativo del tentativo di pubblicazione del lotto, assente per lo storico precedente a P0.05-bis',
            @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi',
            @level1type = N'TABLE', @level1name = N'UTENTI_AGGIORNAMENTI',
            @level2type = N'COLUMN', @level2name = N'id_esecuzione';
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'tari_utenti_sepi.UTENTI_AGGIORNAMENTI')
          AND name = N'id_esecuzione' AND user_type_id = TYPE_ID(N'uniqueidentifier')
          AND is_nullable = 1 AND is_computed = 0
    )
        THROW 51001, N'Colonna id_esecuzione incompatibile. Verificare lo schema.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
