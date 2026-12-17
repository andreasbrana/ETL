using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ConstrainedExecution;
using System.Security.Cryptography;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;

namespace ETL.TariUtentiSepi.Classi
{
    #region Classe Utenze
    /// <summary>
    /// Classe delle Utenze.
    /// </summary>
    internal class Utenze : IUtenze
    {
        #region Campi
        // Aggiornamento da elaborare
        private readonly string _aggiornamento;

        // Cardinalità dell'aggiornamento 
        private int _cardinalita;

        // Database dell'applicazione
        private readonly IDatabase _database;

        // Mappa tra nome colonna CSV e nome colonna database.
        private Dictionary<string, (string NomeSql, int LunghezzaMassima)> _mappaColonne;

        // Tabella dati in cui caricare i dati letti dal file CSV.
        private DataTable _tabellaDati;

        // Indica che l'intero CSV è stato letto e validato senza errori.
        private bool _datiValidati;

        // Transazione SQL in uso.
        private SqlTransaction _transazione;
        #endregion

        #region Metodi

        #region Costruttore
        /// <summary>
        /// Costruttore della classe Utenze.
        /// </summary>
        /// <param name="configurazione"></param>Configurazione dell'applicazione.
        /// <param name="database"></param>Database dell'applicazione.
        /// <param name="aggiornamento"></param>Aggiornamento da elaborare.
        public Utenze(IDatabase database, string aggiornamento)
        {
            // Inizializza il database
            _database = database;

            // Inizializza l'aggiornamento
            _aggiornamento = aggiornamento;

            // Definisce la mappa tra nome colonna CSV e nome colonna database.
            DefinisceMappaColonne();

            // Crea la tabella dati.
            CreaTabellaDati();
        }
        #endregion

        #region AggiornaPap
        /// <summary>
        /// 
        /// </summary>
        private void AggiornaPap()
        {
            // Tenta di aggiornare il campo PAP.
            try
            {
                // Impone la collation di progetto nei confronti con le tabelle di riferimento PaP.
                string sql = @$"
                    UPDATE U
                    SET pap =
                        CASE
                            -- Odonimo NON presente
                            WHEN NOT EXISTS (
                                SELECT 1
                                FROM {_database.Configurazione.SchemaTari}.ODONIMI_PAP O
                                WHERE O.dug = U.specie COLLATE Latin1_General_100_CI_AS_SC
                                  AND O.duf = U.denominazione_via COLLATE Latin1_General_100_CI_AS_SC
                            )
                            THEN 0
                            -- Odonimo presente MA esistono civici specifici
                            WHEN EXISTS (
                                SELECT 1
                                FROM {_database.Configurazione.SchemaTari}.CIVICI_PAP C1
                                WHERE C1.dug = U.specie COLLATE Latin1_General_100_CI_AS_SC
                                  AND C1.duf = U.denominazione_via COLLATE Latin1_General_100_CI_AS_SC
                            )
                            THEN
                                CASE
                                    WHEN EXISTS (
                                        SELECT 1
                                        FROM {_database.Configurazione.SchemaTari}.CIVICI_PAP C2
                                        WHERE C2.dug = U.specie COLLATE Latin1_General_100_CI_AS_SC
                                          AND C2.duf = U.denominazione_via COLLATE Latin1_General_100_CI_AS_SC
                                          AND C2.civico = U.civico COLLATE Latin1_General_100_CI_AS_SC
                                    )
                                    THEN 1
                                    ELSE 0
                                END
                            -- Odonimo presente e NON esistono civici
                            ELSE 1
                        END
                    FROM [{_database.Configurazione.SchemaTari}].[UTENTI] U;";

                // Definisce il comando SQL.
                using (SqlCommand comando = new SqlCommand(sql, _database.Connessione, _transazione))
                {
                    // Imposta un timeout illimitato per l'esecuzione del comando SQL, in quanto potrebbe richiedere molto tempo se la tabella contiene molti dati.
                    comando.CommandTimeout = 0;

                    // Esegue il comando SQL.
                    comando.ExecuteNonQuery();
                }
            }
            // Gestisce le eccezioni.
            catch (Exception)
            {
                // Rilancia l'eccezione per la gestione a livelli superiori.
                throw new InvalidOperationException("aggiornamento PAP fallito"); ;
            }
        }
        #endregion

