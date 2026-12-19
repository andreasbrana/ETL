-- P0.09-bis. Snapshot testuale di alpha.4 con UTENTI popolata. Eseguire come batch unico a ETL fermo.
-- 0 = sola diagnosi (predefinita). 1 = conversione atomica, dopo backup e prova di ripristino.
-- Non vengono restituiti ID, valori originali o altre informazioni personali.
DECLARE @applica bit = 0;

IF @@TRANCOUNT <> 0 OR (@@OPTIONS & 2) <> 0
BEGIN
    -- Non annullare una transazione del chiamante.
    RAISERROR(N'Eseguire in una sessione dedicata senza transazioni aperte o implicite.', 16, 1);
    RETURN;
END;

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF ISNULL(TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')), 0) < 16
   OR NOT EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND compatibility_level >= 160)
    THROW 51000, N'Richiesti SQL Server 2022 e compatibilità almeno 160.', 1;

DECLARE @utenti int = OBJECT_ID(N'tari_utenti_sepi.UTENTI', N'U');
IF @utenti IS NULL OR OBJECT_ID(N'tari_utenti_sepi.UTENTI_AGGIORNAMENTI', N'U') IS NULL
    THROW 51000, N'Tabelle UTENTI e registro richieste per la diagnosi.', 1;

DECLARE @modo varchar(32) = CASE WHEN @applica = 1 THEN 'Exclusive' ELSE 'Shared' END;
DECLARE @risorsa nvarchar(255) = CONCAT(N'ETL.TariUtentiSepi:UTENTI:', @utenti);
DECLARE @blocco int, @lotto char(8), @cardinalita int, @righe bigint, @incompatibili bigint;

-- Memoria di lavoro del solo batch. Tutti i confronti successivi usano gli stessi valori verificati.
DECLARE @esiti TABLE (
    id int NOT NULL PRIMARY KEY,
    ncf smallint NULL,
    superficie decimal(10,2) NULL,
    inizio date NULL,
    fine date NULL,
    esito_ncf varchar(12) NOT NULL,
    esito_superficie varchar(12) NOT NULL,
    esito_inizio varchar(12) NOT NULL,
    esito_fine varchar(12) NOT NULL,
    incompatibile bit NOT NULL
);

