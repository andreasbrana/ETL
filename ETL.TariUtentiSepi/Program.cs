using System;
using System.Text;
using ETL.TariUtentiSepi.Classi;

namespace it.pisa.comune.ambiente.sepi.ImportazioneUtenzeTari
{
    internal static class Program
    {
        private const int SUCCESSO = 0;
        private const int FALLIMENTO = 1;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            return Esegue(args, () => new Database(), (database, lotto) => new Utenze(database, lotto));
        }

        internal static int Esegue(string[] args, Func<IDatabase> creaDatabase,
            Func<IDatabase, string, IUtenze> creaUtenze, string fileConfigurazione = null)
        {
            Log.VisualizzaIntestazione();
            string argomenti = string.Join(" ", args).Trim();
            if (argomenti == "-?")
            {
                Log.VisualizzaHelp();
                return SUCCESSO;
            }

            if (argomenti != "-a" && argomenti != "-a -p")
            {
                Console.Error.WriteLine(argomenti.Length == 0 ? "Parametri non inseriti." : "Parametri non corretti.");
                Console.Error.WriteLine(Log.USO);
                return FALLIMENTO;
            }

            Log log = new(argomenti == "-a -p");
            EsitoImportazione? esito = null;
            string lotto = null;
            try
            {
                Configurazione configurazione = new(fileConfigurazione);
                if (!configurazione.VerificaFile())
                    throw new ErroreProcedura("File di configurazione non trovato.");
                if (!configurazione.Legge(out string errore))
                    throw new ErroreProcedura(errore ?? "Configurazione non valida.");

                log.Avvia(configurazione.NomeFileLog);
                int cardinalita;
                using (IDatabase database = creaDatabase())
                {
                    database.Configurazione = configurazione;
                    log.Registra("verifica database");
                    if (!database.Connette(out errore))
                        throw new ErroreProcedura(errore);

                    log.Registra("database disponibile");
                    Aggiornamenti aggiornamenti = new(database, log, creaUtenze);
                    (esito, lotto, cardinalita) = aggiornamenti.Importa();
                }

                // Segnalare il completamento solo dopo il rilascio del database.
                if (esito == EsitoImportazione.Importato)
                    log.Registra($"FINE AGGIORNAMENTO - {lotto} - righe riconciliate={cardinalita}");

                string messaggio = esito switch
                {
                    EsitoImportazione.Importato => "aggiornamento importato",
                    EsitoImportazione.GiaAcquisito => "lotto già acquisito, nessuna modifica",
                    _ => throw new ErroreProcedura("esito importazione sconosciuto")
                };
                log.Conclude($"CONCLUSIONE PROCEDURA - {messaggio} - {lotto}");
                return SUCCESSO;
            }
            catch (Exception eccezione)
            {
                string dettaglio = ErroreProcedura.Descrive(eccezione);
                if (esito == EsitoImportazione.Importato)
                    dettaglio = $"commit già confermato per il lotto {lotto} - {dettaglio}";

                log.SegnalaFallimento(dettaglio);
                return FALLIMENTO;
            }
        }
    }
}
