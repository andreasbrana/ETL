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

        public AccessoDatabase Accesso { get; private set; }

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

        public int? StabilitaSoloCsvSecondi { get; private set; }

        // Proprietà schema Tari
        public string SchemaTari
        {
            get => Accesso.Schema;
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
                Accesso = null;
                string[] righe = File.ReadAllLines(_nomeFileConfigurazione);
                #region Nome File Log
                // Ottiene il nome del file di log
                _nomeFileLog = OttieneParametro(righe, "LOG", "file", out errore);

                // Se il nome del file di log è vuoto
                if (string.IsNullOrWhiteSpace(_nomeFileLog))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Percorso Files Aggiornamento
                // Ottiene il percorso dei files di aggiornamento
                _percorsoFilesAggiornamento = OttieneParametro(righe, "AGGIORNAMENTI", "percorso", out errore);

                // Se il percorso dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_percorsoFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Prefisso Files Aggiornamento
                // Ottiene il prefisso dei files di aggiornamento
                _prefissoFilesAggiornamento = OttieneParametro(righe, "AGGIORNAMENTI", "prefisso", out errore);

                // Se il prefisso dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_prefissoFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Suffisso Files Aggiornamento
                // Ottiene il suffisso dei files di aggiornamento
                _suffissoFilesAggiornamento = OttieneParametro(righe, "AGGIORNAMENTI", "suffisso", out errore);

                // Se il suffisso dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_suffissoFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Estensione Files Aggiornamento
                // Ottiene l'estensione dei files di aggiornamento
                _estensioneFilesAggiornamento = OttieneParametro(righe, "AGGIORNAMENTI", "estensione", out errore);

                // Se l'estensione dei files di aggiornamento è vuoto
                if (string.IsNullOrWhiteSpace(_estensioneFilesAggiornamento))
                {
                    // Restituisce un esito negativo
                    return false;
                }
                #endregion

                #region Separatore CSV Files Aggiornamento
                // Ottiene il separatore delle colonne dei files CSV di aggiornamento
                _separatoreCsv = OttieneParametro(righe, "AGGIORNAMENTI", "separatore_csv", out errore);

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
                string codifica = OttieneParametro(righe, "AGGIORNAMENTI", "codifica_csv", out errore);
                if (errore != null)
                    return false;

                if (!ProvaInterpretaCodificaCsv(codifica, out _codificaCsv))
                {
                    errore = "Parametro AGGIORNAMENTI-codifica_csv non valido (atteso windows-1252 o utf-8).";
                    return false;
                }

                string terminale = OttieneParametro(righe, "AGGIORNAMENTI", "separatore_terminale_csv", out errore);
                if (errore != null)
                    return false;

                if (!bool.TryParse(terminale, out _separatoreTerminaleCsv))
                {
                    errore = "Parametro AGGIORNAMENTI-separatore_terminale_csv non valido (atteso true o false).";
                    return false;
                }
                #endregion

                #region Riduzione massima della cardinalità
                string soglia = OttieneParametro(righe, "AGGIORNAMENTI",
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

                StabilitaSoloCsvSecondi = LeggeConsegna(righe);
                Accesso = AccessoDatabase.Legge(righe, _nomeFileConfigurazione);

                // Imposta come messaggio di errore una stringa vuota
                errore = string.Empty;

                // Restituisce un esito positivo
                return true;
            }
            catch (ErroreProcedura causa)
            {
                errore = causa.Message;
                return false;
            }
            catch (Exception eccezione)
            {
                // Imposta il messaggio di errore
                errore = $"Errore lettura configurazione ({eccezione.GetType().Name})";

                // Restituisce un esito negativo
                return false;
            }
        }

        // Solo una scelta esplicita e univoca consente di acquisire un CSV senza manifest.
        private static int? LeggeConsegna(string[] righe)
        {
            string modalita = null, stabilita = null;
            bool attiva = false, trovata = false;
            foreach (string riga in righe)
            {
                string testo = riga.Trim();
                if (testo.StartsWith("["))
                {
                    attiva = testo.Equals("[AGGIORNAMENTI]", StringComparison.OrdinalIgnoreCase);
                    if (attiva && trovata)
                        throw new ErroreProcedura("Sezione AGGIORNAMENTI duplicata.");
                    trovata |= attiva;
                    continue;
                }
                if (!attiva)
                    continue;

                int separatore = testo.IndexOf('=');
                string chiave = (separatore < 0 ? testo : testo.Substring(0, separatore)).Trim().ToLowerInvariant();
                if (chiave is not ("modalita_consegna" or "stabilita_csv_secondi"))
                    continue;
                if (separatore < 0)
                    throw new ErroreProcedura($"Parametro AGGIORNAMENTI-{chiave} senza valore.");
                ref string valore = ref (chiave == "modalita_consegna" ? ref modalita : ref stabilita);
                if (valore != null)
                    throw new ErroreProcedura($"Parametro AGGIORNAMENTI-{chiave} duplicato.");
                valore = testo.Substring(separatore + 1).Trim();
            }

            if (modalita == null || modalita.Equals("manifest", StringComparison.OrdinalIgnoreCase))
            {
                if (stabilita != null)
                    throw new ErroreProcedura("stabilita_csv_secondi ammesso solo con modalita_consegna=solo_csv.");
                return null;
            }
            if (!modalita.Equals("solo_csv", StringComparison.OrdinalIgnoreCase))
                throw new ErroreProcedura("Parametro AGGIORNAMENTI-modalita_consegna non valido.");
            if (stabilita == null)
                return 60;
            if (!int.TryParse(stabilita, NumberStyles.None, CultureInfo.InvariantCulture, out int secondi) || secondi <= 0)
                throw new ErroreProcedura("Parametro AGGIORNAMENTI-stabilita_csv_secondi non valido. Usare un intero positivo.");
            return secondi;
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
        private static string OttieneParametro(string[] righe, string sezione, string parametro, out string errore, bool obbligatorio = true)
        {
            // Dichiara le variabili locali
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

                // Imposta inizialmente che la sezione da cercare non è presente
                bolSzn = false;

                // Itera attraverso ogni riga del file di configurazione
                foreach (string strRfc in righe)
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