BEGIN TRY
    BEGIN TRANSACTION;

    -- Stessa risorsa dell'ETL. Se un caricamento è in corso, fermarsi prima di leggere i dati.
    EXEC @blocco = sys.sp_getapplock @Resource = @risorsa, @DbPrincipal = 'public',
        @LockMode = @modo, @LockOwner = 'Transaction', @LockTimeout = 0;
    IF @blocco NOT IN (0, 1)
        THROW 51004, N'Blocco ETL non disponibile. Riprovare a ETL fermo.', 1;

    -- Il registro resta in sola lettura. Stesso ordine del controllo di cardinalità dell'ETL.
    SELECT TOP (1) @lotto = aggiornamento, @cardinalita = cardinalita
    FROM tari_utenti_sepi.UTENTI_AGGIORNAMENTI WITH (HOLDLOCK, TABLOCK)
    ORDER BY data_ora DESC, aggiornamento DESC;

    IF @applica = 1
        SELECT @righe = COUNT_BIG(*) FROM tari_utenti_sepi.UTENTI WITH (TABLOCKX, HOLDLOCK);
    ELSE
        SELECT @righe = COUNT_BIG(*) FROM tari_utenti_sepi.UTENTI WITH (TABLOCK, HOLDLOCK);

    IF @utenti <> OBJECT_ID(N'tari_utenti_sepi.UTENTI', N'U')
        THROW 51007, N'Tabella UTENTI cambiata durante la verifica.', 1;

    -- sys.columns esprime max_length in byte. Non interpretare uno schema già tipizzato o parzialmente aggiornato.
    IF (SELECT COUNT(*) FROM sys.columns
        WHERE object_id = @utenti AND user_type_id = TYPE_ID(N'nvarchar')
          AND is_nullable = 1 AND is_computed = 0 AND (
            (name = N'ncf' AND max_length = 8)
            OR (name = N'superficie' AND max_length = 32)
            OR (name = N'data_inizio_occupazione' AND max_length = 32)
            OR (name = N'data_fine_occupazione' AND max_length = 20)
          )) <> 4
        THROW 51007, N'La diagnosi richiede le quattro colonne testuali di alpha.4.', 1;

    -- Spazi riconosciuti da String.Trim() e String.IsNullOrWhiteSpace() in .NET Framework 4.8.
    DECLARE @spazi nvarchar(32) = NCHAR(9) + NCHAR(10) + NCHAR(11) + NCHAR(12) + NCHAR(13)
        + NCHAR(32) + NCHAR(133) + NCHAR(160) + NCHAR(5760)
        + NCHAR(8192) + NCHAR(8193) + NCHAR(8194) + NCHAR(8195) + NCHAR(8196) + NCHAR(8197)
        + NCHAR(8198) + NCHAR(8199) + NCHAR(8200) + NCHAR(8201) + NCHAR(8202)
        + NCHAR(8232) + NCHAR(8233) + NCHAR(8239) + NCHAR(8287) + NCHAR(12288);

    -- Non disabilitare trigger di installazioni personalizzate né consentire effetti collaterali.
    IF @applica = 1 AND EXISTS (SELECT 1 FROM sys.triggers WHERE parent_id = @utenti AND is_disabled = 0)
        THROW 51007, N'Trigger attivi su UTENTI. Richiesta verifica del DBA.', 1;

    ;WITH Testi AS (
        SELECT id, NULLIF(TRIM(@spazi FROM CONVERT(nvarchar(16), ncf) COLLATE Latin1_General_100_BIN2), N'') AS n,
               NULLIF(TRIM(@spazi FROM CONVERT(nvarchar(16), superficie) COLLATE Latin1_General_100_BIN2), N'') AS s,
               CONVERT(nvarchar(16), data_inizio_occupazione) COLLATE Latin1_General_100_BIN2 AS i,
               CONVERT(nvarchar(10), data_fine_occupazione) COLLATE Latin1_General_100_BIN2 AS f
        FROM tari_utenti_sepi.UTENTI
    ), Parti AS (
        SELECT *,
            TRY_CONVERT(smallint, n) AS numero,
            TRY_CONVERT(decimal(10,2), REPLACE(REPLACE(
                CASE WHEN LEFT(s, 1) = N',' THEN N'0' + s ELSE s END, N'.', N''), N',', N'.')) AS metri,
            LEFT(s, CHARINDEX(N',', s + N',') - 1) AS intero,
            SUBSTRING(s, NULLIF(CHARINDEX(N',', s), 0) + 1, 16) AS frazione,
            TRY_CONVERT(date, i, 103) AS inizio, TRY_CONVERT(date, f, 103) AS fine
        FROM Testi
    ), Formati AS (
        SELECT
            id, numero, metri,
            -- nvarchar(4) non può contenere un intero con separatore delle migliaia.
            CASE WHEN n IS NULL THEN 'assente'
                 WHEN n NOT LIKE N'%[^0]%' OR n IN (N'0,0', N'00,0', N'0,00') THEN 'zero'
                 WHEN n NOT LIKE N'%[^0-9]%' AND numero > 0 THEN 'valido'
                 ELSE 'anomalia' END AS esito_ncf,
            CASE WHEN s IS NULL THEN 'assente'
                 -- Il vecchio parser eliminava gli zeri iniziali anche prima della virgola.
                 WHEN metri IS NULL THEN 'anomalia'
                 WHEN s LIKE N',[0-9]' OR s LIKE N',[0-9][0-9]' THEN 'senza_intero'
                 WHEN intero = N'' OR intero LIKE N'%[^0-9.]%'
                   OR (frazione IS NOT NULL AND (frazione LIKE N'%[^0-9]%' OR DATALENGTH(frazione) NOT IN (2, 4)))
                   OR (CHARINDEX(N'.', intero) > 0 AND EXISTS (
                       SELECT 1 FROM STRING_SPLIT(intero, N'.', 1)
                       WHERE (ordinal = 1 AND DATALENGTH(value) NOT BETWEEN 2 AND 6)
                          OR (ordinal > 1 AND DATALENGTH(value) <> 6)
                   )) THEN 'anomalia'
                 WHEN metri = 0 THEN 'zero'
                 ELSE 'valido' END AS esito_superficie,
            -- La sola conversione SQL ammetterebbe anche date non scritte come gg/MM/aaaa.
            CASE WHEN i IS NULL OR TRIM(@spazi FROM i) = N'' THEN 'assente'
                 WHEN DATALENGTH(i) = 20 AND i = CONVERT(nvarchar(10), inizio, 103) THEN 'valida'
                 ELSE 'anomalia' END AS esito_inizio,
            CASE WHEN f IS NULL OR TRIM(@spazi FROM f) = N'' THEN 'assente'
                 WHEN DATALENGTH(f) = 20 AND f = CONVERT(nvarchar(10), fine, 103) THEN 'valida'
                 ELSE 'anomalia' END AS esito_fine,
            inizio, fine
        FROM Parti
    )
    INSERT INTO @esiti
        (id, ncf, superficie, inizio, fine, esito_ncf, esito_superficie, esito_inizio, esito_fine, incompatibile)
    SELECT id,
        CASE WHEN esito_ncf = 'valido' THEN numero END,
        CASE WHEN esito_superficie IN ('valido', 'senza_intero') THEN NULLIF(metri, 0) END,
        CASE WHEN esito_inizio = 'valida' THEN inizio END,
        CASE WHEN esito_fine = 'valida' THEN fine END,
        esito_ncf, esito_superficie, esito_inizio, esito_fine,
        CASE WHEN esito_ncf = 'anomalia' OR esito_superficie = 'anomalia'
               OR esito_inizio <> 'valida' OR esito_fine = 'anomalia'
               OR (esito_fine = 'valida' AND fine < inizio)
             THEN 1 ELSE 0 END
    FROM Formati;

    IF ROWCOUNT_BIG() <> @righe
        THROW 51010, N'Conteggio incompleto durante la verifica di UTENTI.', 1;

    SELECT @incompatibili = COUNT_BIG(*) FROM @esiti WHERE incompatibile = 1;
    IF @applica = 1
    BEGIN
        IF @righe = 0
            THROW 51006, N'UTENTI vuota. Usare P0.09.sql.', 1;
        IF @cardinalita IS NULL OR @cardinalita <> @righe
            THROW 51008, N'Cardinalità non verificabile o discordante con il registro.', 1;
        IF @incompatibili <> 0
            THROW 51009, N'Valori incompatibili con P0.09-bis. Consultare la diagnosi.', 1;

        -- Rappresentazioni intermedie compatibili con le larghezze originali. Lo stile 112
        -- evita di dipendere da LANGUAGE o DATEFORMAT durante le ALTER COLUMN.
        UPDATE u SET
            ncf = CONVERT(nvarchar(4), e.ncf),
            superficie = CONVERT(nvarchar(16), e.superficie),
            data_inizio_occupazione = CONVERT(nvarchar(8), e.inizio, 112),
            data_fine_occupazione = CONVERT(nvarchar(8), e.fine, 112)
        FROM tari_utenti_sepi.UTENTI AS u
        INNER JOIN @esiti AS e ON e.id = u.id;
        IF ROWCOUNT_BIG() <> @righe
            THROW 51010, N'Numero inatteso di righe aggiornate.', 1;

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

        -- La chiave primaria e il conteggio rendono il confronto univoco. EXCEPT confronta anche i NULL.
        IF (SELECT COUNT_BIG(*) FROM tari_utenti_sepi.UTENTI) <> @righe OR EXISTS (
            SELECT id, ncf, superficie, inizio, fine FROM @esiti
            EXCEPT
            SELECT id, ncf, superficie, data_inizio_occupazione, data_fine_occupazione
            FROM tari_utenti_sepi.UTENTI
        )
            THROW 51010, N'Gli ID o i valori riletti dopo la conversione non coincidono con quelli verificati.', 1;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Riepilogo dello snapshot analizzato. Il conteggio delle righe incompatibili non somma gli errori.
