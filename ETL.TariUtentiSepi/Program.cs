using System;                         // Namespace principale
using System.IO;                      // Namespace per la gestione dei file
using System.Text;                    // Namespace per la gestione delle stringhe
using System.Text.RegularExpressions; // Namespace per le espressioni regolari
using System.Threading;               // Namespace per la gestione dei thread
using ETL.TariUtentiSepi.Classi; // Namespace delle classi del progetto

// Namespace principale del progetto
namespace it.pisa.comune.ambiente.sepi.ImportazioneUtenzeTari
{
    #region Classe Program
    /// <summary>
    /// Classe per l'importazione dei dati delle utenze Tari.
    /// </summary>
    internal class Program
    {
        #region Campi
        // Definisce le costanti
        private const int DURATA_SOSPENSIONE = 5000; // durata sospensione in millisecondi
        private const int FALLIMENTO = 1;            // codice uscita processo per fallimento
        private const int SUCCESSO = 0;              // codice uscita processo per successo

        // Dichiara i campi
        private Aggiornamenti _aggiornamenti = new();               // aggiornamenti dell'applicazione
        private readonly Configurazione _configurazione = new();    // configurazione dell'applicazione
        private IDatabase _database = new Database();               // database dell'applicazione
        private readonly Log _log = new();                          // log dell'applicazione
        private readonly string _indicatoreLancio;                  // carattere indicatore modo lancio
        // private readonly Odonimi _odonimi;                       // odonimi dell'applicazione
        private readonly Operazione _operazione;                    // operazione richiesta

        // Dichiara le proprietà

        // Enumerazione delle operazioni possibili
        private enum Operazione
        {
            aggiornamento = 0,
            aggiornamento_pianificato = 1,
            aggiornamento_con_pap = 2,
            aggiornamento_pianificato_con_pap = 3,
            help = 4
        }
        #endregion

        #region Metodi
        #region AvviaProcedura
        /// <summary>
        /// Avvia la procedura.
        /// </summary>
        private void AvviaProcedura()
        {
            // Visualizza il messaggio di "AVVIO PROCEDURA"
            _log.VisualizzaMessaggio("AVVIO PROCEDURA");

            // Aggiorna il file di log per "AVVIO PROCEDURA"
            _log.InserisceMessaggio("AVVIO PROCEDURA");
        }
        #endregion

        #region ConcludeProcedura
        /// <summary>
        /// Conclude la procedura.
        /// </summary>
        private void ConcludeProcedura()
        {
            // Visualizza il messaggio di "conclusione procedura"
            _log.VisualizzaMessaggio("CONCLUSIONE PROCEDURA");

            // Aggiorna il file di log per "conclusione procedura"
            _log.InserisceMessaggio("CONCLUSIONE PROCEDURA");

            // Visualizza una riga divisoria
            _log.VisualizzaRigaDivisoria();

            // Aggiorna il file di log con riga divisoria
            _log.InserisceRigaDivisoria(_configurazione.NomeFileLog);
        }
        #endregion

        #region ImportaAggiornamento
        /// <summary>
        /// Importa l'aggiornamento.
        /// </summary>
        private void ImportaAggiornamento()
        {
            // Visualizza il messaggio di "ricerca  aggiornamento".
            _log.VisualizzaMessaggio("ricerca  aggiornamento");

            // Aggiorna il file di log per "ricerca  aggiornamento".
            _log.InserisceMessaggio("ricerca  aggiornamento");

            // Nel caso in cui c'è almeno un aggiornamento disponibile.
            if (string.IsNullOrEmpty(_aggiornamenti.UltimoAggiornamentoDisponibile))
            {
                // Visualizza il messaggio di "nessun aggiornamento disponibile".
                _log.VisualizzaMessaggio("nessun   aggiornamento disponibile");

                // Aggiorna il file di log per "nessun aggiornamento disponibile".
                _log.InserisceMessaggio("nessun   aggiornamento disponibile");
            }
            //
            else
            {
                // Nel caso in cui l'operazione di aggiornamento fallisca
                if (!_aggiornamenti.Importa())
                {
                    // Visualizza il messaggio di "arresto aggiornamento"
                    _log.VisualizzaMessaggio("ARRESTO AGGIORNAMENTO");

                    // Aggiorna il file di log per "arresto aggiornamento"
                    _log.InserisceMessaggio("ARRESTO AGGIORNAMENTO");
                }
            }
        }
        #endregion