        #region CancellaDati
        /// <summary>
        /// Cancella i dati esistenti nel database prima di inserire quelli nuovi, per garantire che i dati siano sovrascritti correttamente.
        /// </summary>
        private void CancellaDati()
        {
            // Tenta di cancellare i dati esistenti nel database.
            try
            {
                // Assegna il comando SQL per cancellare i dati esistenti nella tabella UTENTI del database.
                string sql = $"DELETE FROM [{_database.Configurazione.SchemaTari}].[UTENTI]";

                // Definisce il comando SQL.
                using (SqlCommand comando = new SqlCommand(sql, _database.Connessione, _transazione))
                {
                    // Imposta un timeout illimitato per l'esecuzione del comando SQL, in quanto potrebbe richiedere molto tempo se la tabella contiene molti dati.
                    comando.CommandTimeout = 0;

                    // Esegue il comando SQL.
                    comando.ExecuteNonQuery();
                }

                // Assegna il comando SQL per resettare l'identità della tabella UTENTI del database.
                sql = $"DBCC CHECKIDENT ('[{_database.Configurazione.SchemaTari}].[UTENTI]', RESEED, 0)";

                // Definisce il comando SQL.
                using (SqlCommand comando = new SqlCommand(sql, _database.Connessione, _transazione))
                {
                    // Esegue il comando SQL.
                    comando.ExecuteNonQuery();
                }

            }
            // Gestisce le eccezioni.
            catch (Exception)
            {
                // Rilancia l'eccezione per la gestione a livelli superiori.
                throw new InvalidOperationException("cancellazione dati fallita"); ;
            }
        }
        #endregion

        #region CreaTabellaDati
        /// <summary>
        /// Istanzia e restituisce la <see cref="DataTable"/> con struttura coerente
        /// alle colonne della sorgente CSV, sulla base della mappa sorgente-destinazione.
        /// </summary>
        /// <param name="mappaColonne">
        /// Dizionario contenente la mappatura tra nome colonna CSV (chiave)
        /// e nome colonna database (valore).
        /// </param>
        private void CreaTabellaDati()
        {
            // Tenta di istanziare la tabella dati e definire la struttura coerente alle colonne della sorgente CSV.
            try
            {
                // Istanzia la tabella dati.
                _tabellaDati = new DataTable();

                // Aggiunge alla tabella dati una colonna di tipo stringa per ciascuna colonna della sorgente CSV.
                foreach (var colonnaCsv in _mappaColonne)
                    _tabellaDati.Columns.Add(colonnaCsv.Key, typeof(string)).MaxLength = colonnaCsv.Value.LunghezzaMassima;
            }
            // Gestisce le eccezioni.
            catch (Exception)
            {
                // Rilancia l'eccezione per la gestione a livelli superiori.
                throw;
            }
        }
        #endregion

        #region DefinisceMappaColonne
        /// <summary>
        /// Definisce la mappa tra nome colonna CSV e nome colonna database.
        /// </summary>
        private void DefinisceMappaColonne()
        {
            // Definisce la mappa tra nome colonna CSV e nome colonna database.
            _mappaColonne = new Dictionary<string, (string NomeSql, int LunghezzaMassima)>(StringComparer.OrdinalIgnoreCase)
            {
                { "Codice soggetto", ("codice_soggetto", 8) },
                { "Cognome/Denominazione", ("cognome_denominazione", 128) },
                { "Nome", ("nome", 64) },
                { "Codice Fiscale", ("codice_fiscale", 32) },
                { "Partita IVA", ("partita_iva", 16) },
                { "Indirizzo residenza", ("indirizzo_residenza", 128) },
                { "Comune residenza", ("comune_residenza", 64) },
                { "CAP residenza", ("cap_residenza", 16) },
                { "Provincia residenza", ("provincia_residenza", 4) },
                { "U.I.", ("ui", 16) },
                { "Specie", ("specie", 16) },
                { "Denominazione via", ("denominazione_via", 64) },
                { "Civico", ("civico", 8) },
                { "Bis", ("bis", 16) },
                { "CAP U.I.", ("cap_ui", 16) },
                { "Domestica/Non domestica", ("domestica_non_domestica", 4) },
                { "Data inizio occupazione", ("data_inizio_occupazione", 16) },
                { "Data fine occupazione", ("data_fine_occupazione", 10) },
                { "Codice tessera", ("codice_tessera", 32) },
                { "Tessera piattaforma", ("tessera_piattaforma", 32) },
                { "Codice via", ("codice_via", 8) },
                { "Categoria", ("categoria", 8) },
                { "SubCategoria", ("sub_categoria", 8) },
                { "Descrizione categoria", ("descrizione_categoria", 64) },
                { "Foglio", ("foglio", 8) },
                { "Numero", ("numero", 8) },
                { "Subalterno", ("subalterno", 8) },
                { "NCF", ("ncf", 4) },
                { "Fonte aggiornamento NCF", ("fonte_aggiornamento_ncf", 32) },
                { "Superficie", ("superficie", 16) }
            };
        }
        #endregion

