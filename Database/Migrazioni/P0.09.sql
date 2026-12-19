-- Eseguire a ETL fermo. Lo script non svuota UTENTI e non modifica il registro dei lotti.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @utenti int = OBJECT_ID(N'tari_utenti_sepi.UTENTI', N'U');
IF @utenti IS NULL
    THROW 51000, N'Tabella UTENTI non disponibile.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Impedisce una scrittura concorrente tra il controllo e le ALTER COLUMN.
    IF EXISTS (SELECT 1 FROM tari_utenti_sepi.UTENTI WITH (TABLOCKX, HOLDLOCK))
        THROW 51006, N'P0.09 richiede UTENTI vuota. Gestire separatamente lo snapshot esistente.', 1;

    -- Sono ammesse la struttura testuale di alpha.4 e quella già aggiornata.
    IF (SELECT COUNT(*) FROM sys.columns
        WHERE object_id = @utenti AND user_type_id = TYPE_ID(N'nvarchar')
          AND is_nullable = 1 AND is_computed = 0 AND (
            (name = N'ncf' AND max_length = 8)
            OR (name = N'superficie' AND max_length = 32)
            OR (name = N'data_inizio_occupazione' AND max_length = 32)
            OR (name = N'data_fine_occupazione' AND max_length = 20)
          )) = 4
    BEGIN
        ALTER TABLE tari_utenti_sepi.UTENTI ALTER COLUMN ncf smallint NULL;
        ALTER TABLE tari_utenti_sepi.UTENTI ALTER COLUMN superficie decimal(10,2) NULL;
        ALTER TABLE tari_utenti_sepi.UTENTI ALTER COLUMN data_inizio_occupazione date NOT NULL;
        ALTER TABLE tari_utenti_sepi.UTENTI ALTER COLUMN data_fine_occupazione date NULL;

        ALTER TABLE tari_utenti_sepi.UTENTI WITH CHECK ADD
            CONSTRAINT ck_UTENTI_ncf CHECK (ncf IS NULL OR ncf > 0),
            CONSTRAINT ck_UTENTI_superficie CHECK (superficie IS NULL OR superficie > 0),
            CONSTRAINT ck_UTENTI_date_occupazione CHECK (
                data_fine_occupazione IS NULL OR data_fine_occupazione >= data_inizio_occupazione
            );

        EXEC sys.sp_updateextendedproperty @name = N'MS_Description',
            @value = N'Numero di componenti familiari (NCF), positivo se presente',
            @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi',
            @level1type = N'TABLE', @level1name = N'UTENTI',
            @level2type = N'COLUMN', @level2name = N'ncf';
        EXEC sys.sp_updateextendedproperty @name = N'MS_Description',
            @value = N'Superficie imponibile TARI in metri quadrati, positiva se presente',
            @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi',
            @level1type = N'TABLE', @level1name = N'UTENTI',
            @level2type = N'COLUMN', @level2name = N'superficie';
        EXEC sys.sp_updateextendedproperty @name = N'MS_Description',
            @value = N'Data di inizio occupazione obbligatoria',
            @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi',
            @level1type = N'TABLE', @level1name = N'UTENTI',
            @level2type = N'COLUMN', @level2name = N'data_inizio_occupazione';
        EXEC sys.sp_updateextendedproperty @name = N'MS_Description',
            @value = N'Data di fine occupazione facoltativa, uguale o successiva alla data di inizio',
            @level0type = N'SCHEMA', @level0name = N'tari_utenti_sepi',
            @level1type = N'TABLE', @level1name = N'UTENTI',
            @level2type = N'COLUMN', @level2name = N'data_fine_occupazione';
    END;

    IF (SELECT COUNT(*) FROM sys.columns
        WHERE object_id = @utenti AND is_computed = 0 AND (
            (name = N'ncf' AND user_type_id = TYPE_ID(N'smallint') AND is_nullable = 1)
            OR (name = N'superficie' AND user_type_id = TYPE_ID(N'decimal')
                AND [precision] = 10 AND [scale] = 2 AND is_nullable = 1)
            OR (name = N'data_inizio_occupazione' AND user_type_id = TYPE_ID(N'date') AND is_nullable = 0)
            OR (name = N'data_fine_occupazione' AND user_type_id = TYPE_ID(N'date') AND is_nullable = 1)
        )) <> 4 OR (SELECT COUNT(*) FROM sys.check_constraints
            WHERE parent_object_id = @utenti AND is_disabled = 0 AND is_not_trusted = 0
              AND name IN (N'ck_UTENTI_ncf', N'ck_UTENTI_superficie', N'ck_UTENTI_date_occupazione')) <> 3
        THROW 51007, N'Tipi o vincoli di UTENTI incompatibili con P0.09.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