        #region LeggeFileConfigurazione
        /// <summary>
        /// Legge il file di configurazione.
        /// </summary>
        private void LeggeFileConfigurazione()
        {
            // Se la configurazione non è leggibile
            if (!_configurazione.Legge(out string errore))
            {
                // Visualizza un messaggio di avviso sulla console
                Log.VisualizzaAvviso($"{errore}");

                // Sospende l'esecuzione del programma per breve durata
                Thread.Sleep(DURATA_SOSPENSIONE);

                // Esce dal programma
                Environment.Exit(FALLIMENTO);
            }
        }
        #endregion

        #region Main
        /// <summary>
        /// Punto di ingresso dell'applicazione.
        /// </summary>
        /// <param name="args">Argomenti passati alla procedura.</param>
        static void Main(string[] args)
        {
            // Dichiara la variabile locale per operazione richiesta
            Operazione operazione;

            // Imposta l'output della console su UTF-8
            Console.OutputEncoding = Encoding.UTF8;

            // Combina gli argomenti in un'unica stringa
            string argomenti = string.Join(" ", args);

            // Assegna il pattern per validare la sequenza di argomenti
            string pattern = @"^\s*((-a)|(-a -p)|(-a -pap)|(-a -p -pap)|(-\?))\s*$";

            // Verifica la corrispondenza
            Match corrispondenza = Regex.Match(argomenti, pattern);

            // Nel caso che la corrispondenza degli argomenti non sia verificata
            if (!corrispondenza.Success)
            {
                // Visualizza l'intestazione sulla console
                Log.VisualizzaIntestazione();

                // Se gli argomenti sono nulli o vuoti
                if (String.IsNullOrEmpty(argomenti))
                {
                    // Visualizza un messaggio di errore per argomenti non inseriti
                    Log.VisualizzaAvviso($"Parametri non inseriti.\nUsa: ImportazioneUtenzeTari [-a[ -p][ -pap]] [-?]");
                }
                // Se gli argomenti non sono corretti
                else
                {
                    // Visualizza un messaggio di errore per argomenti non corretti
                    Log.VisualizzaAvviso($"Parametri \"{argomenti}\" non corretti.\nUsa: ImportazioneUtenzeTari [-a[ -p][ -pap]] [-?]");

                }

                // Esce dal programma
                Environment.Exit(FALLIMENTO);
            }

            // Verifica l'operazione richiesta
            if (corrispondenza.Groups[2].Success)          // -a
                operazione = Operazione.aggiornamento;
            else if (corrispondenza.Groups[3].Success)     // -a -p
                operazione = Operazione.aggiornamento_pianificato;
            else if (corrispondenza.Groups[4].Success)     // -a -pap
                operazione = Operazione.aggiornamento_con_pap;
            else if (corrispondenza.Groups[5].Success)     // -a -p -pap
                operazione = Operazione.aggiornamento_pianificato_con_pap;
            else if (corrispondenza.Groups[6].Success)     // -?
                operazione = Operazione.help;
            else
                throw new ArgumentNullException("Nessuna operazione valida selezionata.");

            // Nel caso che sia richiesto l'help
            if (operazione == Operazione.help)
            {
                // Visualizza l'intestazione sulla console 
                Log.VisualizzaIntestazione();

                // Visualizza l'help
                Log.VisualizzaHelp();

                // Esce dal programma
                Environment.Exit(SUCCESSO);
            }

            // Richiama il costruttore della classe
            new Program(operazione);
        }
        #endregion

