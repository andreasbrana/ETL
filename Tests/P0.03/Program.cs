using System;
using System.IO;
using System.Data;
using System.Reflection;
using System.Text;
using System.Linq;
using ETL.TariUtentiSepi.Classi;

namespace ETL.TariUtentiSepi.Tests
{
    internal static class Program
    {
        private const char Separatore = ';';
        private static readonly string[] Intestazione =
        {
            "Codice soggetto", "Cognome/Denominazione", "Nome", "Codice Fiscale",
            "Partita IVA", "Indirizzo residenza", "Comune residenza", "CAP residenza",
            "Provincia residenza", "U.I.", "Specie", "Denominazione via", "Civico",
            "Bis", "CAP U.I.", "Domestica/Non domestica", "Data inizio occupazione",
            "Data fine occupazione", "Codice tessera", "Tessera piattaforma", "Codice via",
            "Categoria", "SubCategoria", "Descrizione categoria", "Foglio", "Numero",
            "Subalterno", "NCF", "Fonte aggiornamento NCF", "Superficie"
        };
        private static readonly string Header = string.Join(Separatore.ToString(), Intestazione);

        private static string[] CreaRecord(string nome = "SINTETICO")
        {
            var campi = Enumerable.Repeat(string.Empty, Intestazione.Length).ToArray();
            campi[0] = "00000001";
            campi[2] = nome;
            return campi;
        }

        private static string Riga(string[] campi) => string.Join(Separatore.ToString(), campi);

        private static void Legge(Utenze utenze, string csv, bool terminale = false)
        {
            using (var lettore = new StringReader(csv))
                utenze.OttieneDati(lettore, Separatore, terminale);
        }

        // Il database nullo garantisce che i test non possano connettersi a SQL Server.
        private static Utenze NuovaUtenza() => new Utenze(null, "20261217", new Esecuzione());

        private static void Asserisce(bool condizione)
        {
            if (!condizione)
                throw new Exception("Condizione attesa non soddisfatta.");
        }

        private static void Rifiuta(Action azione)
        {
            try
            {
                azione();
            }
            catch (InvalidOperationException)
            {
                return;
            }

            throw new Exception("Attesa InvalidOperationException.");
        }

        private static void RifiutaCsv(string csv, bool terminale = false)
        {
            var utenze = NuovaUtenza();
            Rifiuta(() => Legge(utenze, csv, terminale));
            // Deve fallire PRIMA di accedere alla connessione (che qui non esiste).
            Rifiuta(() => utenze.SovrascriveDati());
        }

        private static void LeggeBytes(Utenze utenze, byte[] bytes, string codifica, bool terminale = true)
        {
            Asserisce(Configurazione.ProvaInterpretaCodificaCsv(codifica, out Encoding encoding));
            using (var flusso = new MemoryStream(bytes))
                utenze.OttieneDati(flusso, encoding, Separatore, terminale);
        }

        private static void RifiutaBytes(byte[] bytes, string codifica)
        {
            var utenze = NuovaUtenza();
            Rifiuta(() => LeggeBytes(utenze, bytes, codifica));
            Rifiuta(() => utenze.SovrascriveDati());
        }

        private static void AsserisceValore(Utenze utenze, string colonna, object atteso)
        {
            var campo = typeof(Utenze).GetField("_tabellaDati", BindingFlags.Instance | BindingFlags.NonPublic);
            var tabella = (DataTable)campo.GetValue(utenze);
            Asserisce(tabella.Rows.Count == 1 && Equals(tabella.Rows[0][colonna], atteso));
        }

        private static void VerificaVirgolette(string denominazione, bool terminale)
        {
            var campi = CreaRecord();
            campi[1] = denominazione;
            string fine = terminale ? ";" : "";
            var utenze = NuovaUtenza();
            Legge(utenze, Header + fine + "\n" + Riga(campi) + fine, terminale);
            AsserisceValore(utenze, "Cognome/Denominazione", denominazione);
        }

        private static void VerificaCodifica(string valore, int codePage)
        {
            Asserisce(Configurazione.ProvaInterpretaCodificaCsv(valore, out Encoding encoding));
            Asserisce(encoding.CodePage == codePage && encoding.DecoderFallback is DecoderExceptionFallback);
        }

