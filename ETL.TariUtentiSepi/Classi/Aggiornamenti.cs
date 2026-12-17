using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ETL.TariUtentiSepi.Classi
{
    /// <summary>
    /// Classe degli Aggiornamenti.
    /// Gestisce gli aggiornamenti disponibili, effettuati e pendenti nell'applicazione, utilizzando configurazione e database interni.
    /// </summary>
    internal class Aggiornamenti
    {
        // Identificativo dell'aggiornamento attuale.
        private string _aggiornamento;

        // Lista degli aggiornamenti disponibili.
        private readonly List<string> _disponibili;

        // Lista degli aggiornamenti effettuati.
        private readonly List<string> _effettuati;

        // Lista degli aggiornamenti pendenti.
        private List<string> _pendenti;

        /*
        // Lista dei record dell'aggiornamento.
        private List<Record> _records;
        */

        // Ultimo aggiornamento disponibile.
        private string _ultimoAggiornamentoDisponibile;

        /// <summary>
        /// Configurazione dell'applicazione.
        /// </summary>
        public Configurazione Configurazione
        {
            // Restituisce la configurazione dell'applicazione.
            get;

            // Imposta la configurazione dell'applicazione.
            set;
        }

        /// <summary>
        /// Database dell'applicazione.
        /// </summary>
        public IDatabase Database
        {
            // Restituisce il database dell'applicazione.
            get;

            // Imposta il database dell'applicazione.
            set;
        }

        /// <summary>
        /// Indicatore di lancio dell'applicazione.
        /// </summary>
        public string IndicatoreLancio
        {
            // Restituisce l'indicatore di lancio dell'applicazione.
            get;

            // Imposta l'indicatore di lancio dell'applicazione.
            set;
        }

        /// <summary>
        /// Lista degli aggiornamenti pendenti.
        /// </summary>
        public List<string> Lista
        {
            get
            {
                // Ottiene la lista degli aggiornamenti pendenti
                OttieneAggiornamentiPendenti();

                // Restituisce la lista degli aggiornamenti pendenti
                return _pendenti;
            }
        }

        /// <summary>
        /// Log dell'applicazione.
        /// </summary>
        public Log Log
        {
            // Restituisce il log dell'applicazione.
            get;

            // Imposta il log dell'applicazione.
            set;
        }

        /// <summary>
        /// Numero degli aggiornamenti pendenti.
        /// </summary>
        public int Numero
        {
            get
            {
                // Restituisce il numero degli aggiornamenti pendenti
                return _pendenti != null ? _pendenti.Count : 0;
            }
        }

        /*
        /// <summary>
        /// Odonimi dell'applicazione.
        /// </summary>
        public Odonimi Odonimi
        {
            // Restituisce l'odonimi dell'applicazione.
            get;

            // Imposta l'odonimi dell'applicazione.
            set;
        }
        */

        public string UltimoAggiornamentoDisponibile
        {
            get
            {
                // Ottiene l'ultimo aggiornamento disponibile
                OttieneUltimoAggiornamentoDisponibile();

                // Restituisce l'ultimo aggiornamento disponibile
                return _ultimoAggiornamentoDisponibile;
            }
        }

        /// <summary>
        /// Costruttore della classe Aggiornamenti.
        /// </summary>
        public Aggiornamenti()
        {
            // Inizializza la lista degli aggiornamenti effettuati.
            _effettuati = new List<string>();

            // Inizializza la lista degli aggiornamenti disponibili.
            _disponibili = new List<string>();

            // Inizializza la lista degli aggiornamenti pendenti.
            _pendenti = new List<string>();

            /*
            // Inizializza la lista dei record dell'aggiornamento.
            _records = new List<Record>();
            */
        }

        #region Importa l'aggiornamento pendente
        public bool Importa()
        {
            // Prova ad importare l'aggiornamento pendente.
            try
            {
                // Ottiene l'aggiornamento pendente.
                OttieneAggiornamentoPendente();

                // Se non è stato trovato un aggiornamento pendente
                if (string.IsNullOrWhiteSpace(_aggiornamento))
                {
                    // Visualizza il messaggio di "nessun aggiornamento pendente".
                    Log.VisualizzaMessaggio($"nessun   aggiornamento pendente");

                    // Aggiorna il file di log a "nessun aggiornamento pendente".
                    Log.InserisceMessaggio($"nessun   aggiornamento pendente");
                }
                // Altrimenti se è stato trovato un aggiornamento pendente
                else
                {
                    // Visualizza il messaggio di "trovato aggiornamento pendente".
                    Log.VisualizzaMessaggio($"trovato  aggiornamento pendente");

                    // Aggiorna il file di log a "trovato aggiornamento pendente".
                    Log.InserisceMessaggio($"trovato  aggiornamento pendente");

                    // Visualizza il messaggio di "INIZIO AGGIORNAMENTO".
                    Log.VisualizzaMessaggio($"INIZIO   AGGIORNAMENTO - {_aggiornamento}");

                    // Aggiorna il file di log ad "INIZIO AGGIORNAMENTO".
                    Log.InserisceMessaggio($"INIZIO   AGGIORNAMENTO - {_aggiornamento}");

                    // Visualizza il messaggio di "inizio lettura utenze".
                    Log.VisualizzaMessaggio($"inizio   lettura utenze");

                    // Aggiorna il file di log ad "inizio lettura utenze".
                    Log.InserisceMessaggio($"inizio   lettura utenze");

                    // Istanzia la classe delle utenze.
                    IUtenze utenze = new Utenze(Database, _aggiornamento);

                    // Tenta di ottenere i dati dell'aggiornamento.
                    try
                    {
                        // Ottiene i dati dell'aggiornamento.
                        utenze.OttieneDati();

                        // Visualizza il messaggio di "fine lettura utenze".
                        Log.VisualizzaMessaggio($"fine     lettura utenze");

                        // Aggiorna il file di log ad "fine lettura utenze".
                        Log.InserisceMessaggio($"fine     lettura utenze");
                    }
                    catch (Exception eccezione)
                    {
                        // Visualizza il messaggio di "errore lettura utenze".
                        Log.VisualizzaMessaggio($"errore   lettura utenze ({eccezione.Message})");

                        // Aggiorna il file di log ad "errore lettura utenze".
                        Log.InserisceMessaggio($"errore   lettura utenze ({eccezione.Message})");

                        // Se l'esecuzione arriva a questo punto, significa che si è verificato un errore durante la lettura dei dati delle utenze, quindi restituisce false.
                        return false;
                    }

                    // Visualizza il messaggio di "inizio scrittura utenze".
                    Log.VisualizzaMessaggio($"inizio   scrittura utenze");

                    // Aggiorna il file di log ad "inizio scrittura utenze".
                    Log.InserisceMessaggio($"inizio   scrittura utenze");

                    try
                    {
                        // Sovrascrive i dati dell'aggiornamento.
                        utenze.SovrascriveDati();

                        // Visualizza il messaggio di "fine scrittura utenze".
                        Log.VisualizzaMessaggio($"fine     scrittura utenze");

                        // Aggiorna il file di log ad "fine scrittura utenze".
                        Log.InserisceMessaggio($"fine     scrittura utenze");
                    }
                    catch (Exception eccezione)
                    {
                        // Visualizza il messaggio di "errore scrittura utenze".
                        Log.VisualizzaMessaggio($"errore   scrittura utenze ({eccezione.Message})");

                        // Aggiorna il file di log ad "errore scrittura utenze".
                        Log.InserisceMessaggio($"errore   scrittura utenze ({eccezione.Message})");

                        // Se l'esecuzione arriva a questo punto, significa che si è verificato un errore durante la scrittura dei dati delle utenze, quindi restituisce false.
                        return false;
                    }

                    // Aggiorna il file di log ad "FINE AGGIORNAMENTO".
                    Log.InserisceMessaggio($"FINE     AGGIORNAMENTO - {_aggiornamento}");

                    // Visualizza il messaggio di "FINE AGGIORNAMENTO".
                    Log.VisualizzaMessaggio($"FINE     AGGIORNAMENTO - {_aggiornamento}");
                }

                // Restituisce true.
                return true;
            }
            // Se si verifica un'eccezione
            catch
            {
                // Restituisce false.
                return false;
            }
        }
        #endregion

        /// <summary>
        /// Ottiene la lista degli aggiornamenti disponibili.
        /// </summary>
        /// <exception>Eccezione generata in caso di errore generico.</exception>
        private void OttieneAggiornamentiDisponibili()
        {
            // Prova ad ottenere la lista degli aggiornamenti disponibili
            try
            {
                // Pulisce la lista degli aggiornamenti disponibili
                _disponibili.Clear();

                // Ottiene tutti i files nella cartella specificata con il prefisso e l'estensione corretti, es. FROMPISACENTRO_(20210915190823).txt
                string[] files = Directory.GetFiles(Configurazione.PercorsoFilesAggiornamento, $"{Configurazione.PrefissoFilesAggiornamento}*{Configurazione.SuffissoFilesAggiornamento}{Configurazione.EstensioneFilesAggiornamento}");

                // Per ciascun file precedente
                foreach (string file in files)
                {
                    // Estrae il solo nome del file da quello comprensivo del percorso
                    string nomeFile = Path.GetFileName(file);

                    // Estrae la parte della data dal nome del file
                    string data = nomeFile.Substring(Configurazione.PrefissoFilesAggiornamento.Length, "yyyyMMdd".Length);

                    // Verifica se la parte della data corrisponde al formato specificato
                    if (DateTime.TryParseExact(data, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    {
                        // Aggiunge la parte della data alla lista degli aggiornamenti presenti
                        _disponibili.Add(data);
                    }
                }
            }
            // Se si verifica un'eccezione
            catch { }
        }

        /// <summary>
        /// Acquisisce la lista degli aggiornamenti effettuati.
        /// </summary>
        /// <exception>Eccezione generata in caso di errore generico.</exception>
        private void OttieneAggiornamentiEffettuati()
        {
            // Prova ad acquisire la lista degli aggiornamenti effettuati.
            try
            {
                // Pulisce la lista degli aggiornamenti effettuati.
                _effettuati.Clear();

                // Crea la query per acquisire gli odonimi
                string query = $"SELECT aggiornamento FROM [{Configurazione.SchemaTari}].UTENZE_TARI_AGGIORNAMENTI";

                // Crea il comando per acquisire la lista gli aggiornamenti effettuati.
                using (SqlCommand comando = new(query, Database.Connessione))
                {
                    // Esegue il comando per acquisire la lista gli aggiornamenti effettuati.
                    using (SqlDataReader lettore = comando.ExecuteReader())
                    {
                        // Legge i dati restituiti dal comando.
                        while (lettore.Read())
                        {
                            // Aggiunge l'aggiornamento alla lista degli aggiornamenti effettuati.
                            _effettuati.Add(lettore.GetString(0));
                        }
                    }
                }
            }
            // Se si verifica un'eccezione
            catch
            {
                // Nessuna azione richiesta
            }
        }

        /// <summary>
        /// Ottiene l'aggiornamento pendente.
        /// </summary>
        public void OttieneAggiornamentoPendente()
        {
            // Tenta di ottenere l'aggiornamento pendente
            try
            {
                // Ottiene l'ultimo aggiornamento disponibile
                OttieneUltimoAggiornamentoDisponibile();

                // Ottiene la lista degli aggiornamenti effettuati
                OttieneAggiornamentiEffettuati();

                // Verifica se l'ultimo aggiornamento disponibile è presente nella lista degli aggiornamenti effettuati
                if (_effettuati.Contains(_ultimoAggiornamentoDisponibile))
                {
                    // Assegna null all'aggiornamento pendente
                    _aggiornamento = null;
                }
                else
                {
                    // Assegna l'ultimo aggiornamento disponibile all'aggiornamento pendente
                    _aggiornamento = _ultimoAggiornamentoDisponibile;
                }
            }
            // Se si verifica un'eccezione
            catch { }
        }


        /// <summary>
        /// Ottiene la lista degli aggiornamenti pendenti.
        /// </summary>
        /// <exception>Eccezione generata in caso di errore generico.</exception>
        public void OttieneAggiornamentiPendenti()
        {
            // Tenta di ottenere la lista degli aggiornamenti disponibili
            try
            {
                // Ottiene la lista degli aggiornamenti disponibili
                OttieneAggiornamentiDisponibili();

                // Ottiene la lista degli aggiornamenti effettuati
                OttieneAggiornamentiEffettuati();

                // Ottiene la lista degli aggiornamenti pendenti
                _pendenti = _disponibili.Except(_effettuati).ToList();

                // Ordina la lista degli aggiornamenti pendenti
                _pendenti.Sort();
            }
            // Se si verifica un'eccezione
            catch { }
        }

        /// <summary>
        /// Ottiene il nome completo del file di aggiornamento specificato.
        /// </summary>
        /// <param name="aggiornamento"></param>L'aggiornamento.
        public string OttieneNomeFileAggiornamento(String aggiornamento)
        {
            // Restituisce il nome completo del file di aggiornamento
            return Path.Combine(Configurazione.PercorsoFilesAggiornamento, $"{Configurazione.PrefissoFilesAggiornamento}{aggiornamento}{Configurazione.SuffissoFilesAggiornamento}{Configurazione.EstensioneFilesAggiornamento}");
        }

        #region Ottiene i records dell'aggiornamento
        /// <summary>
        /// Ottiene i records dell'aggiornamento.
        /// </summary>
        /// <returns><see langword="true"/> se l'operazione è andata a buon fine. In caso contrario, <see langword="false"/>.</returns>
        public bool OttieneRecordsAggiornamento()
        {
            // Prova ad ottenere i records dell'aggiornamento
            try
            {
                // Visualizza il messaggio di "inizio lettura utenze".
                Log.VisualizzaMessaggio($"inizio  lettura utenze");

                // Aggiorna il file di log ad "inizio lettura utenze".
                Log.InserisceMessaggio($"inizio  lettura utenze");


                // Aggiorna il file di log ad "fine lettura utenze".
                Log.InserisceMessaggio($"fine    lettura utenze");

                // Visualizza il messaggio di "fine lettura utenze".
                Log.VisualizzaMessaggio($"fine    lettura utenze");

                // Restituisce true.
                return true;
            }
            // Se si verifica un'eccezione
            catch
            {
                // Restituisce false.
                return false;
            }
        } 
        #endregion

        private void OttieneUltimoAggiornamentoDisponibile()   // Definisce il metodo che restituisce la data più recente come stringa.
        {
            // Istanzia la lista degli aggiornamenti disponibili.
            List<string> aggiornamentiDisponibili = new List<string>();

            // Prova ad ottenere la lista degli aggiornamenti disponibili.
            try
            {
                // Ottiene tutti i files nella cartella specificata con il prefisso e l'estensione corretti, es. FROMPISACENTRO_(20210915190823).txt
                string[] files = Directory.GetFiles(Configurazione.PercorsoFilesAggiornamento, $"{Configurazione.PrefissoFilesAggiornamento}*{Configurazione.SuffissoFilesAggiornamento}{Configurazione.EstensioneFilesAggiornamento}");

                // Per ciascun file precedente
                foreach (string file in files)
                {
                    // Estrae il solo nome del file da quello comprensivo del percorso
                    string nomeFile = Path.GetFileName(file);

                    // Estrae la parte della data dal nome del file
                    string data = nomeFile.Substring(Configurazione.PrefissoFilesAggiornamento.Length, "yyyyMMdd".Length);

                    // Verifica se la parte della data corrisponde al formato specificato
                    if (DateTime.TryParseExact(data, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    {
                        // Aggiunge la parte della data alla lista degli aggiornamenti disponibili
                        aggiornamentiDisponibili.Add(data);
                    }
                }
                // Se la lista degli aggiornamenti disponibili non è vuota
                if (aggiornamentiDisponibili.Count > 0)
                {
                    // Ordina la lista degli aggiornamenti disponibili in ordine decrescente
                    aggiornamentiDisponibili.Sort((a, b) => string.Compare(b, a));

                    // Assegna il primo elemento della lista degli aggiornamenti disponibili all'ultimo aggiornamento disponibile
                    _ultimoAggiornamentoDisponibile = aggiornamentiDisponibili[0];
                }
                else
                {
                    // Assegna null all'ultimo aggiornamento disponibile
                    _ultimoAggiornamentoDisponibile = null;
                }
            }
            // Se si verifica un'eccezione
            catch { }
            // Alla conclusione
            finally
            {
                // dealloca la lista degli aggiornamenti disponibili
                aggiornamentiDisponibili = null;
            }
        }

        /// <summary>
        /// Verifica se la cartella degli aggiornamenti è disponibile.
        /// </summary>
        /// <returns><see langword="true"/> se la cartella esiste. In caso contrario, <see langword="false"/>.</returns>
        public bool VerificaCartella(out string errore)
        {
            // Prova a verificare la disponibilità della cartella degli aggiornamenti.
            try
            {
                // Crea un oggetto di tipo DirectoryInfo per la cartella.
                DirectoryInfo cartella = new(Configurazione.PercorsoFilesAggiornamento);

                // Ottiene i files della cartella.
                _ = cartella.GetFiles();

                // Ottiene le cartelle della cartella.
                _ = cartella.GetDirectories();

                // Assegna l'errore come null
                errore = null;

                // Restituisce true.
                return true;
            }
            // Se si verifica un'eccezione di tipo DirectoryNotFoundException
            catch (DirectoryNotFoundException)
            {
                // Assegna l'errore di "cartella aggiornamenti non presente".
                errore = "cartella aggiornamenti non presente";

                // Restituisce false.
                return false;
            }
            // Se si verifica un'eccezione di tipo UnauthorizedAccessException
            catch (UnauthorizedAccessException)
            {
                // Assegna l'errore di "cartella aggiornamenti non accessibile".
                errore = "cartella aggiornamenti non accessibile";
                
                // Restituisce false.
                return false;
            }
            // Se si verifica un'eccezione generica
            catch (Exception)
            {
                // Assegna l'errore di "cartella aggiornamenti non disponibile".
                errore = "cartella aggiornamenti non disponibile";

                // Restituisce false.
                return false;
            }
        }

        #region CodiceConservato
        /*
        /// <summary>
        /// Normalizza gli odonimi.
        /// </summary>
        /// <returns><see langword="true"/> se l'operazione è andata a buon fine. In caso contrario, <see langword="false"/>.</returns>
        public bool NormalizzaOdonimi()
        {
            // Prova ad ottenere i records dell'aggiornamento
            try
            {
                // Visualizza il messaggio di "inizio normalizzazione odonimi".
                Log.VisualizzaMessaggio($"inizio  normalizzazione odonimi");

                // Aggiorna il file di log ad "inizio normalizzazione odonimi".
                Log.InserisceMessaggio($"inizio  normalizzazione odonimi");

                foreach (Record record in _records)
                {
                    // Se la specie e la denominazione della via sono entrambe assenti
                    if (string.IsNullOrWhiteSpace(record.specie) && string.IsNullOrWhiteSpace(record.denominazione_via))
                    {
                        // Assegna il codice dell'odonimo assente al record.
                        record.codice_odonimo_ui = -1;

                        // Assegna l'odonimo assente al record.
                        record.odonimo_ui = "ASSENTE";
                    }
                    // Altrimenti se la specie oppure la denominazione della via sono assenti
                    else if (string.IsNullOrWhiteSpace(record.specie) || string.IsNullOrWhiteSpace(record.denominazione_via))
                    {
                        // Assegna il codice dell'odonimo sconosciuto al record.
                        record.codice_odonimo_ui = 0;

                        // Assegna l'odonimo sconosciuto al record.
                        record.odonimo_ui = "SCONOSCIUTO";
                    }
                    // Altrimenti se la specie e la denominazione della via sono entrambe presenti
                    else
                    {
                        // Assegna l'odonimo originale.
                        string odonimoOriginale = $"{record.specie} {record.denominazione_via}".ToUpper();

                        // Ottiene l'odonimo normalizzato.
                        //string odonimoNormalizzato = Odonimi.NormalizzaIndirizzo(odonimoOriginale);
                        string odonimoNormalizzato = Odonimi.NormalizzaOdonimo(odonimoOriginale);

                        // Ottiene il codice dell'odonimo normalizzato.
                        int codice = Odonimi.OttieneCodice(odonimoNormalizzato);

                        // Assegna il codice dell'odonimo normalizzato al record.
                        record.codice_odonimo_ui = codice;

                        // Assegna l'odonimo normalizzato al record
                        record.odonimo_ui = odonimoNormalizzato;
                    }

                    // Stampa il codice e l'odonimo dell'unità immobiliare.
                    //Console.WriteLine($"{record.codice_odonimo_ui} - {record.odonimo_ui}");
                }

                // Aggiorna il file di log ad "fine normalizzazione odonimi".
                Log.InserisceMessaggio($"fine    normalizzazione odonimi");

                // Visualizza il messaggio di "fine normalizzazione odonimi".
                Log.VisualizzaMessaggio($"fine    normalizzazione odonimi");

                // Restituisce true.
                return true;
            }
            // Se si verifica un'eccezione
            catch
            {
                // Restituisce false.
                return false;
            }
        }
        */

        /*
        /// <summary>
        /// Rimuove i records incompleti dall'aggiornamento.
        /// </summary>
        /// <returns><see langword="true"/> se l'operazione è andata a buon fine. In caso contrario, <see langword="false"/>.</returns>
        private bool RimuoveRecordsIncompleti()
        {
            // Prova a rimuovere i records incompleti.
            try
            {
                // Visualizza il messaggio di "inizio rimozione incompletezze".
                Log.VisualizzaMessaggio($"inizio  rimozione incompletezze");

                // Aggiorna il file di log ad "inizio rimozione incompletezze".
                Log.InserisceMessaggio($"inizio  rimozione incompletezze");

                // Rimuove gli elementi dalla lista dei records dell'aggiornamento con i campi "specie" e/o "descrizione_via" nulli o vuoti.
                _records.RemoveAll(record => string.IsNullOrWhiteSpace(record.specie) || string.IsNullOrWhiteSpace(record.denominazione_via));

                // Aggiorna il file di log ad "fine rimozione incompletezze".
                Log.InserisceMessaggio($"fine    rimozione incompletezze");

                // Visualizza il messaggio di "fine rimozione incompletezze".
                Log.VisualizzaMessaggio($"fine    rimozione incompletezze");

                // Restituisce true.
                return true;
            }
            // Se si verifica un'eccezione
            catch
            {
                // Restituisce false.
                return false;
            }
        }
        */

        /*
        /// <summary>
        /// Struttura Record.
        /// </summary>
        internal class Record
        {
            public int codice_soggetto; // Codice soggetto
            public string cognome_denominazione; // Cognome o denominazione
            public string nome; // Nome
            public string codice_fiscale; // Codice fiscale
            public string partita_iva; // Partita IVA
            public string indirizzo_residenza; // Indirizzo di residenza
            public string comune_residenza; // Comune di residenza
            public string cap_residenza; // CAP di residenza
            public string provincia_residenza; // Provincia di residenza
            public int ui; // Unità immobiliare
            public string specie; // Specie
            public string denominazione_via; // Denominazione della via
            public string civico; // Civico
            public string bis; // Esponente
            public string cap_ui; // CAP dell'unità immobiliare
            public string domestica_nondomestica; // Domestica o non domestica
            public string data_iniziovalidita; // Data di inizio validità
            public string data_finevalidita; // Data di fine validità
            public string codice_tessera; // Codice tessera
            public string tessera_piattaforma; // Tessera piattaforma
            public string codice_via; // Codice via dell'unità immobiliare
            public string categoria; // Categoria dell'unità immobiliare
            public string subcategoria; // Subcategoria dell'unità immobiliare
            public string descrizione_categoria; // Descrizione categoria dell'unità immobiliare
            public int codice_odonimo_ui; // Codice odonimo dell'unità immobiliare
            public string odonimo_ui; // Odonimo dell'unità immobiliare
        }
        */
        #endregion
    }
}
