using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;

namespace ETL.TariUtentiSepi.Tests
{
    internal sealed partial class Program
    {
        private void VerificaP009Bis()
        {
            string sql = File.ReadAllText(Path.Combine("Database", "Migrazioni", "DiagnosiP0.09-bis.sql"));

            void RifiutaSchema()
            {
                try { _db.Esegue(sql); }
                catch (SqlException errore) when (errore.Number == 51007) { return; }
                throw new InvalidDataException("La diagnosi deve riconoscere solo le colonne testuali di alpha.4.");
            }

            RifiutaSchema();
            PreparaSchemaAlpha4();
            _db.Esegue("ALTER TABLE tari_utenti_sepi.UTENTI ALTER COLUMN ncf nvarchar(5) NULL;");
            RifiutaSchema();
            _db.Esegue("ALTER TABLE tari_utenti_sepi.UTENTI ALTER COLUMN ncf nvarchar(4) NULL;");
            Superato("P0.09-bis riconosce schema tipizzato e struttura inattesa");

            _db.Esegue(@"CREATE USER lettore_diagnosi WITHOUT LOGIN;
                GRANT SELECT ON tari_utenti_sepi.UTENTI TO lettore_diagnosi;
                GRANT SELECT ON tari_utenti_sepi.UTENTI_AGGIORNAMENTI TO lettore_diagnosi;");

            DataRow VerificaRiepilogo(long righe, long daVerificare, string stato, int? cardinalita)
            {
                string utenti = _db.Utenti(), registro = _db.Registro();
                _db.Esegue("EXECUTE AS USER = 'lettore_diagnosi';");
                DataRow r;
                try { r = _db.Riepilogo(sql); }
                finally { _db.Esegue("REVERT;"); }

                if (_db.Utenti() != utenti || _db.Registro() != registro || (int)_db.Valore("SELECT @@TRANCOUNT") != 0)
                    throw new InvalidDataException("La diagnosi ha modificato i dati o lasciato aperta una transazione.");
                if (r.Table.Columns.Count != 16 || (long)r["righe"] != righe ||
                    (long)r["righe_da_verificare"] != daVerificare || (string)r["riscontro_registro"] != stato ||
                    !Equals(r["righe_ultimo_caricamento"], (object)cardinalita ?? DBNull.Value))
                    throw new InvalidDataException("Conteggi o riscontro del registro errati.");
                return r;
            }

            VerificaRiepilogo(0, 0, "registro_vuoto", null);
            Superato("P0.09-bis risultato unico con snapshot e registro vuoti");

            _db.Esegue(@"INSERT INTO tari_utenti_sepi.UTENTI
                    (ncf, superficie, data_inizio_occupazione, data_fine_occupazione) VALUES
                (N'0003', N'99.999.999,99', N'29/02/2024', N'29/02/2024'),
                (N'0,00', N'0,0', N'01/12/2024', NULL),
                (NULL, N'  ', N'31/12/2024', NCHAR(9)),
                (N' 1 ', N'1.234,5', N'01/01/2025', N'02/01/2025'),
                (N'0000', N'12', N'01/01/2025', N'');
                INSERT INTO tari_utenti_sepi.UTENTI_AGGIORNAMENTI (aggiornamento, cardinalita, data_ora)
                VALUES ('20261201', NULL, '20261201');");
            DataRow validi = VerificaRiepilogo(5, 0, "cardinalita_assente", null);
            if ((long)validi["ncf_zero"] != 2 || (long)validi["ncf_assente"] != 1 ||
                (long)validi["superficie_zero"] != 1 || (long)validi["superficie_assente"] != 1 ||
                (long)validi["fine_assente"] != 3)
                throw new InvalidDataException("Numeri zero o campi facoltativi assenti conteggiati in modo errato.");
            Superato("P0.09-bis distingue assenze e zeri con i soli permessi SELECT");

            _db.Esegue(@"INSERT INTO tari_utenti_sepi.UTENTI
                    (ncf, superficie, data_inizio_occupazione, data_fine_occupazione) VALUES
                (N'2', N',50', N'01/01/2025', NULL),
                (N'2', N',5', N'01/01/2025', NULL),
                (N'1,00', N'12.34,56', NULL, N'31/02/2024'),
                (N'-1', N'0,005', N'29/02/2023', NULL),
                (N'2', N'100000000', N'03/01/2024', N'02/01/2024'),
                (N'+1', N'1..123', N'1/01/2024', NULL),
                (N'3', N'1,', N'01/01/2024 ', NULL),
                (N'4', N'-1', N'', N'31/12/2024');
                INSERT INTO tari_utenti_sepi.UTENTI_AGGIORNAMENTI (aggiornamento, cardinalita, data_ora)
                VALUES ('20261202', 5, '20261202');");
            DataRow casi = VerificaRiepilogo(13, 8, "discordante", 5);
            if ((long)casi["superficie_senza_intero"] != 2 || (long)casi["superficie_anomala"] != 6 ||
                (long)casi["ncf_anomalo"] != 3 || (long)casi["inizio_assente"] != 2 ||
                (long)casi["inizio_anomalo"] != 3 || (long)casi["fine_anomala"] != 1 ||
                (long)casi["date_invertite"] != 1)
                throw new InvalidDataException("Conteggio delle anomalie dello storico errato.");
            Superato("P0.09-bis conta una sola volta le righe con più anomalie e distingue le superfici senza intero");

            _db.Esegue(@"INSERT INTO tari_utenti_sepi.UTENTI_AGGIORNAMENTI (aggiornamento, cardinalita, data_ora)
                         VALUES ('20261203', 13, '20261202');");
            VerificaRiepilogo(13, 8, "coincidente", 13);
            Superato("P0.09-bis a parità di orario usa il lotto maggiore senza nascondere le anomalie");
        }
    }
}
