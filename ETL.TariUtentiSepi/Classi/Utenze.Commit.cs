using System;
using System.Data;
using System.Data.SqlClient;

namespace ETL.TariUtentiSepi.Classi
{
    internal partial class Utenze
    {
        private void VerificaSchemaRegistro()
        {
            const string sql = @"SELECT COUNT(*) FROM sys.columns
                WHERE object_id = OBJECT_ID(@registro, N'U') AND name = N'id_esecuzione'
                AND user_type_id = TYPE_ID(N'uniqueidentifier') AND is_nullable = 1 AND is_computed = 0";
            using SqlCommand comando = new(sql, _database.Connessione, _transazione);
            comando.Parameters.Add("@registro", SqlDbType.NVarChar, 300).Value = Registro;
            if ((int)comando.ExecuteScalar() != 1)
                throw new ErroreProcedura("colonna id_esecuzione assente o incompatibile nel registro, verificare la migrazione P0.05-bis");
        }

        // L'anomalia di comunicazione resta un fallimento per lo scheduler (P0.04).
        // La verifica non ripete mai il caricamento né il commit.
        private ErroreProcedura DiagnosticaCommit(Guid esecuzione, int attese, Exception errore)
        {
            string contesto = $"errore al commit del lotto {_aggiornamento}, esecuzione={esecuzione:D} " +
                $"({ErroreProcedura.Descrive(errore)})";
            try
            {
                _database.Connessione.Close();
                string esito = RileggePubblicazione(esecuzione, attese);
                return new ErroreProcedura($"{contesto} - {esito}", errore);
            }
            catch (Exception verifica)
            {
                return new ErroreProcedura(
                    $"{contesto} - esito incerto, verifica non riuscita ({ErroreProcedura.Descrive(verifica)}). " +
                    "Verificare manualmente prima di riprovare",
                    new AggregateException(errore, verifica));
            }
        }

        private string RileggePubblicazione(Guid esecuzione, int attese)
        {
            // Evita la sessione originale, eventuali transazioni ambientali e i retry del provider.
            SqlConnectionStringBuilder opzioni = new(_database.Configurazione.StringaConnessioneDatabase)
            {
                Pooling = false,
                Enlist = false,
                ConnectRetryCount = 0,
                ConnectTimeout = 5
            };
            using SqlConnection connessione = new(opzioni.ConnectionString);
            connessione.Open();
            using SqlTransaction verifica = connessione.BeginTransaction(IsolationLevel.Serializable);
            AcquisisceBlocco(verifica);

            // Un altro processo potrebbe avere pubblicato lo stesso lotto o uno successivo.
            // La tabella UTENTI va confrontata solo con lo snapshot più recente.
            string sql = $@"SELECT u.presenti, ultimo.aggiornamento, ultimo.cardinalita,
                                   lotto.aggiornamento, lotto.id_esecuzione, lotto.cardinalita
                            FROM (SELECT COUNT_BIG(*) AS presenti FROM {TabellaUtenti}) u
                            OUTER APPLY (SELECT TOP (1) aggiornamento, cardinalita FROM {Registro}
                                         ORDER BY aggiornamento DESC) ultimo
                            LEFT JOIN {Registro} lotto ON lotto.aggiornamento = @lotto";
            using SqlCommand comando = new(sql, connessione, verifica) { CommandTimeout = 15 };
            comando.Parameters.Add("@lotto", SqlDbType.Char, 8).Value = _aggiornamento;
            string esito;
            using (SqlDataReader riga = comando.ExecuteReader())
            {
                if (!riga.Read())
                    throw new ErroreProcedura("stato del registro non disponibile");

                esito = ValutaPubblicazione((_aggiornamento, esecuzione, attese), riga.GetInt64(0),
                    (riga.IsDBNull(1) ? null : riga.GetString(1), riga.IsDBNull(2) ? null : riga.GetInt32(2)),
                    (!riga.IsDBNull(3), riga.IsDBNull(4) ? null : riga.GetGuid(4),
                        riga.IsDBNull(5) ? null : riga.GetInt32(5)));
                if (riga.Read())
                    throw new ErroreProcedura("più registrazioni per il lotto");
            }
            // Rilascia il blocco della sola verifica, senza inviare un altro COMMIT.
            verifica.Rollback();
            return esito;
        }

        internal static string ValutaPubblicazione((string Lotto, Guid Id, int Attese) tentativo,
            long presenti, (string Lotto, int? Righe) ultimo, (bool Presente, Guid? Id, int? Righe) registro)
        {
            const string incerto = "esito incerto, verificare manualmente prima di riprovare";
            bool snapshotCoerente = ultimo.Lotto == null
                ? presenti == 0
                : presenti > 0 && ultimo.Righe == presenti;
            if (!snapshotCoerente)
                return $"{incerto} - UTENTI e registro incoerenti";

            int confronto = string.CompareOrdinal(ultimo.Lotto, tentativo.Lotto);
            if ((confronto < 0 && registro.Presente) ||
                (confronto == 0 && (!registro.Presente || registro.Righe != ultimo.Righe)))
                return $"{incerto} - registro incoerente";

            bool superato = confronto > 0;
            if (!registro.Presente)
                return superato
                    ? "lotto assente e superato da un lotto successivo, non ripetere"
                    : "lotto assente dopo la riconnessione, ripetizione consentita";

            if (registro.Id != tentativo.Id || registro.Righe != tentativo.Attese)
                return $"{incerto} - identificativo o cardinalità del lotto non corrispondenti";

            return superato
                ? "commit confermato dopo la riconnessione, snapshot già superato, non ripetere"
                : $"commit confermato dopo la riconnessione, righe riconciliate={tentativo.Attese}, non ripetere";
        }
    }
}
