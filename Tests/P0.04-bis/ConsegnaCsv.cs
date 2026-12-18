using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using static ETL.TariUtentiSepi.Tests.FlussoSintetico;

namespace ETL.TariUtentiSepi.Tests
{
    internal sealed partial class Program
    {
        private void VerificaP008()
        {
            const string lotto = "20261203";
            string file = Path.Combine(_cartella, $"test_{lotto}_sepi.csv");
            string controllo = file + ".manifest";
            string completo = Csv("B", 100), parziale = Csv("B", 95);
            string ini = File.ReadAllText(Ini).Replace("percentuale=25", "percentuale=10");
            File.WriteAllText(Ini, ini);
            Carica("Riferimento di 100 record con manifest", "20261201", "A", 100, 1);

            PreparaCsv(lotto, completo);
            Consegna(Path.Combine(_cartella, "test_20261202_sepi.csv"), "20261202", completo);
            File.Delete(controllo);
            RifiutaConsegna("Manifest assente sul lotto più recente", "manifest del lotto assente");

            byte[] origine = File.ReadAllBytes(file);
            File.WriteAllText(controllo, Manifest("20261202", origine, 100));
            RifiutaConsegna("Manifest di un altro lotto", "lotto del manifest");

            File.WriteAllText(controllo, Manifest(lotto, origine, 100));
            File.WriteAllText(file, parziale, Encoding.GetEncoding(1252));
            RifiutaConsegna("Troncamento dopo 95 record su 100 con soglia 10%", "dimensione CSV diversa");
            File.WriteAllText(controllo, Manifest(lotto, File.ReadAllBytes(file), 100));
            RifiutaConsegna("SHA-256 corretto ma numero di record errato", "attesi=100, validati=95");

            PreparaCsv(lotto, completo);
            File.WriteAllText(file, Csv("C", 100), Encoding.GetEncoding(1252));
            RifiutaConsegna("Alterazione di contenuto a dimensione invariata", "SHA-256 del CSV diverso");

            File.WriteAllBytes(file, origine);
            File.Delete(controllo);
            CreaManifestOrigine(file, lotto, 100, atteso: 0);
            CreaManifestOrigine(file, lotto, 99, atteso: 1);
            VerificaConsegna("Riprova con manifest dello script all'origine", lotto, "B", 2, "controllo=manifest");

            File.Delete(controllo);
            string registro = _db.Registro(), utenti = _db.Utenti();
            File.Delete(Log);
            string duplicato = VerificaProcesso(0, "lotto già acquisito");
            if (duplicato.Contains("inizio lettura") || registro != _db.Registro() || utenti != _db.Utenti())
                throw new InvalidDataException("Duplicato riletto o modificato.");
            Superato("Lotto già registrato senza manifest", 0);

            // Stesso database, nuovo lotto. L'età viene controllata senza rallentare la suite.
            const string nuovo = "20261204";
            file = Path.Combine(_cartella, $"test_{nuovo}_sepi.csv");
            controllo = file + ".manifest";
            string transitorio = ini.Replace("[AGGIORNAMENTI]", "[AGGIORNAMENTI]\nmodalita_consegna=solo_csv\nstabilita_csv_secondi=300");
            File.WriteAllText(Ini, transitorio);
            PreparaCsv(nuovo, completo);
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-10));
            File.WriteAllText(controllo, Riservato);
            RifiutaConsegna("Solo CSV con manifest malformato", "formato del manifest non valido");
            using (File.Open(controllo, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                RifiutaConsegna("Solo CSV con manifest non leggibile", "manifest del lotto non leggibile");

            File.Delete(controllo);
            using (File.Open(file, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
                RifiutaConsegna("Solo CSV con scrittore attivo", "CSV occupato o in scrittura");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow);
            RifiutaConsegna("Solo CSV con file recente", "CSV non ancora stabile");

            File.WriteAllText(Ini, transitorio.Replace("percentuale=10", "percentuale=0"));
            File.WriteAllText(file, parziale, Encoding.GetEncoding(1252));
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-10));
            RifiutaConsegna("Solo CSV con riduzione vietata dalla soglia", "riduzione di cardinalità", sorgente: false);

            File.WriteAllBytes(file, origine);
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-10));
            VerificaConsegna("Solo CSV stabile con avviso di garanzie ridotte", nuovo, "B", 3, "AVVISO solo_csv");
            PreparaCsv("20261205", Csv("D", 100));
            VerificaConsegna("Manifest presente e verificato anche in solo_csv", "20261205", "D", 4, "controllo=manifest");
        }

        private void RifiutaConsegna(string caso, string errore, bool sorgente = true)
        {
            string registro = _db.Registro(), utenti = _db.Utenti();
            File.Delete(Log);
            string log = VerificaProcesso(1, errore);
            if (registro != _db.Registro() || utenti != _db.Utenti() || !UltimoEvento(log).Contains("caricate=0") ||
                (sorgente && (log.Contains("inizio scrittura") || !log.Contains("categoria=IntegritaSorgente"))))
                throw new InvalidDataException("Invarianza o fase di rifiuto errata per " + caso);
            Superato(caso, 1);
        }

        private void VerificaConsegna(string caso, string lotto, string prefisso, int lotti, string messaggio)
        {
            File.Delete(Log);
            string log = VerificaProcesso(0, messaggio);
            if (log.Contains("AVVISO solo_csv") == log.Contains("controllo=manifest"))
                throw new InvalidDataException("Diagnostica della modalità di consegna incoerente.");
            _db.VerificaCaricamento(lotto, prefisso, 100, lotti);
            VerificaPubblicazione(log, lotto, 100);
            Superato(caso, 0);
        }

        private static void CreaManifestOrigine(string file, string lotto, int record, int atteso)
        {
            var avvio = new ProcessStartInfo("pwsh",
                $"-NoProfile -NonInteractive -File Strumenti/Crea-ManifestCsv.ps1 -Csv \"{file}\" -Lotto {lotto} -RecordAttesi {record}")
            {
                UseShellExecute = false,
                RedirectStandardError = true
            };
            using var processo = Process.Start(avvio);
            var errori = processo.StandardError.ReadToEndAsync();
            if (!processo.WaitForExit(30000))
            {
                processo.Kill();
                throw new InvalidDataException("Timeout della preparazione del manifest.");
            }
            if (processo.ExitCode != atteso || (atteso == 1 && !errori.Result.Contains("Manifest non creato")))
                throw new InvalidDataException("Generazione o protezione dalla sovrascrittura del manifest errata.");
        }
    }
}