        private static void Soglia(string valore, decimal? attesa)
        {
            Asserisce(Configurazione.ProvaInterpretaSogliaCardinalita(valore, out decimal? effettiva));
            Asserisce(effettiva == attesa);
        }

        private static void SogliaNonValida(string valore)
        {
            Asserisce(!Configurazione.ProvaInterpretaSogliaCardinalita(valore, out _));
        }

        private static int Main()
        {
            string record = Riga(CreaRecord());
            string csvValido = Header + "\n" + record;
            string csvTerminale = Header + ";\n" + record + ";";
            const string nomeUnicode = "CITTÀ D’INGEGNO";
            string csvUnicode = Header + ";\n" + Riga(CreaRecord(nomeUnicode)) + ";";
            byte[] cp1252 = Encoding.GetEncoding(1252).GetBytes(csvUnicode);
            byte[] utf8 = Encoding.UTF8.GetBytes(csvUnicode);
            byte[] utf8Bom = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(utf8).ToArray();
            var tests = new (string Nome, Action Esegui)[]
            {
                ("Conteggi senza intestazione e righe bianche", () =>
                {
                    Esecuzione traccia = new();
                    Utenze utenze = new(null, "20261217", traccia);
                    Legge(utenze, Header + "\n\n  \n" + Riga(CreaRecord()) + "\n" + Riga(CreaRecord()));
                    Asserisce(traccia.Conteggi == "lette=2 validate=2 caricate=0 scartate=0");
                }),
                ("Primo scarto, contatori conservati e dati invalidati", () =>
                {
                    Esecuzione traccia = new();
                    Utenze utenze = new(null, "20261217", traccia);
                    Rifiuta(() => Legge(utenze, Header + "\n" + Riga(CreaRecord()) + "\nerrata\n" + Riga(CreaRecord())));
                    Asserisce(traccia.Conteggi == "lette=2 validate=1 caricate=0 scartate=1");
                    Rifiuta(() => utenze.SovrascriveDati());
                }),
                ("BOM rifiutato dopo lettura valida, contatori azzerati", () =>
                {
                    Esecuzione traccia = new();
                    Utenze utenze = new(null, "20261217", traccia);
                    Legge(utenze, Header + "\n" + Riga(CreaRecord()));
                    Rifiuta(() => LeggeBytes(utenze, utf8Bom, "windows-1252"));
                    Asserisce(traccia.Conteggi == "lette=0 validate=0 caricate=0 scartate=0");
                }),
                ("File vuoto", () => RifiutaCsv("")),
                ("File di sole righe vuote", () => RifiutaCsv("\n  \n")),
                ("Sola intestazione", () => RifiutaCsv(Header)),
                ("Intestazione e righe vuote", () => RifiutaCsv(Header + "\n\n  \n")),
                ("Intestazione mancante di una colonna", () => RifiutaCsv(Riga(Intestazione.Take(29).ToArray()) + "\n" + record)),
                ("Intestazione duplicata senza distinzione di maiuscole", () => RifiutaCsv(Header + ";nome\n" + record + ";X")),
                ("Intestazione con nome vuoto", () => RifiutaCsv(Header + ";\n" + record + ";X")),
                ("Record con campi insufficienti", () => RifiutaCsv(Header + "\n" + Riga(CreaRecord().Take(29).ToArray()))),
                ("Record con campi in eccesso", () => RifiutaCsv(csvValido + ";X")),
                ("Record di soli separatori", () => RifiutaCsv(Header + "\n" + new string(Separatore, 29))),
                ("Record vuoto dopo un record valido", () => RifiutaCsv(csvValido + "\n" + new string(Separatore, 29))),
                ("Record con sole virgolette letterali", () => RifiutaCsv(Header + "\n" + Riga(Enumerable.Repeat("\"\"", 30).ToArray()))),
                ("Virgolette letterali conservate senza terminatore", () => VerificaVirgolette("\"SINTETICO\"", false)),
                ("Record vuoto nelle colonne importate con campo aggiuntivo valorizzato", () => RifiutaCsv(Header + ";Extra\n" + new string(Separatore, 30) + "X")),
                ("Record privo di valori utili dopo normalizzazione", () =>
                {
                    var campi = Enumerable.Repeat(string.Empty, 30).ToArray();
                    campi[24] = "0000";
                    RifiutaCsv(Header + "\n" + Riga(campi));
                }),
                ("Campo troppo lungo", () => RifiutaCsv(Header + "\n" + Riga(CreaRecord(new string('A', 65))))),
                ("Lunghezza massima ammessa", () => Legge(NuovaUtenza(), Header + "\n" + Riga(CreaRecord(new string('A', 64))))),
                ("Unicode supplementare al limite UTF-16", () => Legge(NuovaUtenza(), Header + "\n" + Riga(CreaRecord(string.Concat(Enumerable.Repeat("\U0001F600", 32)))))),
                ("Unicode supplementare oltre limite UTF-16", () => RifiutaCsv(Header + "\n" + Riga(CreaRecord(string.Concat(Enumerable.Repeat("\U0001F600", 33)))))),
                ("CSV valido", () => Legge(NuovaUtenza(), csvValido)),
                ("Colonne riordinate", () => Legge(NuovaUtenza(), Riga(Intestazione.Reverse().ToArray()) + "\n" + Riga(CreaRecord().Reverse().ToArray()))),
                ("Colonna aggiuntiva ammessa", () => Legge(NuovaUtenza(), Header + ";Extra\n" + record + ";X")),
                ("Righe fisicamente vuote ignorate", () => Legge(NuovaUtenza(), Header + "\n\n   \n" + record + "\n\n")),
                ("Fallimento dopo acquisizione precedente", () =>
                {
                    var utenze = NuovaUtenza();
                    Legge(utenze, csvValido);
                    Rifiuta(() => Legge(utenze, Header));
                    Rifiuta(() => utenze.SovrascriveDati());
                }),
                ("Tracciato SEPi con separatore terminale e campo finale vuoto", () =>
                {
                    var utenze = NuovaUtenza();
                    Legge(utenze, csvTerminale, true);
                    AsserisceValore(utenze, "Codice soggetto", "00000001");
                    AsserisceValore(utenze, "Superficie", DBNull.Value);
                }),
                ("Separatore terminale con superficie valorizzata", () =>
                {
                    var campi = CreaRecord();
                    campi[29] = "123,00";
                    var utenze = NuovaUtenza();
                    Legge(utenze, Header + ";\n" + Riga(campi) + ";", true);
                    AsserisceValore(utenze, "Superficie", "123");
                }),
                ("Intestazione senza terminatore obbligatorio", () => RifiutaCsv(Header + "\n" + record + ";", true)),
                ("Record senza terminatore obbligatorio", () =>
                {
                    var campi = CreaRecord();
                    campi[29] = "123";
                    RifiutaCsv(Header + ";\n" + Riga(campi), true);
                }),
                ("Record senza terminatore con ultimo campo vuoto", () => RifiutaCsv(Header + ";\n" + record, true)),
                ("Terminatore aggiuntivo nell'intestazione", () => RifiutaCsv(Header + ";;\n" + record + ";", true)),
                ("Terminatore aggiuntivo nel record", () => RifiutaCsv(csvTerminale + ";", true)),
                ("Terminatore disabilitato ma presente", () => RifiutaCsv(csvTerminale)),
                ("Sola intestazione con terminatore", () => RifiutaCsv(Header + ";", true)),
                ("Record privo di valori con terminatore", () => RifiutaCsv(Header + ";\n" + new string(Separatore, 30), true)),
                ("Record di sole virgolette con terminatore", () => RifiutaCsv(Header + ";\n" + Riga(Enumerable.Repeat("\"\"", 30).ToArray()) + ";", true)),
                ("Virgolette letterali con terminatore", () => VerificaVirgolette("DITTA \"SINTETICA\"", true)),
                ("Virgolette iniziali non bilanciate", () => VerificaVirgolette("\"DITTA SINTETICA", true)),
                ("Separatore all'interno di virgolette non supportato", () => RifiutaCsv(Header + ";\n" + Riga(CreaRecord("\"SINT;ETICO\"")) + ";", true)),
                ("Codifica Windows-1252 esplicita", () => VerificaCodifica("windows-1252", 1252)),
                ("Codifica UTF-8 esplicita", () => VerificaCodifica("utf-8", 65001)),
                ("Codifica mancante", () => Asserisce(!Configurazione.ProvaInterpretaCodificaCsv(null, out _))),
                ("Codifica vuota", () => Asserisce(!Configurazione.ProvaInterpretaCodificaCsv("", out _))),
                ("Codifica non supportata", () => Asserisce(!Configurazione.ProvaInterpretaCodificaCsv("utf-16", out _))),
                ("Byte Windows-1252 conservati", () =>
                {
                    var utenze = NuovaUtenza();
                    LeggeBytes(utenze, cp1252, "windows-1252");
                    AsserisceValore(utenze, "Nome", nomeUnicode);
                }),
                ("UTF-8 senza BOM", () =>
                {
                    var utenze = NuovaUtenza();
                    LeggeBytes(utenze, utf8, "utf-8");
                    AsserisceValore(utenze, "Nome", nomeUnicode);
                }),
                ("UTF-8 con BOM", () =>
                {
                    var utenze = NuovaUtenza();
                    LeggeBytes(utenze, utf8Bom, "utf-8");
                    AsserisceValore(utenze, "Nome", nomeUnicode);
                }),
                ("BOM UTF-8 incompatibile con Windows-1252", () => RifiutaBytes(utf8Bom, "windows-1252")),
                ("BOM UTF-16 incompatibile", () => RifiutaBytes(new byte[] { 0xFF, 0xFE }.Concat(utf8).ToArray(), "utf-8")),
                ("BOM UTF-32 incompatibile", () => RifiutaBytes(new byte[] { 0x00, 0x00, 0xFE, 0xFF }.Concat(cp1252).ToArray(), "windows-1252")),
                ("Byte Windows-1252 non validi in UTF-8", () => RifiutaBytes(cp1252, "utf-8")),
                ("Errore di decodifica invalida acquisizione precedente", () =>
                {
                    var utenze = NuovaUtenza();
                    LeggeBytes(utenze, utf8, "utf-8");
                    Rifiuta(() => LeggeBytes(utenze, cp1252, "utf-8"));
                    Rifiuta(() => utenze.SovrascriveDati());
                }),
                ("Sovrascrittura senza acquisizione", () => Rifiuta(() => NuovaUtenza().SovrascriveDati())),
                ("Riduzione esattamente alla soglia", () => Utenze.VerificaRiduzioneCardinalita(90, 100, 10m)),
                ("Riduzione oltre soglia", () => Rifiuta(() => Utenze.VerificaRiduzioneCardinalita(89, 100, 10m))),
                ("Cardinalità aumentata", () => Utenze.VerificaRiduzioneCardinalita(110, 100, 0m)),
                ("Cardinalità invariata", () => Utenze.VerificaRiduzioneCardinalita(100, 100, 0m)),
                ("Cardinalità corrente zero", () => Rifiuta(() => Utenze.VerificaRiduzioneCardinalita(0, 100, 100m))),
                ("Cardinalità precedente zero", () => Rifiuta(() => Utenze.VerificaRiduzioneCardinalita(1, 0, 100m))),
                ("Soglia assente", () => Soglia(null, null)),
                ("Soglia vuota", () => Soglia("", null)),
                ("Soglia 0", () => Soglia("0", 0m)),
                ("Soglia 100", () => Soglia("100", 100m)),
                ("Soglia decimale", () => Soglia("12.5", 12.5m)),
                ("Soglia negativa", () => SogliaNonValida("-1")),
                ("Soglia oltre 100", () => SogliaNonValida("100.01")),
                ("Soglia con virgola", () => SogliaNonValida("12,5")),
                ("Soglia non numerica", () => SogliaNonValida("abc"))
            };

            int errori = 0;
            foreach (var test in tests)
            {
                try
                {
                    test.Esegui();
                    Console.WriteLine("[PASS] " + test.Nome);
                }
                catch (Exception eccezione)
                {
                    errori++;
                    Console.Error.WriteLine("[FAIL] " + test.Nome + ": " + eccezione.Message);
                }
            }

            Console.WriteLine($"Test: {tests.Length}, superati: {tests.Length - errori}, falliti: {errori}");
            return errori == 0 ? 0 : 1;
        }
    }
}