        #region InserisceDati
        /// <summary>
        /// Inserisce i nuovi dati utilizzando la copia massiva (SqlBulkCopy) per ottimizzare le prestazioni.
        /// </summary>
        private void InserisceDati()
        {
            // Tenta di inserire i dati utilizzando la copia massiva.
            try
            {
                // La copia massiva non può essere trattata come riuscita in assenza di dati validati.
                VerificaDatiValidati();

                // Nome della tabella di destinazione nel database
                string destinationTable = $"[{_database.Configurazione.SchemaTari}].[UTENTI]";

                // Configura i parametri per la copia massiva
                // int notifyAfter = 10000; // Notifica ogni 10000 righe
                int batchSize = 10000;    // Dimensione del batch per la copia

                long rowsCopied = 0;

                using (SqlBulkCopy bulkCopy = new SqlBulkCopy(
                    _database.Connessione,
                    SqlBulkCopyOptions.KeepNulls,
                    _transazione))
                {
                    bulkCopy.DestinationTableName = destinationTable;

                    /*
                    // Logging avanzamento
                    bulkCopy.NotifyAfter = notifyAfter;
                    bulkCopy.SqlRowsCopied += (s, e) =>
                    {
                        rowsCopied = e.RowsCopied;
                        Console.WriteLine($"...copiate {e.RowsCopied} righe su {_tabellaDati.Rows.Count}");
                    };
                    */

                    // Mapping: colonne del DataTable (nomi CSV) -> colonne del DB
                    foreach (var kvp in _mappaColonne)
                        bulkCopy.ColumnMappings.Add(kvp.Key, kvp.Value.NomeSql);

                    // Opzioni per ottimizzare le prestazioni
                    bulkCopy.BatchSize = batchSize;     // Commit interno per batch
                    bulkCopy.BulkCopyTimeout = 0;       // 0 = nessun timeout

                    // Esegue la copia massiva
                    bulkCopy.WriteToServer(_tabellaDati);
                }

                // Dopo WriteToServer, rowsCopied contiene solo le righe dei batch completi
                // che hanno triggerato l'evento. Dobbiamo ottenere il totale reale.

                // Soluzione 1: Usare il conteggio effettivo della tabella dati
                rowsCopied = _tabellaDati.Rows.Count;

                // Soluzione 2: Oppure, se vuoi mantenere il conteggio progressivo,
                // puoi usare questa logica:
                // rowsCopied = Math.Max(rowsCopied, _tabellaDati.Rows.Count);

                // Salva il numero di righe copiate per l'inserimento nella tabella di controllo
                _cardinalita = (int)rowsCopied;

                //Console.WriteLine($"Inserimento completato. Totale righe copiate: {_cardinalita}");
            }
            // Gestisce le eccezioni.
            catch (Exception)
            {
                // Rilancia l'eccezione per la gestione a livelli superiori.
                throw new InvalidOperationException("inserimento dati fallito"); ;
            }
        }
        #endregion

