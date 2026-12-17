using System;    // Namespace per la gestione delle eccezioni
using System.IO; // Namespace per la gestione dei file

//
namespace ETL.TariUtentiSepi.Classi
{
    /// <summary>
    /// Classe per la gestione del log.
    /// </summary>
    internal class Log 
    {
        // Definisce le costanti
        private const string HELP =
$@"Importa i dati delle utenze Tari tramesse da SEPi.
Usa: ImportazioneUtenzeTari [-a[ -p] [-pap] [-?]
  -a   Aggiorna la base dati
  -p   Indica un aggiornamento pianificato
  -pap Aggiorna anche il campo della raccolta domiciliare
  -?   Visualizza questa guida";

        private const string INTESTAZIONE =
$@"++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
++                                                                  ++
++                          Comune di Pisa                          ++
++                         Ufficio Ambiente                         ++
++                                                                  ++
++                     Importazione Utenze Tari                     ++
++                              v.1.1                               ++
++                                                                  ++
++                 Copyright © 2026 - Andrea Sbrana                 ++
++                                                                  ++
++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++";     // intestazione
        public const string OPERAZIONE_PIANIFICATA = "P";                    // carattere identificativo operazione pianificata
        public const string OPERAZIONE_NON_PIANIFICATA = " ";                // carattere identificativo operazione non pianificata
        public static readonly string RIGA_DIVISORIA = new('+', 70);         // riga divisoria
        public static readonly string RITORNO_A_CAPO = Environment.NewLine;  // ritorno a capo

        /// <summary>
        /// Proprietà indicatore di lancio.
        /// </summary>
        public string IndicatoreLancio
        {
            // Restituisce l'indicatore di lancio
            get;

            // Imposta l'indicatore di lancio
            set;
        }

        /// <summary>
        /// Proprietà nome file di log.
        /// </summary>
        public string NomeFile
        {
            // Restituisce il nome del file di log
            get;

            // Imposta il nome del file di log
            set;
        }

        /// <summary>
        /// Crea un nuovo file di log.
        /// </summary>
        /// <param name="file">Il file di log.</param>
        /// <param name="errore">Il messaggio di errore.</param>
        /// <returns>True se l'operazione ha avuto successo, altrimenti false.</returns>
        public static bool CreaFile(string file, out string errore)
        {
            // Inizia il blocco try-catch per gestire eventuali eccezioni
            try
            {
                // Crea un nuovo file di log vuoto
                File.WriteAllText(file, string.Empty);

                // Assegna un messaggio di errore nullo
                errore = null;

                // Restuisce un esito positivo
                return true;
            }
            // Gestisce eventuali eccezioni
            catch (Exception eccezione)
            {
                // Assegna il messaggio di errore
                errore = $"File di log non creato ({eccezione.Message})";

                // Restituisce un esito negativo
                return false;
            }
        }

        /// <summary>
        /// Inserisce l'intestazione nel file di log.
        /// </summary>
        /// <returns>True se l'operazione ha avuto successo, altrimenti false.</returns></returns>
        public bool InserisceIntestazione()
        {
            // Inizia il blocco try-catch per gestire eventuali eccezioni
            try
            {
                // Accoda l'intestazione al file di log
                File.AppendAllText(NomeFile, INTESTAZIONE + RITORNO_A_CAPO);

                // Restuisce un esito positivo
                return true;
            }
            // Gestisce eventuali eccezioni
            catch
            {
                // Restituisce un esito negativo in caso di eccezione
                return false;
            }
        }

        /// <summary>
        /// Inserisce un messaggio nel file di log.
        /// </summary>
        /// <param name="messaggio">Il messaggio di log.</param>
        /// <returns>True se l'operazione ha avuto successo.In caso contrario, false.</returns>
        public bool InserisceMessaggio(string messaggio)
        {
            // Inizia il blocco try-catch per gestire eventuali eccezioni
            try
            {
                // Ottiene la data e l'ora correnti
                DateTime dataOra = DateTime.Now;

                // Formatta la data e l'ora correnti nel formato desiderato
                string dataOraFormattata = dataOra.ToString("dd/MM/yyyy HH:mm:ss");

                // Assegna il messaggio di log
                messaggio = $"{dataOraFormattata} |{IndicatoreLancio}| {messaggio}";

                // Accoda il valore del argomento "strMlg" al file di log
                File.AppendAllText(NomeFile, messaggio + RITORNO_A_CAPO);

                // Restuisce un esito positivo
                return true;
            }
            // Gestisce eventuali eccezioni
            catch
            {
                // Restituisce un esito negativo
                return false;
            }
        }

        /// <summary>
        /// Inserisce una riga divisoria nel file di log.
        /// </summary>
        /// <param name="strNfl">Il percorso del file di log.</param>
        /// <returns>True se l'operazione ha avuto successo, altrimenti false.</returns>
        public bool InserisceRigaDivisoria(string strNfl)
        {
            // Inizia il blocco try-catch per gestire eventuali eccezioni
            try
            {
                // Accoda una riga divisoria al file di log
                File.AppendAllText(strNfl, RIGA_DIVISORIA + RITORNO_A_CAPO);

                // Restuisce un esito positivo
                return true;
            }
            // Gestisce eventuali eccezioni
            catch
            {
                // Restituisce un esito negativo in caso di eccezione
                return false;
            }
        }

        /// <summary>
        /// Costruttore della classe Log.
        /// </summary>
        public Log()
        {
            // Costruttore vuoto
        }

        /// <summary>
        /// Visualizza un messaggio di avviso in console.
        /// </summary>
        /// <param name="strAvv">Il messaggio di avviso.</param>
        public static void VisualizzaAvviso(string strAvv)
        {
            // Visualizza l'avviso
            Console.WriteLine(strAvv);
        }

        /// <summary>
        /// Visualizza la guida sulla console.
        /// </summary>
        public static void VisualizzaHelp()
        {
            // Visualizza l'help          
            Console.WriteLine(HELP);
        }

        /// <summary>
        /// Visualizza l'intestazione in console.
        /// </summary>
        public static void VisualizzaIntestazione()
        {
            // Visualizza l'intestazione
            Console.WriteLine(INTESTAZIONE);
        }

        /// <summary>
        /// Visualizza un messaggio di log in console.
        /// </summary>
        public void VisualizzaMessaggio(string messaggio)
        {
            // Ottiene la data e l'ora correnti
            DateTime dataOra = DateTime.Now;

            // Formatta la data e l'ora correnti nel formato desiderato
            string dataOraFormattata = dataOra.ToString("dd/MM/yyyy HH:mm:ss");

            // Assegna il messaggio di log
            messaggio = $"{dataOraFormattata} |{IndicatoreLancio}| {messaggio}";

            // Visualizza il messaggio di log
            Console.WriteLine(messaggio);
        }

        /// <summary>
        /// Visualizza una riga divisoria in console.
        /// </summary>
        public void VisualizzaRigaDivisoria()
        {
            // Visualizza una riga divisoria
            Console.WriteLine(RIGA_DIVISORIA);
        }

        /// <summary>
        /// Visualizza un ritorno a capo in console.
        /// </summary>
        public static void VisualizzaRitornoACapo()
        {
            // Visualizza un ritorno a capo
            Console.WriteLine();
        }
    }
}
