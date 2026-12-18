using System;
using System.Data.SqlClient;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ETL.TariUtentiSepi.Tests
{
    // La sessione amministrativa prepara e osserva il database. Il processo ETL
    // utilizza esclusivamente un login SQL separato, senza privilegi di server.
    internal sealed class DatabaseDiProva
    {
        public const string Server = @"lpc:.\SEPITEST";
        private readonly SqlConnection _connessione;
        public string Nome { get; } = "Collaudo_" + Guid.NewGuid().ToString("N");
        public string Utente => "etl_" + Nome;
        public string Password { get; }

        private DatabaseDiProva(SqlConnection connessione)
        {
            _connessione = connessione;
            byte[] casuali = new byte[24];
            using (var generatore = RandomNumberGenerator.Create())
                generatore.GetBytes(casuali);
            Password = "T9!" + Convert.ToBase64String(casuali);
        }

        public static void Collauda(Action<DatabaseDiProva> prova)
        {
            using var connessione = new SqlConnection(
                $@"Data Source={Server};Initial Catalog=master;Integrated Security=SSPI;Pooling=False");
            connessione.Open();
            var db = new DatabaseDiProva(connessione);
            db.Esegue(@"
                IF CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) <> 16
                    OR CONVERT(int, SERVERPROPERTY('EngineEdition')) <> 4
                    OR CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')) <> N'SEPITEST'
                    THROW 51000, 'Richiesto SQL Server 2022 Express su SEPITEST.', 1;");
            Console.WriteLine("Motore SQL Server " + db.Valore(
                @"SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ProductVersion')) + N' - ' +
                         CONVERT(nvarchar(128), SERVERPROPERTY('Edition'))"));

            // Si eliminano solo gli oggetti per i quali CREATE è riuscito in questa esecuzione.
            Console.WriteLine("Creazione database e login temporanei");
            db.Esegue($"CREATE DATABASE [{db.Nome}]");
            try
            {
                db.Esegue($"ALTER DATABASE [{db.Nome}] SET COMPATIBILITY_LEVEL = 160");
                db.Esegue($"CREATE LOGIN [{db.Utente}] WITH PASSWORD = '{db.Password}'");
                try
                {
                    connessione.ChangeDatabase(db.Nome);
                    db.Prepara();
                    prova(db);
                }
                finally
                {
                    connessione.ChangeDatabase("master");
                    db.Esegue($"DROP LOGIN [{db.Utente}]");
                }
            }
            finally
            {
                db.Esegue($"DROP DATABASE [{db.Nome}]");
            }
        }

        private void Prepara()
        {
            if (_connessione.Database != Nome || (int)Valore(
                "SELECT CAST(compatibility_level AS int) FROM sys.databases WHERE database_id = DB_ID()") != 160)
                throw new InvalidOperationException("Database di prova o compatibilità errati.");

            foreach (string script in new[] { "CreazioneSchema.sql", "CreazioneTabelle.sql", "CreazioneStoredProcedure.sql" })
            {
                Console.WriteLine($"[DDL] {script} - compatibilità 160");
                string testo = File.ReadAllText(Path.Combine("Database", "DDL", script));
                foreach (string batch in Regex.Split(testo, @"(?im)^[ \t]*GO[ \t]*\r?$"))
                    if (!string.IsNullOrWhiteSpace(batch))
                        Esegue(batch);
            }

            // DBCC CHECKIDENT richiede db_ddladmin sul database isolato.
            Esegue($@"
                CREATE USER [{Utente}] FOR LOGIN [{Utente}];
                ALTER ROLE db_ddladmin ADD MEMBER [{Utente}];
                GRANT VIEW DEFINITION ON SCHEMA::tari_utenti_sepi TO [{Utente}];
                GRANT SELECT, INSERT, DELETE ON tari_utenti_sepi.UTENTI TO [{Utente}];
                GRANT SELECT, INSERT ON tari_utenti_sepi.UTENTI_AGGIORNAMENTI TO [{Utente}];");
        }

        public void Esegue(string sql)
        {
            using var comando = new SqlCommand(sql, _connessione);
            comando.ExecuteNonQuery();
        }

        public object Valore(string sql)
        {
            using var comando = new SqlCommand(sql, _connessione);
            return comando.ExecuteScalar();
        }

        // La SELECT esterna evita che FOR JSON restituisca più frammenti.
        public string Utenti() => (string)Valore(@"SELECT (
            SELECT * FROM tari_utenti_sepi.UTENTI ORDER BY id FOR JSON PATH, INCLUDE_NULL_VALUES)");

        public string Registro() => (string)Valore(@"SELECT (
            SELECT * FROM tari_utenti_sepi.UTENTI_AGGIORNAMENTI
            ORDER BY aggiornamento FOR JSON PATH, INCLUDE_NULL_VALUES)");

        public void VerificaCaricamento(string lotto, string prefisso, int quanti, int lotti)
        {
            using var comando = new SqlCommand(@"
                SELECT codice_soggetto, cognome_denominazione, superficie
                FROM tari_utenti_sepi.UTENTI ORDER BY codice_soggetto", _connessione);
            using (var righe = comando.ExecuteReader())
            {
                for (int i = 1; i <= quanti; i++)
                    if (!righe.Read() || righe.GetString(0) != $"{prefisso}{i:D7}" ||
                        righe.GetString(1) != "Città ’Test’" || righe.GetString(2) != "12")
                        throw new InvalidOperationException($"Contenuto UTENTI errato alla riga {i}.");
                if (righe.Read())
                    throw new InvalidOperationException("Record residui in UTENTI.");
            }

            if ((int)Valore("SELECT COUNT(*) FROM tari_utenti_sepi.UTENTI_AGGIORNAMENTI") != lotti ||
                (int)Valore($@"SELECT COUNT(*) FROM tari_utenti_sepi.UTENTI_AGGIORNAMENTI
                    WHERE aggiornamento = '{lotto}' AND cardinalita = {quanti} AND data_ora IS NOT NULL AND id_esecuzione IS NOT NULL") != 1)
                throw new InvalidOperationException("Registro dei lotti o cardinalità errati.");
        }
    }
}
