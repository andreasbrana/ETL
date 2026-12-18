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
            return Esegue(args, () => new Database(), (database, lotto, esecuzione) => new Utenze(database, lotto, esecuzione));
        }

        internal static int Esegue(string[] args, Func<IDatabase> creaDatabase,
            Func<IDatabase, string, Esecuzione, IUtenze> creaUtenze, string fileConfigurazione = null)
        {
            Log.VisualizzaIntestazione();
            string argomenti = string.Join(" ", args).Trim();
            if (argomenti == "-?")
            {
                Log.VisualizzaHelp();
                return SUCCESSO;
            }

            Log log = new(argomenti == "-a -p");
            Esecuzione esecuzione = log.Esecuzione;
            if (argomenti != "-a" && argomenti != "-a -p")
            {
                log.SegnalaFallimento(argomenti.Length == 0 ? "Parametri non inseriti." : "Parametri non corretti.",
                    nameof(Fase.Argomenti));
                Console.Error.WriteLine(Log.USO);
                return FALLIMENTO;
            }

            EsitoImportazione? esito = null;
            string lotto = null;
            try
            {
                esecuzione.Fase = Fase.Configurazione;
                Configurazione configurazione = new(fileConfigurazione);
                if (!configurazione.VerificaFile())
                    throw new ErroreProcedura("File di configurazione non trovato.");
                if (!configurazione.Legge(out string errore))
                    throw new ErroreProcedura(errore ?? "Configurazione non valida.");

                log.Avvia(configurazione.NomeFileLog);
                int cardinalita;
                log.Registra("verifica database");
                esecuzione.Fase = Fase.Connessione;
                using (IDatabase database = creaDatabase())
                {
                    database.Configurazione = configurazione;
                    if (!database.Connette(out errore))
                        throw new ErroreProcedura(errore);

                    log.Registra("database disponibile");
                    Aggiornamenti aggiornamenti = new(database, log, creaUtenze);
                    (esito, lotto, cardinalita) = aggiornamenti.Importa();
                    esecuzione.Caricate = cardinalita;
                    esecuzione.Fase = Fase.Rilascio;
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

                log.SegnalaFallimento(dettaglio, esecuzione.Categoria(eccezione));
                return FALLIMENTO;
            }
        }
    }
}
