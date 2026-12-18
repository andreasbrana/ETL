using System;               // Namespace per le classi base del framework
using System.IO;            // Namespace per la gestione dei file
using System.Globalization; // Conversioni indipendenti dalla cultura
using System.Text;           // Codifica del flusso CSV

// Namespace delle classi del progetto
namespace ETL.TariUtentiSepi.Classi
{
    internal class Configurazione : IConfigurazione
    {
        // Nome del file di configurazione
        private readonly string _nomeFileConfigurazione;

        // Nome del file di log
        private string _nomeFileLog;

        // Percorso dei files di aggiornamento
        private string _percorsoFilesAggiornamento;

        // Prefisso dei files di aggiornamento
        private string _prefissoFilesAggiornamento;

        // Suffisso dei files di aggiornamento
        private string _suffissoFilesAggiornamento;

        // Estensione dei files di aggiornamento
        private string _estensioneFilesAggiornamento;

        // Separatore colonne dei files CSV di aggiornamento
        private string _separatoreCsv;

        // Codifica dichiarata dal produttore del flusso; nessun rilevamento automatico.
        private Encoding _codificaCsv;

        // Convenzione relativa all'unico separatore terminale di ogni riga CSV.
        private bool _separatoreTerminaleCsv;

        // Percentuale massima di riduzione consentita (null: controllo disabilitato).
        private decimal? _riduzioneMassimaCardinalitaPercentuale;

        // Hash della struttura delle tabelle Tari
        // private string _hashTari;

        // Hash della struttura della tabella stradario
        // private string _hashStradario;

        // Nome del database
        private string _nomeDatabase;

        // Schema Tari
        private string _schemaTari;

        // Schema Stradario
        // private string _schemaStradario;

        // Server del database
        private string _serverDatabase;

        // Utente del database
        private string _utenteDatabase;

        // Password del database
        private string _passwordDatabase;

        // Soglia distanza Jaro-Winkler
        // private double _sogliaDistanzaJaroWinkler;

        // Soglia punteggio Fuzzy
        // private int _sogliaPunteggioFuzzy;

        // Proprietà nome file di configurazione
        public string NomeFileConfigurazione
        {
            get => _nomeFileConfigurazione;
        }

        // Proprietà nome file di log
        public string NomeFileLog
        {
            get => _nomeFileLog;
        }

        // Proprietà percorso files di aggiornamento
        public string PercorsoFilesAggiornamento
        {
            get => _percorsoFilesAggiornamento;
        }

        // Proprietà prefisso files di aggiornamento
        public string PrefissoFilesAggiornamento
        {
            get => _prefissoFilesAggiornamento;
        }

        // Proprietà suffisso files di aggiornamento
        public string SuffissoFilesAggiornamento
        {
            get => _suffissoFilesAggiornamento;
        }

        // Proprietà estensione files di aggiornamento
        public string EstensioneFilesAggiornamento
        {
            get => _estensioneFilesAggiornamento;
        }

        // Proprietà separatore colonne files CSV di aggiornamento
        public string SeparatoreCsv
        {
            get => _separatoreCsv;
        }

        /// <summary>
        /// Codifica CSV dichiarata esplicitamente, con fallback di errore.
        /// </summary>
        public Encoding CodificaCsv => _codificaCsv;

        /// <summary>
        /// Indica se intestazione e record devono terminare con il separatore CSV.
        /// </summary>
        public bool SeparatoreTerminaleCsv => _separatoreTerminaleCsv;

        /// <summary>
        /// Riduzione massima percentuale della cardinalità rispetto all'ultimo snapshot.
        /// Null disabilita esclusivamente il controllo percentuale.
        /// </summary>
        public decimal? RiduzioneMassimaCardinalitaPercentuale => _riduzioneMassimaCardinalitaPercentuale;

        // Proprietà schema Tari
        public string SchemaTari
        {
            get => _schemaTari;
        }

        // Proprietà schema stradario
        //public string SchemaStradario
        //{
        //    get => _schemaStradario;
        //}

        // Proprietà hash Tari
        //public string HashTari
        //{
        //    get => _hashTari;
        //}

        // Proprietà hash stradario
        //public string HashStradario
        //{
        //    get => _hashStradario;
        //}