        #region InserisceDatiAggiornamento
        /// <summary>
        /// Inserisce i dati di aggiornamento nella tabella di controllo degli aggiornamenti, per tenere traccia dell'aggiornamento elaborato e della cardinalità dei dati importati.
        /// </summary>
        private void InserisceDatiAggiornamento()
        {
            // Tenta di inserire i dati di aggiornamento nella tabella di controllo.
            try
            {
                // Assegna il comando SQL per inserire i dati di aggiornamento nella tabella di controllo.
                string sql = $"INSERT INTO [{_database.Configurazione.SchemaTari}].[UTENTI_AGGIORNAMENTI] (aggiornamento, cardinalita) VALUES (@aggiornamento, @cardinalita);";

                // Definisce il comando SQL.
                using (SqlCommand comando = new SqlCommand(sql, _database.Connessione, _transazione))
                {
                    // Aggiunge i parametri
                    comando.Parameters.Add("@aggiornamento", SqlDbType.Char, 8).Value = _aggiornamento;
                    comando.Parameters.Add("@cardinalita", SqlDbType.Int).Value = _cardinalita;

                    // Esegue il comando SQL.
                    comando.ExecuteNonQuery();
                }
            }
            // Gestisce le eccezioni.
            catch (Exception)
            {
                // Rilancia l'eccezione per la gestione a livelli superiori.
                throw new InvalidOperationException("aggiornamento registro fallito"); ;
            }
        }
        #endregion

        #region NormalizzaColonna
        /// <summary>
        /// Normalizza una colonna letta dal file CSV esclusivamente per i campi:
        /// Foglio, Numero, Subalterno, NCF, Fonte aggiornamento NCF e Superficie.
        /// </summary>
        /// <remarks>
        /// Per i soli campi indicati vengono applicate le seguenti regole:
        /// <list type="bullet">
        /// <item><description>rimozione degli spazi a inizio e fine colonna (Trim);</description></item>
        /// <item><description>rimozione degli zero iniziali;</description></item>
        /// <item><description>rimozione della stringa finale <c>",00"</c>;</description></item>
        /// <item><description>conversione della colonna vuota in <c>null</c>.</description></item>
        /// </list>
        /// Tutti gli altri campi non vengono normalizzati.
        /// </remarks>
        /// <param name="nomeColonna">Nome della colonna del file CSV.</param>
        /// <param name="colonna">Valore della colonna così come letto dal CSV.</param>
        /// <returns>Colonna normalizzata oppure valore originale per i campi non soggetti a normalizzazione.</returns>
        private string NormalizzaColonna(string nomeColonna, string colonna)
        {
            // Se la colonna è null, restituisce null.
            if (colonna == null)
                return null;

            // Normalizza il nome della colonna per rendere robusto il confronto.
            string campo = (nomeColonna ?? string.Empty).Trim().ToUpperInvariant();

            // Verifica se il campo rientra tra quelli da normalizzare.
            bool normalizza =
                campo == "FOGLIO" ||
                campo == "NUMERO" ||
                campo == "SUBALTERNO" ||
                campo == "NCF" ||
                campo == "FONTE AGGIORNAMENTO NCF" ||
                campo == "SUPERFICIE";

            // Se il campo non rientra tra quelli previsti, restituisce il valore originale.
            if (!normalizza)
                return colonna;

            // Elimina spazi a inizio/fine.
            colonna = colonna.Trim();

            // Elimina gli zero iniziali.
            colonna = colonna.TrimStart('0');

            // Elimina la stringa finale ",00" se presente.
            if (colonna.EndsWith(",00"))
                colonna = colonna.Substring(0, colonna.Length - 3);

            // Se la colonna è vuota, restituisce null.
            return (colonna.Length == 0) ? null : colonna;
        }
        #endregion

        #region OttieneDati
        /// <summary>
        /// Carica e valida integralmente il file CSV prima di renderlo disponibile al caricamento SQL.
        /// </summary>
        public void OttieneDati()
        {
            // Invalida anche un'eventuale acquisizione precedente se l'apertura del file fallisce.
            AzzeraAcquisizione();

            string fileAggiornamento = Path.GetFullPath(@$"{_database.Configurazione.PercorsoFilesAggiornamento}\{_database.Configurazione.PrefissoFilesAggiornamento}{_aggiornamento}{_database.Configurazione.SuffissoFilesAggiornamento}{_database.Configurazione.EstensioneFilesAggiornamento}");
            char separatoreCsv = _database.Configurazione.SeparatoreCsv[0];

            try
            {
                using (var flusso = File.OpenRead(fileAggiornamento))
                    OttieneDati(flusso, _database.Configurazione.CodificaCsv,
                        separatoreCsv, _database.Configurazione.SeparatoreTerminaleCsv);
            }
            catch
            {
                AzzeraAcquisizione();
                throw;
            }
        }