SELECT @applica AS applicata, @righe AS righe,
    COUNT_BIG(CASE WHEN esito_ncf = 'assente' THEN 1 END) AS ncf_assente,
    COUNT_BIG(CASE WHEN esito_ncf = 'zero' THEN 1 END) AS ncf_zero,
    COUNT_BIG(CASE WHEN esito_ncf = 'anomalia' THEN 1 END) AS ncf_anomalo,
    COUNT_BIG(CASE WHEN esito_superficie = 'assente' THEN 1 END) AS superficie_assente,
    COUNT_BIG(CASE WHEN esito_superficie = 'zero' THEN 1 END) AS superficie_zero,
    COUNT_BIG(CASE WHEN esito_superficie = 'senza_intero' THEN 1 END) AS superficie_senza_intero,
    COUNT_BIG(CASE WHEN esito_superficie = 'anomalia' THEN 1 END) AS superficie_anomala,
    COUNT_BIG(CASE WHEN esito_inizio = 'assente' THEN 1 END) AS inizio_assente,
    COUNT_BIG(CASE WHEN esito_inizio = 'anomalia' THEN 1 END) AS inizio_anomalo,
    COUNT_BIG(CASE WHEN esito_fine = 'assente' THEN 1 END) AS fine_assente,
    COUNT_BIG(CASE WHEN esito_fine = 'anomalia' THEN 1 END) AS fine_anomala,
    COUNT_BIG(CASE WHEN esito_inizio = 'valida' AND esito_fine = 'valida' AND fine < inizio
               THEN 1 END) AS date_invertite,
    @incompatibili AS righe_incompatibili,
    @cardinalita AS righe_ultimo_caricamento,
    CASE WHEN @lotto IS NULL THEN 'registro_vuoto'
         WHEN @cardinalita IS NULL THEN 'cardinalita_assente'
         WHEN @cardinalita <> @righe THEN 'discordante'
         ELSE 'coincidente' END AS riscontro_registro
FROM @esiti;