        // Proprietà soglia distanza Jaro-Winkler
        //public double SogliaDistanzaJaroWinkler
        //{
        //    get => _sogliaDistanzaJaroWinkler;
        //}

        // Proprietà soglia distanza Jaro-Winkler.
        //public int SogliaPunteggioFuzzy
        //{
        //    get => _sogliaPunteggioFuzzy;
        //}

        // Proprietà Stringa di connessione al database.
        public string StringaConnessioneDatabase
        {
            get => $"Data Source={_serverDatabase};Initial Catalog={_nomeDatabase};User ID={_utenteDatabase};Password={_passwordDatabase}";
        }

        /// <summary>
        /// Costruttore della classe Configurazione.
        /// </summary>
        public Configurazione(string nomeFileConfigurazione = null)
        {
            _nomeFileConfigurazione = nomeFileConfigurazione ?? OttieneNomeFile();
        }

        /// <summary>
        /// Legge i parametri di configurazione dal file di configurazione.
        /// </summary>
        /// <param name="errore">Messaggio di errore</param></param>
        /// <returns>True se la lettura è avvenuta con successo, altrimenti false.</returns>
        public bool Legge(out string errore)
        {
            // Prova a leggere i parametri dal file di configurazione
            try
            {
                #region Nome File Log
                // Ottiene il nome del file di log
                _nomeFileLog = OttieneParametro("LOG", "file", out errore);

                // Se il nome del file di log è vuoto
                if (string.IsNullOrWhiteSpace(_nomeFileLog))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Percorso Files Aggiornamento
                // Ottiene il percorso dei files di aggiornamento
                _percorsoFilesAggiornamento = OttieneParametro("AGGIORNAMENTI", "percorso", out errore);

                // Se il percorso dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_percorsoFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Prefisso Files Aggiornamento
                // Ottiene il prefisso dei files di aggiornamento
                _prefissoFilesAggiornamento = OttieneParametro("AGGIORNAMENTI", "prefisso", out errore);

                // Se il prefisso dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_prefissoFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Suffisso Files Aggiornamento
                // Ottiene il suffisso dei files di aggiornamento
                _suffissoFilesAggiornamento = OttieneParametro("AGGIORNAMENTI", "suffisso", out errore);

                // Se il suffisso dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_suffissoFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Estensione Files Aggiornamento
                // Ottiene l'estensione dei files di aggiornamento
                _estensioneFilesAggiornamento = OttieneParametro("AGGIORNAMENTI", "estensione", out errore);

                // Se l'estensione dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_estensioneFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Separatore CSV Files Aggiornamento
                // Ottiene il separatore delle colonne dei files CSV di aggiornamento
                _separatoreCsv = OttieneParametro("AGGIORNAMENTI", "separatore_csv", out errore);

                // Se il separatore delle colonne dei files CSV di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_separatoreCsv))
                {
                    // Restituisce un esito negativo
                    return false;
                }

                // Se il separatore delle colonne dei files CSV di aggiornamento non è un singolo carattere
                if (_separatoreCsv.Length != 1)
                {
                    errore = "Il parametro AGGIORNAMENTI-separatore_csv deve contenere un solo carattere.";
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Formato esplicito del CSV (P0.03-bis)
                string codifica = OttieneParametro("AGGIORNAMENTI", "codifica_csv", out errore);
                if (errore != null)
                    return false;

                if (!ProvaInterpretaCodificaCsv(codifica, out _codificaCsv))
                {
                    errore = "Parametro AGGIORNAMENTI-codifica_csv non valido (atteso windows-1252 o utf-8).";
                    return false;
                }

                string terminale = OttieneParametro("AGGIORNAMENTI", "separatore_terminale_csv", out errore);
                if (errore != null)
                    return false;

                if (!bool.TryParse(terminale, out _separatoreTerminaleCsv))
                {
                    errore = "Parametro AGGIORNAMENTI-separatore_terminale_csv non valido (atteso true o false).";
                    return false;
                }
                #endregion

                #region Riduzione massima della cardinalità
                string soglia = OttieneParametro("AGGIORNAMENTI",
                    "riduzione_massima_cardinalita_percentuale", out errore, obbligatorio: false);

                // Un errore di lettura non deve essere scambiato per un parametro assente.
                if (errore != null)
                    return false;

                if (!ProvaInterpretaSogliaCardinalita(soglia, out _riduzioneMassimaCardinalitaPercentuale))
                {
                    errore = "Parametro AGGIORNAMENTI-riduzione_massima_cardinalita_percentuale non valido (atteso un numero tra 0 e 100, con punto decimale).";
                    return false;
                }
                #endregion

                #region Server Database
                // Ottiene il server del database
                _serverDatabase = OttieneParametro("DATABASE", "server", out errore);

                // Se il server del database è vuoto
                if (string.IsNullOrWhiteSpace(_serverDatabase))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Nome Database
                // Ottiene il nome del database
                _nomeDatabase = OttieneParametro("DATABASE", "nome", out errore);

                // Se il server del database è vuoto
                if (string.IsNullOrWhiteSpace(_nomeDatabase))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Schema Tari
                // Ottiene lo schema del database Tari
                _schemaTari = OttieneParametro("DATABASE", "schema", out errore);

                // Se lo schema del database Tari è vuoto
                if (string.IsNullOrWhiteSpace(_schemaTari))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                //#region Schema Stradario
                //// Ottiene lo schema del database della tabella stradario
                //_schemaStradario = OttieneParametro("DATABASE", "schema_stradario", out errore);

                //// Se lo schema del database della tabella stradario è vuoto
                //if (string.IsNullOrWhiteSpace(_schemaStradario))
                //{
                //    // Restituisce un esito negativo
                //    return false;
                //}
                //#endregion

                //#region Hash Tari
                //// Ottiene l'hash della struttura delle tabelle Tari
                //_hashTari = OttieneParametro("DATABASE", "hash_tari", out errore);

                //// Se l'hash della struttura delle tabelle Tari è vuoto
                //if (string.IsNullOrWhiteSpace(_hashTari))
                //{
                //    // Restituisce un esito negativo
                //    return false;
                //}
                //#endregion

                //#region Hash Stradario
                //// Ottiene l'hash della struttura della tabella stradario
                //_hashStradario = OttieneParametro("DATABASE", "hash_stradario", out errore);

                //// Se l'hash della struttura della tabella stradario è vuoto
                //if (string.IsNullOrWhiteSpace(_hashStradario))
                //{
                //    // Restituisce un esito negativo
                //    return false;
                //}
                //#endregion

                #region Utente Database
                // Ottiene l'utente del database
                _utenteDatabase = OttieneParametro("DATABASE", "utente", out errore);

                // Se l'utente del database è vuoto
                if (string.IsNullOrWhiteSpace(_utenteDatabase))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Password Database
                // Ottiene la password del database
                _passwordDatabase = OttieneParametro("DATABASE", "password", out errore);

                // Se la password del database è vuota
                if (string.IsNullOrWhiteSpace(_passwordDatabase))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                //#region Soglia Distanza Jaro-Winkler
                //// Ottiene la soglia della distanza Jaro-Winkler
                //string sogliaDistanzaJaroWinkler = OttieneParametro("NORMALIZZAZIONE", "Jaro-Winkler", out errore);

                //// Se la soglia della distanza Jaro-Winkler è vuota
                //if (string.IsNullOrWhiteSpace(sogliaDistanzaJaroWinkler))
                //{
                //    // Restituisce un esito negativo
                //    return false;
                //}

                //// Se la soglia della distanza Jaro-Winkler non è un numero decimale
                //if (!double.TryParse(sogliaDistanzaJaroWinkler, NumberStyles.Any, CultureInfo.InvariantCulture, out _sogliaDistanzaJaroWinkler))
                //{
                //    // Imposta il messaggio di errore
                //    errore = "Parametro di configurazione \"NORMALIZZAZIONE-Jaro-Winkler\" non corretto.";

                //    // Restituisce un esito negativo
                //    return false;
                //}

                //// Se la soglia della distanza Jaro-Winkler non è compresa tra 0 e 1
                //if (!(_sogliaDistanzaJaroWinkler > 0 && _sogliaDistanzaJaroWinkler < 1))
                //{
                //    // Imposta il messaggio di errore
                //    errore = "Parametro di configurazione \"NORMALIZZAZIONE-Jaro-Winkler\" non corretto.";

                //    // Restituisce un esito negativo
                //    return false;
                //}
                //#endregion

                //#region Soglia Punteggio Fuzzy
                //// Ottiene la soglia del punteggio Fuzzy
                //string sogliaPunteggioFuzzy = OttieneParametro("NORMALIZZAZIONE", "Fuzzy", out errore);

                //// Se la soglia del punteggio Fuzzy è vuota
                //if (string.IsNullOrWhiteSpace(sogliaPunteggioFuzzy))
                //{
                //    // Restituisce un esito negativo
                //    return false;
                //}

                //// Se la soglia del punteggio Fuzzy non è un numero intero
                //if (!int.TryParse(sogliaPunteggioFuzzy, NumberStyles.Any, CultureInfo.InvariantCulture, out _sogliaPunteggioFuzzy))
                //{
                //    // Imposta il messaggio di errore
                //    errore = "Parametro di configurazione \"NORMALIZZAZIONE-Fuzzy\" non corretto.";

                //    // Restituisce un esito negativo
                //    return false;
                //}

                //// Se la soglia del punteggio Fuzzy non è compresa tra 0 e 100
                //if (!(_sogliaPunteggioFuzzy > 0 && _sogliaPunteggioFuzzy < 100))
                //{
                //    // Imposta il messaggio di errore
                //    errore = "Parametro di configurazione \"NORMALIZZAZIONE-Fuzzy\" non corretto.";

                //    // Restituisce un esito negativo
                //    return false;
                //}
                //#endregion

                // Imposta come messaggio di errore una stringa vuota
                errore = string.Empty;

                // Restituisce un esito positivo
                return true;
            }
            // Se si verifica un'eccezione
            catch (Exception eccezione)
            {
                // Imposta il messaggio di errore
                errore = $"Errore lettura configurazione ({eccezione.GetType().Name})";

                // Restituisce un esito negativo
                return false;
            }
        }

        /// <summary>
        /// Ottiene il nome completo del file di configurazione.
        /// </summary>
        /// <returns>Il nome completo del file di configurazione.</returns>
        private string OttieneNomeFile()
        {
            // Definice le costanti locali
            const string ESTENSIONE_FILE_CONFIGURAZIONE = "ini"; 

            // Ottiene il nome completo dell'eseguibile corrente e lo assegna alla variabile stringa "nomeEseguiguibileCorrente".
            string nomeEseguiguibileCorrente = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;

            // Sostituisce l'estenione dell'eseguibile corrente con l'estensione "ini" e assegna il nuovo nome alla variabile stringa "nomeFileConfigurazione".
            string nomeFileConfigurazione = System.IO.Path.ChangeExtension(nomeEseguiguibileCorrente, ESTENSIONE_FILE_CONFIGURAZIONE);

            // Restituisce il nome completo del file di configurazione.
            return nomeFileConfigurazione;
        }

        /// <summary>
        /// Ottiene il valore del parametro presente nel file di configurazione.
        /// </summary>
        /// <param name="sezione">Sezione da cercare nel file di configurazione</param>
        /// <param name="parametro">Parametro il cui valore deve essere restituito</param>
        /// <param name="errore">Messaggio di errore</param>
        /// <returns>Una stringa nulla se il parametro non esiste, una stringa vuota se il parametro esiste ma è vuoto</returns>
        private string OttieneParametro(string sezione, string parametro, out string errore, bool obbligatorio = true)
        {
            // Dichiara le variabili locali
            string[] arrRfc; // righe del file configurazione
            bool bolSzn;     // flag di sezione trovata
            int intPcu;      // posizione carattere uguale "="
            string strPrc;   // parametro corrente
            string strRgc;   // riga corrente
            string strVlc;   // valore corrente

            // Prova a leggere il parametro dal file di configurazione
            try
            {
                // Elimina eventuali spazi sia all'inizio che alla fine dalla sezione da cercare nel file di configurazione
                sezione = sezione.Trim();

                // Elimina eventuali spazi sia all'inizio che alla fine dal parametro il cui valore deve essere restituito
                parametro = parametro.Trim();

                // Inizializza il messaggio di avviso a null
                errore = null;

                // Ottiene le righe del file di configurazione e le assegna alla variabile array "arrRfc"
                arrRfc = File.ReadAllLines(_nomeFileConfigurazione);

                // Imposta inizialmente che la sezione da cercare non è presente
                bolSzn = false;

                // Itera attraverso ogni riga del file di configurazione
                foreach (string strRfc in arrRfc)
                {
                    // Elimina eventuali spazi sia all'inizio che alla fine dalla riga corrente
                    strRgc = strRfc.Trim();

                    // Se la sezione non è ancora stata trovata
                    if (!bolSzn)
                    {
                        // Se la riga corrente corrisponde alla sezione cercata
                        if (strRgc.Equals("[" + sezione + "]", StringComparison.OrdinalIgnoreCase))
                        {
                            // Imposta il flag di sezione trovata a true
                            bolSzn = true;
                        }
                    }
                    // Se la sezione è stata trovata
                    else
                    {
                        // Se la riga corrente inizia con "[" significa che è l'inizio di una nuova sezione
                        if (strRgc.StartsWith("["))
                        {
                            // Esce dal ciclo
                            break;
                        }

                        // Trova la posizione del carattere "=" nella riga corrente
                        intPcu = strRgc.IndexOf("=");

                        // Se il carattere "=" è presente nella riga corrente
                        if (intPcu > 0)
                        {
                            // Ottiene il parametro corrente eliminando eventuali spazi
                            strPrc = strRgc.Substring(0, intPcu).Trim();

                            // Se il parametro corrente corrisponde al parametro cercato
                            if (strPrc.Equals(parametro, StringComparison.OrdinalIgnoreCase))
                            {
                                // Ottiene il valore corrente eliminando eventuali spazi
                                strVlc = strRgc.Substring(intPcu + 1).Trim();

                                // Se il valore corrente è null o vuoto
                                if (obbligatorio && string.IsNullOrEmpty(strVlc))
                                {
                                    // Imposta il messaggio di errore
                                    errore = $"Parametro di configurazione \"{sezione}-{parametro}\" non impostato.";
                                }

                                // Restituisce il valore corrente, se null o vuoto restituisce una stringa vuota
                                return string.IsNullOrEmpty(strVlc) ? "" : strVlc;
                            }
                        }
                    }
                }

                // Se il parametro non è stato trovato, imposta il messaggio di errore
                if (obbligatorio)
                    errore = $"Parametro di configurazione \"{sezione}-{parametro}\" non impostato";

                // Restituisce null
                return null;
            }
            // Se si verifica un'eccezione
            catch (Exception eccezione)
            {
                // Imposta il messaggio di errore
                errore = $"Errore lettura configurazione ({eccezione.GetType().Name})";

                // Restituisce null in caso di eccezione
                return null;
            }
        }

        // Ammette esclusivamente le codifiche esplicitamente supportate.
        // UTF-8 genera un'eccezione in caso di sequenze di byte non valide.
        internal static bool ProvaInterpretaCodificaCsv(string valore, out Encoding codifica)
        {
            codifica = null;

            if (string.Equals(valore, "windows-1252", StringComparison.OrdinalIgnoreCase))
                codifica = Encoding.GetEncoding(1252,
                    EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            else if (string.Equals(valore, "utf-8", StringComparison.OrdinalIgnoreCase))
                codifica = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

            return codifica != null;
        }

        // Un parametro omesso o vuoto disabilita il confronto, non gli altri controlli sul CSV.
        internal static bool ProvaInterpretaSogliaCardinalita(string valore, out decimal? soglia)
        {
            soglia = null;
            if (string.IsNullOrWhiteSpace(valore))
                return true;

            if (!decimal.TryParse(valore, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal percentuale)
                || percentuale < 0m || percentuale > 100m)
                return false;

            soglia = percentuale;
            return true;
        }

        /// <summary>
        /// Verifica la presenza del file di configurazione.
        /// </summary>
        public bool VerificaFile()
        {
            // Restituisce true se il file di configurazione esiste, altrimenti false.
            return File.Exists(_nomeFileConfigurazione);
        }
    }
}
