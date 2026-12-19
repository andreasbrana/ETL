-- P0.09-bis. Censimento dello snapshot testuale di alpha.4, a ETL fermo.
-- Sola lettura. Confronta i formati con P0.09 senza decidere come convertire lo storico.
-- Il risultato contiene esclusivamente conteggi e lo stato del riscontro con il registro.
IF ISNULL(TRY_CONVERT(int, SERVERPROPERTY('ProductMajorVersion')), 0) < 16
   OR NOT EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND compatibility_level >= 160)
    THROW 51000, N'Richiesti SQL Server 2022 e compatibilità almeno 160.', 1;

DECLARE @utenti int = OBJECT_ID(N'tari_utenti_sepi.UTENTI', N'U');
IF @utenti IS NULL OR OBJECT_ID(N'tari_utenti_sepi.UTENTI_AGGIORNAMENTI', N'U') IS NULL
    THROW 51000, N'Tabelle UTENTI e registro richieste per la diagnosi.', 1;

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

-- Un'unica istruzione mantiene i blocchi di lettura fino al termine del confronto.
;WITH Testi AS (
    SELECT NULLIF(TRIM(@spazi FROM CONVERT(nvarchar(16), ncf) COLLATE Latin1_General_100_BIN2), N'') AS n,
           NULLIF(TRIM(@spazi FROM CONVERT(nvarchar(16), superficie) COLLATE Latin1_General_100_BIN2), N'') AS s,
           CONVERT(nvarchar(16), data_inizio_occupazione) COLLATE Latin1_General_100_BIN2 AS i,
           CONVERT(nvarchar(10), data_fine_occupazione) COLLATE Latin1_General_100_BIN2 AS f
    FROM tari_utenti_sepi.UTENTI WITH (HOLDLOCK, TABLOCK)
), Parti AS (
    SELECT *,
        LEFT(s, CHARINDEX(N',', s + N',') - 1) AS intero,
        SUBSTRING(s, NULLIF(CHARINDEX(N',', s), 0) + 1, 16) AS frazione,
        TRY_CONVERT(date, i, 103) AS inizio, TRY_CONVERT(date, f, 103) AS fine
    FROM Testi
), Formati AS (
    SELECT
        -- nvarchar(4) non può contenere un intero con separatore delle migliaia.
        CASE WHEN n IS NULL THEN 'assente'
             WHEN n NOT LIKE N'%[^0]%' OR n IN (N'0,0', N'00,0', N'0,00') THEN 'zero'
             WHEN n NOT LIKE N'%[^0-9]%' THEN 'valido'
             ELSE 'anomalia' END AS esito_ncf,
        CASE WHEN s IS NULL THEN 'assente'
             -- Il vecchio parser eliminava gli zeri iniziali anche prima della virgola.
             WHEN s LIKE N',[0-9]' OR s LIKE N',[0-9][0-9]' THEN 'senza_intero'
             WHEN intero = N'' OR intero LIKE N'%[^0-9.]%'
               OR frazione LIKE N'%[^0-9]%' OR DATALENGTH(frazione) NOT IN (2, 4)
               OR (CHARINDEX(N'.', intero) > 0 AND EXISTS (
                   SELECT 1 FROM STRING_SPLIT(intero, N'.', 1)
                   WHERE (ordinal = 1 AND DATALENGTH(value) NOT BETWEEN 2 AND 6)
                      OR (ordinal > 1 AND DATALENGTH(value) <> 6)
               )) THEN 'anomalia'
             WHEN TRY_CONVERT(decimal(10,2), REPLACE(REPLACE(s, N'.', N''), N',', N'.')) IS NULL THEN 'anomalia'
             WHEN s NOT LIKE N'%[1-9]%' THEN 'zero'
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
), Conteggi AS (
    SELECT COUNT_BIG(*) AS righe,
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
        COUNT_BIG(CASE WHEN esito_ncf = 'anomalia' OR esito_superficie IN ('anomalia', 'senza_intero')
                         OR esito_inizio <> 'valida' OR esito_fine = 'anomalia'
                         OR (esito_fine = 'valida' AND fine < inizio)
                       THEN 1 END) AS righe_da_verificare
    FROM Formati
)
SELECT c.*, r.cardinalita AS righe_ultimo_caricamento,
       CASE WHEN r.aggiornamento IS NULL THEN 'registro_vuoto'
            WHEN r.cardinalita IS NULL THEN 'cardinalita_assente'
            WHEN r.cardinalita <> c.righe THEN 'discordante'
            ELSE 'coincidente' END AS riscontro_registro
FROM Conteggi AS c
OUTER APPLY (
    SELECT TOP (1) aggiornamento, cardinalita
    FROM tari_utenti_sepi.UTENTI_AGGIORNAMENTI WITH (HOLDLOCK, TABLOCK)
    ORDER BY data_ora DESC, aggiornamento DESC
) AS r;
