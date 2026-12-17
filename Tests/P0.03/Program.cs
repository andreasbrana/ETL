using System;
using System.IO;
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

        private static void Legge(Utenze utenze, string csv)
        {
            using (var lettore = new StringReader(csv))
                utenze.OttieneDati(lettore, Separatore);
        }

        // Il database nullo garantisce che i test non possano connettersi a SQL Server.
        private static Utenze NuovaUtenza() => new Utenze(null, "20261217");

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

        private static void RifiutaCsv(string csv)
        {
            var utenze = NuovaUtenza();
            Rifiuta(() => Legge(utenze, csv));
            // Deve fallire PRIMA di accedere alla connessione (che qui non esiste).
            Rifiuta(() => utenze.SovrascriveDati());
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
            var tests = new (string Nome, Action Esegui)[]
            {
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
                ("Record con soli campi qualificati vuoti", () => RifiutaCsv(Header + "\n" + Riga(Enumerable.Repeat("\"\"", 30).ToArray()))),
                ("Campo qualificato non supportato", () => RifiutaCsv(Header + "\n" + Riga(CreaRecord("\"SINTETICO\"")))),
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
