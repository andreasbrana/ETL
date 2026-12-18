using System;
using System.Globalization;
using System.IO;

namespace ETL.TariUtentiSepi.Classi
{
    /// <summary>Importa solo lo snapshot SEPi più recente.</summary>
    internal class Aggiornamenti
    {
        private readonly IDatabase _database;
        private readonly Log _log;
        private readonly Func<IDatabase, string, Esecuzione, IUtenze> _creaUtenze;

        public Aggiornamenti(IDatabase database, Log log, Func<IDatabase, string, Esecuzione, IUtenze> creaUtenze)
        {
            _database = database;
            _log = log;
            _creaUtenze = creaUtenze;
        }

        public (EsitoImportazione Esito, string Lotto, int Cardinalita) Importa()
        {
            Esecuzione esecuzione = _log.Esecuzione;
            _log.Registra("ricerca aggiornamento");
            esecuzione.Fase = Fase.Ricerca;
            string lotto = OttieneUltimoAggiornamentoDisponibile(out string nomeFile);
            if (lotto == null)
                throw new ErroreProcedura("nessun aggiornamento disponibile");

            esecuzione.Seleziona(lotto, nomeFile);
            _log.Registra($"verifica registro aggiornamenti - {lotto}");
            esecuzione.Fase = Fase.Registro;
            if (_database.LottoGiaAcquisito(lotto))
                return (EsitoImportazione.GiaAcquisito, lotto, 0);

            _log.Registra($"INIZIO AGGIORNAMENTO - {lotto}");
            _log.Registra("inizio lettura utenze");
            esecuzione.Fase = Fase.Lettura;
            IUtenze utenze = _creaUtenze(_database, lotto, esecuzione);
            utenze.OttieneDati();
            _log.Registra(esecuzione.ConManifest switch
            {
                true => "fine lettura utenze - dimensione, SHA-256 e conteggio verificati",
                false => "fine lettura utenze - AVVISO solo_csv, garanzie ridotte, completezza non verificabile",
                null => "fine lettura utenze"
            });

            _log.Registra("inizio scrittura utenze");
            esecuzione.Fase = Fase.Caricamento;
            var risultato = utenze.SovrascriveDati();
            return (risultato.Esito, lotto, risultato.Cardinalita);
        }

        private string OttieneUltimoAggiornamentoDisponibile(out string nomeFile)
        {
            Configurazione configurazione = _database.Configurazione;
            string prefisso = configurazione.PrefissoFilesAggiornamento;
            string coda = configurazione.SuffissoFilesAggiornamento + configurazione.EstensioneFilesAggiornamento;
            const string formato = "yyyyMMdd";
            string ultimo = null;
            nomeFile = null;

            // Un'unica scansione completa. Se l'enumerazione fallisce, non usare
            // il risultato parziale e non confondere l'errore con una cartella vuota.
            try
            {
                foreach (string file in Directory.EnumerateFiles(configurazione.PercorsoFilesAggiornamento, prefisso + "*" + coda))
                {
                    string nome = Path.GetFileName(file);
                    if (nome.Length != prefisso.Length + formato.Length + coda.Length ||
                        !nome.StartsWith(prefisso, StringComparison.OrdinalIgnoreCase) ||
                        !nome.EndsWith(coda, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string data = nome.Substring(prefisso.Length, formato.Length);
                    if (DateTime.TryParseExact(data, formato, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                        && string.CompareOrdinal(data, ultimo) > 0)
                    {
                        ultimo = data;
                        nomeFile = nome;
                    }
                }
            }
            catch (DirectoryNotFoundException causa)
            {
                throw new ErroreProcedura("cartella aggiornamenti non presente", causa);
            }
            catch (UnauthorizedAccessException causa)
            {
                throw new ErroreProcedura("cartella aggiornamenti non accessibile", causa);
            }
            catch (IOException causa)
            {
                throw new ErroreProcedura("errore di lettura della cartella aggiornamenti", causa);
            }

            return ultimo;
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