        #region Costruttore
        /// <summary>
        /// Costruttore della classe
        /// </summary>
        /// <param name="operazione"></param>
        private Program(Operazione operazione)
        {
            // Visualizza l'intestazione sulla console.
            Log.VisualizzaIntestazione();

            // Assegna l'operazione richiesta.
            _operazione = operazione;

            // Assegna il carattere indicatore del modo di lancio.
            _indicatoreLancio = (operazione == Operazione.aggiornamento_pianificato ||
                                 operazione == Operazione.aggiornamento_pianificato_con_pap)
                                ? Log.OPERAZIONE_PIANIFICATA
                                : Log.OPERAZIONE_NON_PIANIFICATA;

            // Assegna l'indicatore di lancio all'oggetto log
            _log.IndicatoreLancio = _indicatoreLancio;

            // Verifica la presenza del file di configurazione.
            VerificaFileConfigurazione();

            // Legge la configurazione.
            LeggeFileConfigurazione();

            // Assegna il nome del file di log all'oggetto log
            _log.NomeFile = _configurazione.NomeFileLog;

            // Verifica il file di log
            VerificaFileLog();

            // Avvia la procedura.
            AvviaProcedura();

            // Verifica il database.
            VerificaDatabase();

            // Istanzia l'oggetto odonimi
            // _odonimi = new(_configurazione, _database);

            // Assegna la configurazione all'oggetto aggiornamenti
            _aggiornamenti.Configurazione = _configurazione;

            // Assegna il database all'oggetto aggiornamenti
            _aggiornamenti.Database = _database;

            // Assegna l'indicatore di lancio all'oggetto aggiornamenti
            _aggiornamenti.IndicatoreLancio = _indicatoreLancio;

            // Assegna il log all'oggetto aggiornamenti
            _aggiornamenti.Log = _log;

            /*
            // Assegna gli odonimi all'oggetto aggiornamenti
            _aggiornamenti.Odonimi = new Odonimi(_configurazione, _database);
            */

            // ----------------------------------------------------

            // Verifica la cartella degli aggiornamenti.
            VerificaCartellaAggiornamenti();

            // Importa l'aggiornamento.
            ImportaAggiornamento();

            // Conclude la procedura.
            ConcludeProcedura();
        }
        #endregion

        #region VerificaCartellaAggiornamenti
        /// <summary>
        /// Verifica la cartella degli aggiornamenti.
        /// </summary>
        private void VerificaCartellaAggiornamenti()
        {
            // Visualizza il messaggio di "verifica cartella aggiornamenti"
            _log.VisualizzaMessaggio("verifica cartella aggiornamenti");

            // Aggiorna il file di log per "verifica cartella aggiornamenti"
            _log.InserisceMessaggio("verifica cartella aggiornamenti");

            // Verifica la disponibilià della cartella degli aggiornamenti
            if (!_aggiornamenti.VerificaCartella(out string errore))
            {
                // Visualizza il messaggio di errore
                _log.VisualizzaMessaggio(errore);

                // Aggiorna il file di log con il messaggio di avviso
                _log.InserisceMessaggio(errore);

                // Visualizza il messaggio di "FALLIMENTO PROCEDURA"
                _log.VisualizzaMessaggio("FALLIMENTO PROCEDURA");

                // Aggiorna il file di log per "FALLIMENTO PROCEDURA"
                _log.InserisceMessaggio("FALLIMENTO PROCEDURA");

                // Visualizza una riga divisoria
                _log.VisualizzaRigaDivisoria();

                // Aggiorna il file di log con riga divisoria
                _log.InserisceRigaDivisoria(_configurazione.NomeFileLog);

                // Rilascia le risorse impegnate dall'oggetto aggiornamenti
                _aggiornamenti = null;

                // Sospende l'esecuzione del programma per breve durata
                Thread.Sleep(DURATA_SOSPENSIONE);

                // Esce dal programma
                Environment.Exit(FALLIMENTO);
            }

            // Visualizza il messaggio di "cartella aggiornamenti disponibile"
            _log.VisualizzaMessaggio("cartella aggiornamenti disponibile");

            // Aggiorna il file di log per "cartella aggiornamenti disponibile"
            _log.InserisceMessaggio("cartella aggiornamenti disponibile");
        }
        #endregion

