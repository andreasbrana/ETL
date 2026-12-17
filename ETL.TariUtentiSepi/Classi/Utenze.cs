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
        private Dictionary<string, string> _mappaColonne;

        // Tabella dati in cui caricare i dati letti dal file CSV.
        private DataTable _tabellaDati;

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
                foreach (var colonnaCsv in _mappaColonne.Keys)
                    _tabellaDati.Columns.Add(colonnaCsv, typeof(string));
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
            _mappaColonne = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Codice soggetto", "codice_soggetto" },
                { "Cognome/Denominazione", "cognome_denominazione" },
                { "Nome", "nome" },
                { "Codice Fiscale", "codice_fiscale" },
                { "Partita IVA", "partita_iva" },
                { "Indirizzo residenza", "indirizzo_residenza" },
                { "Comune residenza", "comune_residenza" },
                { "CAP residenza", "cap_residenza" },
                { "Provincia residenza", "provincia_residenza" },
                { "U.I.", "ui" },
                { "Specie", "specie" },
                { "Denominazione via", "denominazione_via" },
                { "Civico", "civico" },
                { "Bis", "bis" },
                { "CAP U.I.", "cap_ui" },
                { "Domestica/Non domestica", "domestica_non_domestica" },
                { "Data inizio occupazione", "data_inizio_occupazione" },
                { "Data fine occupazione", "data_fine_occupazione" },
                { "Codice tessera", "codice_tessera" },
                { "Tessera piattaforma", "tessera_piattaforma" },
                { "Codice via", "codice_via" },
                { "Categoria", "categoria" },
                { "SubCategoria", "sub_categoria" },
                { "Descrizione categoria", "descrizione_categoria" },
                { "Foglio", "foglio" },
                { "Numero", "numero" },
                { "Subalterno", "subalterno" },
                { "NCF", "ncf" },
                { "Fonte aggiornamento NCF", "fonte_aggiornamento_ncf" },
                { "Superficie", "superficie" }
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
                // Verifica che ci siano dati da inserire
                if (_tabellaDati == null || _tabellaDati.Rows.Count == 0)
                {
                    //Console.WriteLine("Nessun dato da inserire.");
                    _cardinalita = 0;
                    return;
                }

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
                        bulkCopy.ColumnMappings.Add(kvp.Key, kvp.Value);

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
        /// Carica i dati da un file CSV nella tabella dati.
        /// </summary>
        /// <exception cref="InvalidOperationException">Sollevata se il file è vuoto o se mancano colonne attese.</exception>
        public void OttieneDati()
        {
            string fileAggiornamento = Path.GetFullPath(@$"{_database.Configurazione.PercorsoFilesAggiornamento}\{_database.Configurazione.PrefissoFilesAggiornamento}{this._aggiornamento}{_database.Configurazione.SuffissoFilesAggiornamento}{_database.Configurazione.EstensioneFilesAggiornamento}");

            string riga;

            char separatore_csv = _database.Configurazione.SeparatoreCsv[0];

            using (var lettoreStream = new StreamReader(fileAggiornamento))
            {
                string rigaIntestazione = lettoreStream.ReadLine() ?? throw new InvalidOperationException("file CSV vuoto");

                string[] intestazione = rigaIntestazione.Split(separatore_csv);

                var indicePerNome = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < intestazione.Length; i++)
                {
                    string nomeColonna = intestazione[i].Trim();

                    if (nomeColonna.Length > 0 && !indicePerNome.ContainsKey(nomeColonna))
                        indicePerNome.Add(nomeColonna, i);
                }

                foreach (DataColumn colonna in _tabellaDati.Columns)
                {
                    if (!indicePerNome.ContainsKey(colonna.ColumnName))
                        throw new InvalidOperationException(
                            $"nel file CSV manca la colonna attesa '{colonna.ColumnName}'");
                }

                while ((riga = lettoreStream.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(riga))
                        continue;

                    string[] campi = riga.Split(separatore_csv);

                    DataRow rigaTabella = _tabellaDati.NewRow();

                    foreach (DataColumn colonna in _tabellaDati.Columns)
                    {
                        int indice = indicePerNome[colonna.ColumnName];
                        string valoreGrezzo = (indice < campi.Length) ? campi[indice] : null;

                        string valoreNormalizzato = NormalizzaColonna(colonna.ColumnName, valoreGrezzo);

                        rigaTabella[colonna.ColumnName] = (object)valoreNormalizzato ?? DBNull.Value;
                    }

                    _tabellaDati.Rows.Add(rigaTabella);
                }
            }
        }
        #endregion

        #region SovrascriveDati
        /// <summary>
        /// Sovrascrive i dati nel database.
        /// </summary>
        public void SovrascriveDati()
        {
            // Definisce una transazione SQL per garantire che tutte le operazioni di sovrascrittura dei dati vengano eseguite in modo atomico.
            using (SqlTransaction transazione = _database.Connessione.BeginTransaction())
            {
                // Assegna la transazione al campo della classe
                _transazione = transazione;

                // Tenta di sovrascrivere i dati nel database.
                try
                {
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
