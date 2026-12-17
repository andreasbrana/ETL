using FuzzySharp;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Text.RegularExpressions;

namespace it.pisa.comune.ambiente.sepi.ImportazioneUtenzeTari.Classi
{
    /// <summary>
    /// Strttura degli odonimi
    /// </summary>
    internal struct Odonimo
    {
        // Codice dell'odonimo
        public int codice { get; set; }

        // Denominazione dell'odonimo
        public string denominazione { get; set; }
    }

    /// <summary>
    /// Classe degli odonimi.
    /// </summary>
    internal class Odonimi
    {
        // Configurazione dell'applicazione.
        private readonly Configurazione _configurazione;

        // Database dell'applicazione.
        private readonly Database _database;

        // Lista degli odonimi.
        private readonly List<Odonimo> _listaOdonimi;

        // Dizionario degli odonimi.
        private readonly Dictionary<string, int> _dizionarioOdonimi;

        // Dizionario della mappa di normalizzazione degli odonimi.
        private readonly Dictionary<string, string> _mappaOdonimi;

        /// <summary>
        /// Costruttore della classe Odonimi.
        /// </summary>
        public Odonimi(Configurazione configurazione, Database database)
        {
            // Inizializza la configurazione.
            _configurazione = configurazione;

            // Inizializza il database.
            _database = database;

            // Inizializza la lista degli odonimi.
            //_listaOdonimi = new List<Odonimo>() { };

            // Inizializza il dizionario degli odonimi.
            _dizionarioOdonimi = new Dictionary<string, int>() { };

            // Inizializza la mappa di normalizzazione degli odonimi.
            _mappaOdonimi = new Dictionary<string, string>() { };

            // Acquisce gli odonimi.
            Acquisce();

            // Acquisce la mappa di normalizzazione degli odonimi.
            AcquisceMappaNormalizzazione();
        }

