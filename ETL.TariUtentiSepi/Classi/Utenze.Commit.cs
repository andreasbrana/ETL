using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;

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
            string contesto = $"errore al commit del lotto {_aggiornamento} " +
                $"({ErroreProcedura.Descrive(errore)})";
            try
            {
                _database.Connessione.Close();
                var esito = RileggePubblicazione(esecuzione, attese);
                _esecuzione.Caricate = esito.Caricate;
                return new ErroreProcedura($"{contesto} - {esito.Messaggio}", errore);
            }
            catch (Exception verifica)
            {
                return new ErroreProcedura(
                    $"{contesto} - esito incerto, verifica non riuscita ({ErroreProcedura.Descrive(verifica)}). " +
                    "Verificare manualmente prima di riprovare",
                    new AggregateException(errore, verifica));
            }
        }

        private (string Messaggio, int? Caricate) RileggePubblicazione(Guid esecuzione, int attese)
        {
            using SqlConnection connessione = _database.Configurazione.Accesso.ApreConnessione(verificaCommit: true);
            using SqlTransaction verifica = connessione.BeginTransaction(IsolationLevel.Serializable);
            AcquisisceBlocco(verifica, verificaCommit: true);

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
            (string Messaggio, int? Caricate) esito;
            var tempo = Stopwatch.StartNew();
            try
            {
                using SqlDataReader riga = comando.ExecuteReader();
                if (!riga.Read())
                    throw new ErroreProcedura("stato del registro non disponibile");

                esito = ValutaPubblicazione((_aggiornamento, esecuzione, attese), riga.GetInt64(0),
                    (riga.IsDBNull(1) ? null : riga.GetString(1), riga.IsDBNull(2) ? null : riga.GetInt32(2)),
                    (!riga.IsDBNull(3), riga.IsDBNull(4) ? null : riga.GetGuid(4),
                        riga.IsDBNull(5) ? null : riga.GetInt32(5)));
                if (riga.Read())
                    throw new ErroreProcedura("più registrazioni per il lotto");
            }
            catch (Exception causa) when (ErroreProcedura.TimeoutScaduto(causa))
            {
                throw ErroreProcedura.PerTimeout("verifica_commit_lettura", comando.CommandTimeout, tempo, causa);
            }
            // Rilascia il blocco della sola verifica, senza inviare un altro COMMIT.
            verifica.Rollback();
            return esito;
        }

        internal static (string Messaggio, int? Caricate) ValutaPubblicazione((string Lotto, Guid Id, int Attese) tentativo,
            long presenti, (string Lotto, int? Righe) ultimo, (bool Presente, Guid? Id, int? Righe) registro)
        {
            const string incerto = "esito incerto, verificare manualmente prima di riprovare";
            bool snapshotCoerente = ultimo.Lotto == null
                ? presenti == 0
                : presenti > 0 && ultimo.Righe == presenti;
            if (!snapshotCoerente)
                return ($"{incerto} - UTENTI e registro incoerenti", null);

            int confronto = string.CompareOrdinal(ultimo.Lotto, tentativo.Lotto);
            if ((confronto < 0 && registro.Presente) ||
                (confronto == 0 && (!registro.Presente || registro.Righe != ultimo.Righe)))
                return ($"{incerto} - registro incoerente", null);

            bool superato = confronto > 0;
            if (!registro.Presente)
                return superato
                    ? ("lotto assente e superato da un lotto successivo, non ripetere", 0)
                    : ("lotto assente dopo la riconnessione, ripetizione consentita", 0);

            if (registro.Id != tentativo.Id || registro.Righe != tentativo.Attese)
                return ($"{incerto} - identificativo o cardinalità del lotto non corrispondenti", null);

            return superato
                ? ("commit confermato dopo la riconnessione, snapshot già superato, non ripetere", tentativo.Attese)
                : ($"commit confermato dopo la riconnessione, righe riconciliate={tentativo.Attese}, non ripetere", tentativo.Attese);
        }
    }
}