        #region VerificaDatabase
        /// <summary>
        /// Verifica in database.
        /// </summary>
        private void VerificaDatabase()
        {
            // Visualizza il messaggio di "verifica database"
            _log.VisualizzaMessaggio("verifica database");

            // Aggiorna il file di log per "verifica database"
            _log.InserisceMessaggio("verifica database");

            // Assegna la configurazione all'oggetto database
            _database.Configurazione = _configurazione;

            // Assegna la proprietà Pap all'oggetto database in base all'operazione richiesta
            _database.Pap = _operazione == Operazione.aggiornamento_con_pap || _operazione == Operazione.aggiornamento_pianificato_con_pap;

            // Connette il database
            if (!_database.Connette(out string errore))
            {
                // Visualizza il messaggio di errore
                _log.VisualizzaMessaggio(errore);

                // Aggiorna il file di log con il messaggio di avviso
                _log.InserisceMessaggio(errore);

                // Visualizza il messaggio di "FALLIMENTO PROCEDURA"
                _log.VisualizzaMessaggio("FALLIMENTO PROCEDURA");

                // Aggiorna il file di log per "FALLIMENTO PROCEDURA"
                _log.InserisceMessaggio("FALLIMENTO PROCEDURA");

                // Visualizza una riga divisoria
                _log.VisualizzaRigaDivisoria();

                _log.InserisceRigaDivisoria(_configurazione.NomeFileLog);

                // Rilascia le risorse impegnate dall'oggetto database
                _database = null;

                // Sospende l'esecuzione del programma per breve durata
                Thread.Sleep(DURATA_SOSPENSIONE);

                // Esce dal programma
                Environment.Exit(FALLIMENTO);
            }

            // Visualizza il messaggio di "database disponibile"
            _log.VisualizzaMessaggio("database disponibile");

            // Aggiorna il file di log per "database disponibile"
            _log.InserisceMessaggio("database disponibile");
        }
        #endregion

        #region VerificaFileConfigurazione
        /// <summary>
        /// Verifica la presenza del file di configurazione.
        /// </summary>
        private void VerificaFileConfigurazione()
        {
            // Nel caso in cui il file di configurazione non sia trovato
            if (!_configurazione.VerificaFile())
            {
                // Visualizza un messaggio di avviso sulla console
                Log.VisualizzaAvviso("File di configurazione non trovato.");

                // Sospende l'esecuzione del programma per breve durata
                Thread.Sleep(DURATA_SOSPENSIONE);

                // Esce dal programma
                Environment.Exit(FALLIMENTO);
            }
        }
        #endregion

        #region VerificaFileLog
        /// <summary>
        /// Verifica il file di log.
        /// </summary>
        private void VerificaFileLog()
        {
            // Nel caso in cui il file di log non sia trovato
            if (!File.Exists(_configurazione.NomeFileLog))
            {
                // Crea il file di log e nel caso in cui l'operazione fallisce
                if (!Log.CreaFile(_configurazione.NomeFileLog, out string errore))
                {
                    // Visualizza il messaggio di errore sulla console
                    Log.VisualizzaAvviso(errore);

                    // Sospende l'esecuzione del programma per breve durata
                    Thread.Sleep(DURATA_SOSPENSIONE);

                    // Esce dal programma
                    Environment.Exit(FALLIMENTO);
                }
                // Nel caso in cui sia creato un nuovo file di log
                else
                {
                    // Aggiorna il file di log con l'intestazione
                    if (!_log.InserisceIntestazione())
                    {
                        // Esce dal programma
                        Environment.Exit(FALLIMENTO);
                    }

                    // Aggiorna il file di log con "creazione file log"
                    if (!_log.InserisceMessaggio("creazione file log"))
                    {
                        // Esce dal programma
                        Environment.Exit(FALLIMENTO);
                    }
                    // Nel caso in cui il file di log è aggiornato con il messaggio di creazione
                    else
                    {
                        // Visualizza il messaggio di "creazione file log"
                        _log.VisualizzaMessaggio("creazione file log");

                        // Visualizza riga divisoria
                        _log.VisualizzaRigaDivisoria();

                        // Aggiorna il file di log con una riga divisoria
                        _log.InserisceRigaDivisoria(_configurazione.NomeFileLog);
                    }
                }
            }
        }
        #endregion
        #endregion
    }
    #endregion
}