        /// <summary>
        /// Acquisce gli odonimi dal database.
        /// </summary>
        public void Acquisce()
        {
            // Tenta di acquisire gli odonimi.
            try
            {
                // Crea la query per acquisire gli odonimi.
                string query = $"SELECT codice, odonimo AS denominazione FROM [{_configurazione.SchemaStradario}].STRADARIO";

                // Crea il comando per acquisire gli odonimi.
                using (SqlCommand comando = new(query, _database.Connessione))
                {
                    // Esegue il comando per acquisire gli odonimi.
                    using (SqlDataReader lettore = comando.ExecuteReader())
                    {
                        // Legge i dati restituiti dal comando.
                        while (lettore.Read())
                        {
                            /*
                            // Aggiunge l'odonimo alla lista.
                            _listaOdonimi.Add(new Odonimo()
                            {
                                // Codice dell'odonimo.
                                codice = lettore.GetInt32(0),

                                // Denominazione dell'odonimo.
                                denominazione = lettore.GetString(1)
                            });
                            */

                            // Aggiunge l'odonimo al dizionanario odonimi.
                            _dizionarioOdonimi[lettore.GetString(1)] = lettore.GetInt32(0);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Gestisce le eccezioni SQL
                Console.WriteLine($"Errore SQL: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Gestisce altre eccezioni
                Console.WriteLine($"Errore: {ex.Message}");
            }
        }

        /// <summary>
        /// Acquisce la mappa di normalizzazione degli odonimi dal database.
        /// </summary>
        public void AcquisceMappaNormalizzazione()
        {
            //_mappaOdonimi.Add("VIA DI BALDUCCIO GIOVANNI", "VIA GIOVANNI DI BALDUCCIO");

            // Tenta di acquisire la mappa..
            try
            {
                // Crea la query per acquisire la mappa.
                string query = $"SELECT odonimo_errato, odonimo_corretto FROM [{_configurazione.SchemaStradario}].MAPPA_NORMALIZZAZIONE_ODONIMI";

                // Crea il comando per acquisire la mappa.
                using (SqlCommand comando = new(query, _database.Connessione))
                {
                    // Esegue il comando per acquisire la mappa.
                    using (SqlDataReader lettore = comando.ExecuteReader())
                    {
                        // Legge i dati restituiti dal comando.
                        while (lettore.Read())
                        {
                            // Aggiunge gli odonimi alla mappa.
                            _mappaOdonimi.Add(lettore.GetString(0), lettore.GetString(1));
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Gestisce le eccezioni SQL
                Console.WriteLine($"Errore SQL: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Gestisce altre eccezioni
                Console.WriteLine($"Errore: {ex.Message}");
            }
        }

        /// <summary>
        /// Estrae il numero civico da un indirizzo.
        /// </summary>
        /// <param name="indirizzo"></param>Indirizzo da cui estrarre il numero civico.
        /// <returns>Il numero civico estratto.</returns>
        public static string EstraeNumeroCivico(string indirizzo)
        {
            // Tenta di estrarre il numero civico
            try
            {
                // Restituisce il numero civico estratto
                return Regex.Match(indirizzo, @"\d+.*$").Value.Trim();
            }
            // Se si verifica un'eccezione
            catch
            {
                // Restituisce una stringa vuota
                return string.Empty;
            }
        }

        /// <summary>
        /// Normalizza un indirizzo.
        /// </summary>
        /// <param name="indirizzo"></param>Indirizzo da normalizzare.
        /// <returns>L'indirizzo normalizzato.</returns>
        public string NormalizzaIndirizzo(string indirizzo)
        {
            // Inizializza l'indirizzo normalizzato
            string normalizzato = indirizzo.ToUpper();

            // Rimuove gli spazi iniziali e finali dall'indirizzo
            normalizzato = normalizzato.Trim();

            // Rimuove gli spazi multipli dall'indirizzo
            normalizzato = Regex.Replace(normalizzato, @"\s+", " ");

            // Rimuove il numero civico dall'indirizzo
            normalizzato = RimuoveNumeroCivico(normalizzato);

            // Rimuove i caratteri speciali dall'indirizzo
            // normalizzato = Regex.Replace(normalizzato, @"[^A-Z0-9\s]", "");

            // Inizializza la migliore corrispondenza
            string miglioreCorrispondenza = null;

            // Inizializza la migliore distanza Jaro-Winkler
            double miglioreDistanzaJaroWinkler = 0.0;

            // Inizializza il migliore punteggio Fuzzy
            int migliorePunteggioFuzzy = 0;

            foreach (Odonimo odonimo in _listaOdonimi)
            {
                double distanzaJaroWinkler = JaroWinkler.JaroWinklerDistance(normalizzato, odonimo.denominazione);

                int punteggioFuzzy = Fuzz.Ratio(normalizzato, odonimo.denominazione);

                if (distanzaJaroWinkler < miglioreDistanzaJaroWinkler)
                {
                    miglioreDistanzaJaroWinkler = distanzaJaroWinkler;
                    miglioreCorrispondenza = odonimo.denominazione;
                }

                if (punteggioFuzzy > migliorePunteggioFuzzy)
                {
                    migliorePunteggioFuzzy = punteggioFuzzy;
                    miglioreCorrispondenza = odonimo.denominazione;
                }
            }

            // Se con il medodo Jaro-Winkler trova una corrispondenza con almeno la similarità impostata, la accetta subito
            if (miglioreDistanzaJaroWinkler > _configurazione.SogliaDistanzaJaroWinkler)
                // 
                normalizzato = miglioreCorrispondenza;
            // Altrimenti, se con il medodo Fuzzy Matching trova un corrispondenza con almeno la similarità impostata, usa quella
            else if (migliorePunteggioFuzzy > _configurazione.SogliaPunteggioFuzzy)
                //
                normalizzato = miglioreCorrispondenza;
            // Altrimenti, non trovando corrispondenze accettabili, segna l'indirizzo come non trovato
            else
                //
                normalizzato = "SCONOSCIUTO";

            // Restituisce l'indirizzo normalizzato
            return normalizzato;
        }

        /// <summary>
        /// Normalizza un odonimo.
        /// </summary>
        /// <param name="odonimo"></param>Odonimo da normalizzare.
        /// <returns>L'odonimo normalizzato.</returns>
        public string NormalizzaOdonimo(string odonimo)
        {
            // Inizializza l'odonimo normalizzato
            string normalizzato = odonimo.ToUpper();

            // Rimuove gli spazi iniziali e finali dall'odonimo
            normalizzato = normalizzato.Trim();

            // Rimuove gli spazi multipli dall'odonimo
            normalizzato = Regex.Replace(normalizzato, @"\s+", " ");

            // Inizializza la migliore corrispondenza
            string miglioreCorrispondenza = null;

            // Inizializza la migliore distanza Jaro-Winkler
            double miglioreDistanzaJaroWinkler = 0.0;

            // Inizializza il migliore punteggio Fuzzy
            int migliorePunteggioFuzzy = 0;

            // Per ogni chiave nel dizionario inverso
            foreach (string chiave in _dizionarioOdonimi.Keys)
            {
                double distanzaJaroWinkler = JaroWinkler.JaroWinklerDistance(normalizzato, chiave);

                int punteggioFuzzy = Fuzz.Ratio(normalizzato, chiave);

                if (distanzaJaroWinkler < miglioreDistanzaJaroWinkler)
                {
                    miglioreDistanzaJaroWinkler = distanzaJaroWinkler;
                    miglioreCorrispondenza = chiave;
                }

                if (punteggioFuzzy > migliorePunteggioFuzzy)
                {
                    migliorePunteggioFuzzy = punteggioFuzzy;
                    miglioreCorrispondenza = chiave;
                }
            }

            // Se con il metodo Jaro-Winkler trova una corrispondenza con almeno la similarità impostata, la accetta subito
            if (miglioreDistanzaJaroWinkler > _configurazione.SogliaDistanzaJaroWinkler)
            {
                normalizzato = miglioreCorrispondenza;
            }
            // Se con il metodo Fuzzy Matching trova una corrispondenza con almeno la similarità impostata, usa quella
            else if (migliorePunteggioFuzzy > _configurazione.SogliaPunteggioFuzzy)
            {
                normalizzato = miglioreCorrispondenza;
            }
            // Prima di restituire "SCONOSCIUTO", verifica nella mappa di normalizzazione
            else if (_mappaOdonimi.TryGetValue(normalizzato, out string odonimoCorretto))
            {
                normalizzato = odonimoCorretto;
            }
            // Se non trova nulla, restituisce "SCONOSCIUTO"
            else
            {
                normalizzato = "SCONOSCIUTO";
            }

            // Restituisce l'odonimo normalizzato
            return normalizzato;
        }

        /// <summary>
        /// Ottiene il codice di un odonimo.
        /// </summary>
        /// <param name="denominazione">La denominazione dell'odonimo</param>
        /// <returns>Il codice dell'odonimo</returns></returns>
        public int OttieneCodice(string denominazione)
        {
            // Se il dizionario inverso contiene la denominazione
            if (_dizionarioOdonimi.TryGetValue(denominazione, out int codice))
                // Restituisce il codice dell'odonimo
                return codice;
            // Altrimenti
            else
                // Restituisce 0
                return 0;
        }

        /// <summary>
        /// Rimuove il numero civico da un indirizzo.
        /// </summary>
        /// <param name="indirizzo"></param>Indirizzo da cui rimuovere il numero civico.
        /// <returns>L'indirizzo senza il numero civico.</returns>
        public static string RimuoveNumeroCivico(string indirizzo)
        {
            // Tenta di rimuovere il numero civico
            try
            {
                // Restituisce l'indirizzo senza il numero civico
                return Regex.Replace(indirizzo, @"\d+.*$", "").Trim().Replace(",", "");
            }
            // Se si verifica un'eccezione
            catch
            {
                // Restituisce una stringa vuota
                return string.Empty;
            }
        }
    }
}