        // La lettura da Stream permette anche il collaudo con byte sintetici in memoria.
        internal void OttieneDati(Stream flusso, Encoding codifica, char separatoreCsv, bool separatoreTerminale)
        {
            AzzeraAcquisizione();

            try
            {
                using (StreamReader lettore = CreaLettoreCsv(flusso, codifica))
                    OttieneDati(lettore, separatoreCsv, separatoreTerminale);
            }
            catch
            {
                AzzeraAcquisizione();
                throw;
            }
        }

        // Il proprietario del flusso ne mantiene la responsabilità del rilascio.
        private static StreamReader CreaLettoreCsv(Stream flusso, Encoding codifica)
        {
            if (flusso == null || !flusso.CanRead || !flusso.CanSeek)
                throw new InvalidOperationException("flusso CSV non leggibile o non posizionabile");

            if (codifica == null || (codifica.CodePage != 1252 && codifica.CodePage != 65001))
                throw new InvalidOperationException("codifica CSV non configurata o non supportata");

            // Verifica il BOM senza permettere a StreamReader di cambiare codifica.
            long posizione = flusso.Position;
            var prefisso = new byte[4];
            int letti = 0;
            while (letti < prefisso.Length)
            {
                int n = flusso.Read(prefisso, letti, prefisso.Length - letti);
                if (n == 0)
                    break;
                letti += n;
            }

            bool bomUtf8 = letti >= 3 && prefisso[0] == 0xEF && prefisso[1] == 0xBB && prefisso[2] == 0xBF;
            // UTF-32 LE condivide il prefisso di UTF-16 LE.
            bool bomNonSupportato =
                (letti >= 2 && ((prefisso[0] == 0xFF && prefisso[1] == 0xFE)
                    || (prefisso[0] == 0xFE && prefisso[1] == 0xFF)))
                || (letti >= 4 && prefisso[0] == 0x00 && prefisso[1] == 0x00
                    && prefisso[2] == 0xFE && prefisso[3] == 0xFF);

            if (bomNonSupportato || (bomUtf8 && codifica.CodePage != 65001))
                throw new InvalidOperationException("BOM del file CSV incompatibile con la codifica configurata");

            // Il solo BOM UTF-8 coerente con la configurazione viene consumato.
            flusso.Position = posizione + (bomUtf8 ? 3 : 0);

            return new StreamReader(flusso, codifica, detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024, leaveOpen: true);
        }

