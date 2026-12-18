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
    internal partial class Utenze : IUtenze
    {
        #region Campi
        // Aggiornamento da elaborare
        private readonly string _aggiornamento;

        // Database dell'applicazione
        private readonly IDatabase _database;
        private readonly Esecuzione _esecuzione;
        private readonly Action<SqlTransaction> _conferma;

        private string SchemaSql => "[" + _database.Configurazione.SchemaTari.Replace("]", "]]") + "]";
        private string TabellaUtenti => SchemaSql + ".[UTENTI]";
        private string Registro => SchemaSql + ".[UTENTI_AGGIORNAMENTI]";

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
        public Utenze(IDatabase database, string aggiornamento, Esecuzione esecuzione)
            : this(database, aggiornamento, esecuzione, transazione => transazione.Commit()) { }

        internal Utenze(IDatabase database, string aggiornamento, Esecuzione esecuzione, Action<SqlTransaction> conferma)
        {
            _esecuzione = esecuzione ?? throw new ArgumentNullException(nameof(esecuzione));
            _conferma = conferma ?? throw new ArgumentNullException(nameof(conferma));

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

        #region CancellaDati
        /// <summary>
        /// Cancella i dati esistenti nel database prima di inserire quelli nuovi, per garantire che i dati siano sovrascritti correttamente.
        /// </summary>
        private void CancellaDati()
        {
            try
            {
                using SqlCommand comando = new($"{SchemaSql}.[PreparaCaricamento]", _database.Connessione, _transazione)
                {
                    CommandType = CommandType.StoredProcedure,
                    CommandTimeout = 0
                };
                comando.ExecuteNonQuery();
            }
            catch (Exception causa)
            {
                throw new ErroreProcedura($"preparazione del caricamento fallita ({ErroreProcedura.Descrive(causa)})", causa);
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
            try
            {
                // Senza ALTER sulla tabella non è consentito saltare vincoli o trigger.
                const SqlBulkCopyOptions opzioni = SqlBulkCopyOptions.KeepNulls |
                    SqlBulkCopyOptions.CheckConstraints | SqlBulkCopyOptions.FireTriggers;
                using SqlBulkCopy copia = new(_database.Connessione, opzioni, _transazione);
                copia.DestinationTableName = TabellaUtenti;
                // Tutti i batch partecipano alla stessa transazione esterna.
                copia.BatchSize = 10000;
                copia.BulkCopyTimeout = 0;
                foreach (var colonna in _mappaColonne)
                    copia.ColumnMappings.Add(colonna.Key, colonna.Value.NomeSql);

                copia.WriteToServer(_tabellaDati);
            }
            catch (Exception causa)
            {
                throw new ErroreProcedura($"inserimento dati fallito ({ErroreProcedura.Descrive(causa)})", causa);
            }
        }
        #endregion

        #region Riconciliazione
        private int VerificaRigheCaricate()
        {
            using SqlCommand comando = new($"SELECT COUNT_BIG(*) FROM {TabellaUtenti}",
                _database.Connessione, _transazione);
            long presenti = (long)comando.ExecuteScalar();
            int attese = _tabellaDati.Rows.Count;
            if (presenti != attese)
                throw new ErroreProcedura(
                    $"riconciliazione UTENTI fallita per il lotto {_aggiornamento}, attese={attese}, presenti={presenti}");

            return (int)presenti;
        }

        private void InserisceDatiAggiornamento(int cardinalita, Guid esecuzione)
        {
            try
            {
                string sql = $@"INSERT INTO {Registro} (aggiornamento, cardinalita, id_esecuzione)
                                VALUES (@aggiornamento, @cardinalita, @esecuzione)";
                using SqlCommand comando = new(sql, _database.Connessione, _transazione);
                comando.Parameters.Add("@aggiornamento", SqlDbType.Char, 8).Value = _aggiornamento;
                comando.Parameters.Add("@cardinalita", SqlDbType.Int).Value = cardinalita;
                comando.Parameters.Add("@esecuzione", SqlDbType.UniqueIdentifier).Value = esecuzione;
                comando.ExecuteNonQuery();
            }
            catch (Exception causa)
            {
                throw new ErroreProcedura("aggiornamento registro fallito", causa);
            }
        }

        private void VerificaRegistrazione(int cardinalita, Guid esecuzione)
        {
            // Una SELECT separata osserva anche gli effetti di eventuali trigger.
            string sql = $"SELECT cardinalita, id_esecuzione FROM {Registro} WHERE aggiornamento = @aggiornamento";
            using SqlCommand comando = new(sql, _database.Connessione, _transazione);
            comando.Parameters.Add("@aggiornamento", SqlDbType.Char, 8).Value = _aggiornamento;
            using SqlDataReader lettore = comando.ExecuteReader();
            if (!lettore.Read() || lettore.IsDBNull(0) || lettore.GetInt32(0) != cardinalita ||
                lettore.IsDBNull(1) || lettore.GetGuid(1) != esecuzione || lettore.Read())
                throw new ErroreProcedura(
                    $"riconciliazione registro fallita per il lotto {_aggiornamento}, attesa una registrazione con cardinalità {cardinalita}");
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
            IniziaLettura();

            Configurazione configurazione = _database.Configurazione;
            string fileAggiornamento = Path.Combine(configurazione.PercorsoFilesAggiornamento,
                $"{configurazione.PrefissoFilesAggiornamento}{_aggiornamento}{configurazione.SuffissoFilesAggiornamento}{configurazione.EstensioneFilesAggiornamento}");
            try
            {
                // FileShare.Read consente altre letture, ma su Windows esclude scrittori e sostituzioni.
                using var csv = File.OpenRead(fileAggiornamento);
                _esecuzione.Fase = Fase.IntegritaSorgente;
                if (csv.Length == 0)
                    throw new ErroreProcedura("file CSV vuoto o privo di intestazione");
                int? stabilita = configurazione.StabilitaSoloCsvSecondi;
                using var controllo = ManifestCsv.Apre(fileAggiornamento, obbligatorio: !stabilita.HasValue);
                _esecuzione.ConManifest = controllo != null;
                var manifest = controllo == null ? null : ManifestCsv.Legge(controllo, _aggiornamento);
                long dimensione = csv.Length;
                DateTime modifica = File.GetLastWriteTimeUtc(fileAggiornamento);
                if (manifest != null)
                    manifest.VerificaDimensione(dimensione);
                else if (modifica <= DateTime.FromFileTimeUtc(0) ||
                    DateTime.UtcNow - modifica < TimeSpan.FromSeconds(stabilita.Value))
                    throw new ErroreProcedura("CSV non ancora stabile, riprovare al prossimo avvio");

                using SHA256 sha = manifest == null ? null : SHA256.Create();
                OttieneDati(csv, configurazione.CodificaCsv, configurazione.SeparatoreCsv[0],
                    configurazione.SeparatoreTerminaleCsv, sha);

                _esecuzione.Fase = Fase.IntegritaSorgente;
                if (csv.Position != dimensione || csv.Length != dimensione ||
                    File.GetLastWriteTimeUtc(fileAggiornamento) != modifica)
                    throw new ErroreProcedura("CSV modificato durante la lettura");
                if (manifest != null)
                    manifest.VerificaContenuto(sha.Hash, _esecuzione.Validate);
                else
                {
                    // Non ignorare un controllo arrivato mentre si leggeva il CSV.
                    using var tardivo = ManifestCsv.Apre(fileAggiornamento, obbligatorio: false);
                    if (tardivo != null)
                        throw new ErroreProcedura("manifest arrivato durante la lettura, ripetere la verifica");
                }
            }
            catch (IOException causa) when ((causa.HResult & 0xFFFF) is 32 or 33)
            {
                AzzeraAcquisizione();
                _esecuzione.Fase = Fase.IntegritaSorgente;
                throw new ErroreProcedura("CSV occupato o in scrittura, riprovare al prossimo avvio", causa);
            }
            catch
            {
                AzzeraAcquisizione();
                throw;
            }
        }

        // La lettura da Stream permette anche il collaudo con byte sintetici in memoria.
        internal void OttieneDati(Stream flusso, Encoding codifica, char separatoreCsv, bool separatoreTerminale,
            SHA256 sha = null)
        {
            IniziaLettura();

            try
            {
                using (StreamReader lettore = CreaLettoreCsv(flusso, codifica, sha))
                    OttieneDati(lettore, separatoreCsv, separatoreTerminale);
            }
            catch
            {
                AzzeraAcquisizione();
                throw;
            }
        }

        // Il proprietario del flusso ne mantiene la responsabilità del rilascio.
        private static StreamReader CreaLettoreCsv(Stream flusso, Encoding codifica, SHA256 sha)
        {
            if (flusso == null || !flusso.CanRead || !flusso.CanSeek)
                throw new ErroreProcedura("flusso CSV non leggibile o non posizionabile");

            if (codifica == null || (codifica.CodePage != 1252 && codifica.CodePage != 65001))
                throw new ErroreProcedura("codifica CSV non configurata o non supportata");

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
                throw new ErroreProcedura("BOM del file CSV incompatibile con la codifica configurata");

            // Il solo BOM UTF-8 coerente con la configurazione viene consumato.
            flusso.Position = posizione + (bomUtf8 ? 3 : 0);

            // L'impronta comprende il BOM e gli stessi byte consegnati al decoder, senza riaprire il CSV.
            if (sha != null)
            {
                if (bomUtf8)
                    sha.TransformBlock(prefisso, 0, 3, prefisso, 0);
                flusso = new CryptoStream(flusso, sha, CryptoStreamMode.Read, leaveOpen: true);
            }
            return new StreamReader(flusso, codifica, detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024, leaveOpen: sha == null);
        }

        // Il TextReader consente di esercitare la stessa validazione con dati sintetici, senza accedere a SQL Server.
        internal void OttieneDati(TextReader lettore, char separatoreCsv, bool separatoreTerminale = false)
        {
            IniziaLettura();
            _esecuzione.Fase = Fase.Validazione;

            try
            {
                string rigaIntestazione = lettore.ReadLine();
                if (string.IsNullOrWhiteSpace(rigaIntestazione))
                    throw new ErroreProcedura("file CSV vuoto o privo di intestazione");

                string[] intestazione = SeparaCampi(rigaIntestazione, separatoreCsv, separatoreTerminale, 1);
                var indicePerNome = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < intestazione.Length; i++)
                {
                    string nomeColonna = intestazione[i].Trim();
                    if (nomeColonna.Length == 0)
                        throw new ErroreProcedura($"intestazione CSV: colonna senza nome in posizione {i + 1}");

                    if (indicePerNome.ContainsKey(nomeColonna))
                        throw new ErroreProcedura($"intestazione CSV: colonna duplicata in posizione {i + 1}");

                    indicePerNome.Add(nomeColonna, i);
                }

                foreach (DataColumn colonna in _tabellaDati.Columns)
                {
                    if (!indicePerNome.ContainsKey(colonna.ColumnName))
                        throw new ErroreProcedura(
                            $"nel file CSV manca la colonna attesa '{colonna.ColumnName}'");
                }

                string riga;
                long numeroRiga = 1;
                while ((riga = lettore.ReadLine()) != null)
                {
                    numeroRiga++;
                    if (string.IsNullOrWhiteSpace(riga))
                        continue;

                    _esecuzione.Lette++;
                    string[] campi = SeparaCampi(riga, separatoreCsv, separatoreTerminale, numeroRiga);

                    if (campi.Length != intestazione.Length)
                        throw new ErroreProcedura(
                            $"riga CSV {numeroRiga}: attesi {intestazione.Length} campi, trovati {campi.Length}");

                    DataRow rigaTabella = _tabellaDati.NewRow();
                    bool contieneDatiUtili = false;

                    foreach (DataColumn colonna in _tabellaDati.Columns)
                    {
                        string valoreNormalizzato = NormalizzaColonna(
                            colonna.ColumnName, campi[indicePerNome[colonna.ColumnName]]);

                        // nvarchar(n) misura unità UTF-16, non caratteri visualizzati.
                        if (valoreNormalizzato != null && valoreNormalizzato.Length > colonna.MaxLength)
                            throw new ErroreProcedura(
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
                        throw new ErroreProcedura($"riga CSV {numeroRiga}: nessun dato utile nelle colonne attese");

                    _tabellaDati.Rows.Add(rigaTabella);
                    _esecuzione.Validate++;
                }

                VerificaPresenzaRecord();
                _datiValidati = true;
            }
            catch (DecoderFallbackException)
            {
                AzzeraAcquisizione();
                // Non riportare byte o valori personali nel messaggio diagnostico.
                throw new ErroreProcedura(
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
                    throw new ErroreProcedura(
                        $"riga CSV {numeroRiga}: separatore terminale obbligatorio assente");

                // Rimuove esattamente il delimitatore di fine riga, mai gli altri separatori.
                // Anche un ultimo campo informativo vuoto mantiene la propria posizione.
                riga = riga.Substring(0, riga.Length - 1);
            }

            return riga.Split(separatoreCsv);
        }

        private void IniziaLettura()
        {
            AzzeraAcquisizione();
            _esecuzione.Lette = _esecuzione.Validate = 0;
            _esecuzione.Fase = Fase.Lettura;
        }

        // In caso di errore conservare i contatori, anche quando si invalidano i dati.
        private void AzzeraAcquisizione()
        {
            _datiValidati = false;
            _tabellaDati.Clear();
        }

        private void VerificaPresenzaRecord()
        {
            if (_tabellaDati == null || _tabellaDati.Rows.Count == 0)
                throw new ErroreProcedura("il flusso CSV non contiene record acquisibili. Aggiornamento annullato");
        }

        private void VerificaDatiValidati()
        {
            VerificaPresenzaRecord();

            if (!_datiValidati)
                throw new ErroreProcedura("il flusso CSV non è stato validato integralmente. Aggiornamento annullato");
        }
        #endregion

        #region Concorrenza
        private void AcquisisceBlocco(SqlTransaction transazione)
        {
            // Il nome del lock è binario. L'ID SQL identifica la stessa tabella anche
            // con grafie diverse dello schema e per lotti di date diverse.
            const string sql = @"
                DECLARE @id int = OBJECT_ID(@tabella, N'U');
                IF @id IS NULL THROW 51000, 'UTENTI non disponibile.', 1;
                DECLARE @risorsa nvarchar(255) = CONCAT(N'ETL.TariUtentiSepi:UTENTI:', @id);
                DECLARE @esito int;
                EXEC @esito = sys.sp_getapplock @Resource = @risorsa, @DbPrincipal = 'public',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                SELECT @esito;";
            using SqlCommand comando = new(sql, transazione.Connection, transazione);
            comando.Parameters.Add("@tabella", SqlDbType.NVarChar, 300).Value = TabellaUtenti;
            object esito = comando.ExecuteScalar();
            if (esito is -1)
                throw new ErroreProcedura($"timeout del blocco di caricamento per il lotto {_aggiornamento}");
            if (esito is not (0 or 1))
                throw new ErroreProcedura($"blocco di caricamento non acquisito per il lotto {_aggiornamento}");
        }

        private bool LottoGiaPubblicato()
        {
            // Le date yyyyMMdd si ordinano cronologicamente. La ricerca parte dal
            // lotto corrente per riconoscere prima un duplicato, anche storico.
            string sql = $@"SELECT TOP (1) aggiornamento FROM {Registro} WITH (UPDLOCK, HOLDLOCK)
                            WHERE aggiornamento >= @lotto ORDER BY aggiornamento";
            using SqlCommand comando = new(sql, _database.Connessione, _transazione);
            comando.Parameters.Add("@lotto", SqlDbType.Char, 8).Value = _aggiornamento;
            object lotto = comando.ExecuteScalar();
            if (lotto == null)
                return false;
            if (_aggiornamento.Equals(lotto))
                return true;

            throw new ErroreProcedura($"lotto {_aggiornamento} superato da un aggiornamento più recente");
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

            string sql = $@"SELECT TOP (1) cardinalita
                            FROM {Registro}
                            ORDER BY data_ora DESC, aggiornamento DESC;";

            object precedente;
            using (SqlCommand comando = new SqlCommand(sql, _database.Connessione, _transazione))
                precedente = comando.ExecuteScalar();

            if (precedente == null)
            {
                // Un primo caricamento è ammesso solo in assenza di dati già pubblicati.
                string sqlPrimaAcquisizione = $@"SELECT CASE WHEN EXISTS
                    (SELECT 1 FROM {TabellaUtenti}) THEN 1 ELSE 0 END;";
                using (SqlCommand comando = new SqlCommand(sqlPrimaAcquisizione, _database.Connessione, _transazione))
                {
                    if (Convert.ToInt32(comando.ExecuteScalar()) != 0)
                        throw new ErroreProcedura(
                            "cardinalità di riferimento assente con dati già presenti in UTENTI. Aggiornamento annullato");
                }

                return;
            }

            // Non si usa una cardinalità storica nulla o zero come riferimento valido.
            if (!(precedente is int cardinalitaPrecedente) || cardinalitaPrecedente <= 0)
                throw new ErroreProcedura(
                    "cardinalità dell'ultimo aggiornamento non valida. Aggiornamento annullato");

            VerificaRiduzioneCardinalita(_tabellaDati.Rows.Count, cardinalitaPrecedente, soglia.Value);
        }

        internal static void VerificaRiduzioneCardinalita(int attuale, int precedente, decimal soglia)
        {
            if (attuale <= 0 || precedente <= 0 || soglia < 0m || soglia > 100m)
                throw new ErroreProcedura("parametri non validi per il controllo della cardinalità");

            // Il confronto tramite prodotti evita arrotondamenti e divisioni per zero.
            if (attuale < precedente && (precedente - attuale) * 100m > precedente * soglia)
                throw new ErroreProcedura(
                    $"riduzione di cardinalità oltre la soglia configurata: precedente={precedente}, attuale={attuale}, soglia={soglia}%");
        }
        #endregion

        #region SovrascriveDati
        /// <summary>
        /// Sovrascrive i dati nel database.
        /// </summary>
        public (EsitoImportazione Esito, int Cardinalita) SovrascriveDati()
        {
            VerificaDatiValidati();
            Guid esecuzione = _esecuzione.Id;
            int cardinalita = 0;
            bool commitAvviato = false;

            try
            {
                using SqlTransaction transazione = _database.Connessione.BeginTransaction();
                _transazione = transazione;
                try
                {
                    _esecuzione.Fase = Fase.Concorrenza;
                    AcquisisceBlocco(transazione);
                    if (LottoGiaPubblicato())
                    {
                        transazione.Commit();
                        return (EsitoImportazione.GiaAcquisito, 0);
                    }

                    _esecuzione.Fase = Fase.Integrita;
                    VerificaSchemaRegistro();
                    VerificaCardinalita();
                    _esecuzione.Fase = Fase.Caricamento;
                    CancellaDati();
                    InserisceDati();
                    _esecuzione.Fase = Fase.Integrita;
                    cardinalita = VerificaRigheCaricate();
                    _esecuzione.Fase = Fase.Registro;
                    InserisceDatiAggiornamento(cardinalita, esecuzione);
                    _esecuzione.Fase = Fase.Integrita;
                    VerificaRegistrazione(cardinalita, esecuzione);
                    VerificaRigheCaricate();
                }
                catch (Exception erroreCaricamento)
                {
                    try
                    {
                        transazione.Rollback();
                    }
                    catch (Exception erroreRollback)
                    {
                        _esecuzione.Fase = Fase.Rollback;
                        _esecuzione.Caricate = null;
                        throw new ErroreProcedura(
                            $"{ErroreProcedura.Descrive(erroreCaricamento)}. Rollback non riuscito, verificare il lotto {_aggiornamento}",
                            new AggregateException(erroreCaricamento, erroreRollback));
                    }
                    throw;
                }

                // Da qui in poi un errore non dimostra che SQL Server abbia annullato la scrittura.
                _esecuzione.Fase = Fase.Commit;
                _esecuzione.Caricate = null;
                commitAvviato = true;
                _conferma(transazione);
                return (EsitoImportazione.Importato, cardinalita);
            }
            catch (Exception errore) when (commitAvviato)
            {
                // Il using ha già rilasciato la transazione originale.
                throw DiagnosticaCommit(esecuzione, cardinalita, errore);
            }
            finally
            {
                _transazione = null;
            }
        }
        #endregion

        #endregion
    }
    #endregion
}