        // Il TextReader consente di esercitare la stessa validazione con dati sintetici, senza accedere a SQL Server.
        internal void OttieneDati(TextReader lettore, char separatoreCsv, bool separatoreTerminale = false)
        {
            AzzeraAcquisizione();

            try
            {
                string rigaIntestazione = lettore.ReadLine();
                if (string.IsNullOrWhiteSpace(rigaIntestazione))
                    throw new InvalidOperationException("file CSV vuoto o privo di intestazione");

                string[] intestazione = SeparaCampi(rigaIntestazione, separatoreCsv, separatoreTerminale, 1);
                var indicePerNome = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < intestazione.Length; i++)
                {
                    string nomeColonna = intestazione[i].Trim();
                    if (nomeColonna.Length == 0)
                        throw new InvalidOperationException($"intestazione CSV: colonna senza nome in posizione {i + 1}");

                    if (indicePerNome.ContainsKey(nomeColonna))
                        throw new InvalidOperationException($"intestazione CSV: colonna duplicata in posizione {i + 1}");

                    indicePerNome.Add(nomeColonna, i);
                }

                foreach (DataColumn colonna in _tabellaDati.Columns)
                {
                    if (!indicePerNome.ContainsKey(colonna.ColumnName))
                        throw new InvalidOperationException(
                            $"nel file CSV manca la colonna attesa '{colonna.ColumnName}'");
                }

                string riga;
                long numeroRiga = 1;
                while ((riga = lettore.ReadLine()) != null)
                {
                    numeroRiga++;
                    if (string.IsNullOrWhiteSpace(riga))
                        continue;

                    string[] campi = SeparaCampi(riga, separatoreCsv, separatoreTerminale, numeroRiga);

                    if (campi.Length != intestazione.Length)
                        throw new InvalidOperationException(
                            $"riga CSV {numeroRiga}: attesi {intestazione.Length} campi, trovati {campi.Length}");

                    DataRow rigaTabella = _tabellaDati.NewRow();
                    bool contieneDatiUtili = false;

                    foreach (DataColumn colonna in _tabellaDati.Columns)
                    {
                        string valoreNormalizzato = NormalizzaColonna(
                            colonna.ColumnName, campi[indicePerNome[colonna.ColumnName]]);

                        // nvarchar(n) misura unità UTF-16, non caratteri visualizzati.
                        if (valoreNormalizzato != null && valoreNormalizzato.Length > colonna.MaxLength)
                            throw new InvalidOperationException(
                                $"riga CSV {numeroRiga}: la colonna '{colonna.ColumnName}' supera la lunghezza massima {colonna.MaxLength}");

                        // Le virgolette sono caratteri letterali; da sole (anche con spazi)
                        // non devono trasformare una riga senza dati in un record acquisibile.
                        if (valoreNormalizzato != null &&
                            valoreNormalizzato.Any(carattere => carattere != '"' && !char.IsWhiteSpace(carattere)))
                            contieneDatiUtili = true;

                        rigaTabella[colonna.ColumnName] = (object)valoreNormalizzato ?? DBNull.Value;
                    }

                    // Una riga di soli separatori o di valori vuoti non è un record utile.
                    // Anche in presenza di altri record, l'anomalia blocca l'intero snapshot.
                    if (!contieneDatiUtili)
                        throw new InvalidOperationException($"riga CSV {numeroRiga}: nessun dato utile nelle colonne attese");

                    _tabellaDati.Rows.Add(rigaTabella);
                }

                VerificaPresenzaRecord();
                _datiValidati = true;
            }
            catch (DecoderFallbackException)
            {
                AzzeraAcquisizione();
                // Non riportare byte o valori personali nel messaggio diagnostico.
                throw new InvalidOperationException(
                    "sequenza di byte non valida per la codifica CSV configurata. Aggiornamento annullato");
            }
            catch
            {
                // Impedisce il riutilizzo di dati parziali o di una precedente acquisizione.
                AzzeraAcquisizione();
                throw;
            }
        }

        // Dialetto delimitato SEPi: una riga fisica per record e virgolette letterali.
        private static string[] SeparaCampi(string riga, char separatoreCsv, bool separatoreTerminale, long numeroRiga)
        {
            if (separatoreTerminale)
            {
                if (riga.Length == 0 || riga[riga.Length - 1] != separatoreCsv)
                    throw new InvalidOperationException(
                        $"riga CSV {numeroRiga}: separatore terminale obbligatorio assente");

                // Rimuove esattamente il delimitatore di fine riga, mai gli altri separatori.
                // Anche un ultimo campo informativo vuoto mantiene la propria posizione.
                riga = riga.Substring(0, riga.Length - 1);
            }

            return riga.Split(separatoreCsv);
        }

        private void AzzeraAcquisizione()
        {
            _datiValidati = false;
            _cardinalita = 0;
            _tabellaDati.Clear();
        }

        private void VerificaPresenzaRecord()
        {
            if (_tabellaDati == null || _tabellaDati.Rows.Count == 0)
                throw new InvalidOperationException("il flusso CSV non contiene record acquisibili. Aggiornamento annullato");
        }

        private void VerificaDatiValidati()
        {
            VerificaPresenzaRecord();

            if (!_datiValidati)
                throw new InvalidOperationException("il flusso CSV non è stato validato integralmente. Aggiornamento annullato");
        }
        #endregion

        #region VerificaCardinalita
        /// <summary>
        /// Quando configurato, confronta lo snapshot con la cardinalità dell'ultimo
        /// lotto acquisito, prima di qualsiasi modifica alla tabella UTENTI.
        /// </summary>
        private void VerificaCardinalita()
        {
            decimal? soglia = _database.Configurazione.RiduzioneMassimaCardinalitaPercentuale;
            if (!soglia.HasValue)
                return;

            // Delimita lo schema configurato anche se contiene parentesi quadre.
            string schema = "[" + _database.Configurazione.SchemaTari.Replace("]", "]]") + "]";
            string sql = $@"SELECT TOP (1) cardinalita
                            FROM {schema}.[UTENTI_AGGIORNAMENTI]
                            ORDER BY data_ora DESC, aggiornamento DESC;";

            object precedente;
            using (SqlCommand comando = new SqlCommand(sql, _database.Connessione, _transazione))
                precedente = comando.ExecuteScalar();

            if (precedente == null)
            {
                // Un primo caricamento è ammesso solo in assenza di dati già pubblicati.
                string sqlPrimaAcquisizione = $@"SELECT CASE WHEN EXISTS
                    (SELECT 1 FROM {schema}.[UTENTI]) THEN 1 ELSE 0 END;";
                using (SqlCommand comando = new SqlCommand(sqlPrimaAcquisizione, _database.Connessione, _transazione))
                {
                    if (Convert.ToInt32(comando.ExecuteScalar()) != 0)
                        throw new InvalidOperationException(
                            "cardinalità di riferimento assente con dati già presenti in UTENTI. Aggiornamento annullato");
                }

                return;
            }

            // Non si usa una cardinalità storica nulla o zero come riferimento valido.
            if (!(precedente is int cardinalitaPrecedente) || cardinalitaPrecedente <= 0)
                throw new InvalidOperationException(
                    "cardinalità dell'ultimo aggiornamento non valida. Aggiornamento annullato");

            VerificaRiduzioneCardinalita(_tabellaDati.Rows.Count, cardinalitaPrecedente, soglia.Value);
        }

        internal static void VerificaRiduzioneCardinalita(int attuale, int precedente, decimal soglia)
        {
            if (attuale <= 0 || precedente <= 0 || soglia < 0m || soglia > 100m)
                throw new InvalidOperationException("parametri non validi per il controllo della cardinalità");

            // Il confronto tramite prodotti evita arrotondamenti e divisioni per zero.
            if (attuale < precedente && (precedente - attuale) * 100m > precedente * soglia)
                throw new InvalidOperationException(
                    $"riduzione di cardinalità oltre la soglia configurata: precedente={precedente}, attuale={attuale}, soglia={soglia}%");
        }
        #endregion

        #region SovrascriveDati
        /// <summary>
        /// Sovrascrive i dati nel database.
        /// </summary>
        public void SovrascriveDati()
        {
            // Nessuna transazione SQL può iniziare senza un CSV integralmente validato.
            VerificaDatiValidati();

            // Definisce una transazione SQL per garantire che tutte le operazioni di sovrascrittura dei dati vengano eseguite in modo atomico.
            using (SqlTransaction transazione = _database.Connessione.BeginTransaction())
            {
                // Assegna la transazione al campo della classe
                _transazione = transazione;

                // Tenta di sovrascrivere i dati nel database.
                try
                {
                    // Verifica lo snapshot rispetto all'ultimo lotto prima delle operazioni distruttive.
                    VerificaCardinalita();

                    // Cancella i dati esistenti.
                    CancellaDati();

                    // Inserisce i nuovi dati.
                    InserisceDati();

                    // Inserisce i dati di aggiornamento.
                    InserisceDatiAggiornamento();

                    // Se PAP è richiesto, aggiorna il campo PAP.
                    if (_database.Pap) AggiornaPap();

                    // Se tutte le operazioni di sovrascrittura dei dati sono state eseguite con successo, esegue il commit della transazione per rendere permanenti le modifiche al database.
                    _transazione.Commit();
                }
                // Gestisce le eccezioni
                catch
                {
                    // Tenta di eseguire il rollback della transazione in caso di errore.
                    try
                    {
                        // In caso di errore, esegue il rollback della transazione per annullare eventuali modifiche parziali al database
                        _transazione.Rollback();
                    }
                    // Gestisce eventuali eccezioni sollevate durante il rollback.
                    catch
                    {
                        // Ignora eventuali eccezioni sollevate durante il rollback
                    }

                    // Rilancia l'eccezione originale per la gestione a livelli superiori
                    throw;
                }
                // Esegue indipendentemente dal successo o dal fallimento delle operazioni di sovrascrittura dei dati.
                finally
                {
                    // Pulisce il riferimento alla transazione
                    _transazione = null;
                }
            }
        }
        #endregion

        #endregion
    }
    #endregion
}
