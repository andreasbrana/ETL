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
        public const string USO = "Usa: ETL.TariUtentiSepi.exe -a [-p] | -?";
        private const string HELP =
$@"Importa i dati delle utenze Tari trasmesse da SEPi.
{USO}
  -a   Aggiorna la base dati
  -p   Indica un aggiornamento pianificato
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

        private readonly string _indicatoreLancio;
        private string _nomeFile;

        public Log(bool pianificato)
        {
            _indicatoreLancio = pianificato ? OPERAZIONE_PIANIFICATA : OPERAZIONE_NON_PIANIFICATA;
        }

        public static void VisualizzaIntestazione() => Console.WriteLine(INTESTAZIONE);

        public static void VisualizzaHelp() => Console.WriteLine(HELP);

        public void Avvia(string nomeFile)
        {
            _nomeFile = nomeFile;
            if (!File.Exists(_nomeFile))
                ScriveFile(INTESTAZIONE + RITORNO_A_CAPO);
            Registra("AVVIO PROCEDURA");
        }

        public void Registra(string messaggio)
        {
            string riga = Formatta(messaggio);
            ScriveFile(riga);
            Console.Write(riga);
        }

        public void Conclude(string messaggio)
        {
            string righe = Formatta(messaggio) + RIGA_DIVISORIA + RITORNO_A_CAPO;
            ScriveFile(righe);
            Console.Write(righe);
        }

        public void SegnalaFallimento(string dettaglio)
        {
            string righe = Formatta("FALLIMENTO PROCEDURA - " + dettaglio) + RIGA_DIVISORIA + RITORNO_A_CAPO;
            Console.Error.Write(righe);
            if (_nomeFile == null)
                return;

            try
            {
                ScriveFile(righe);
            }
            catch (ErroreProcedura)
            {
                // Il log può essere la causa stessa del fallimento.
                Console.Error.WriteLine("Impossibile registrare l'esito nel file di log.");
            }
        }

        private string Formatta(string messaggio) =>
            $"{DateTime.Now:dd/MM/yyyy HH:mm:ss} |{_indicatoreLancio}| {messaggio}{RITORNO_A_CAPO}";

        private void ScriveFile(string testo)
        {
            try
            {
                File.AppendAllText(_nomeFile, testo);
            }
            catch (Exception causa)
            {
                throw new ErroreProcedura("scrittura del file di log non riuscita", causa);
            }
        }
    }
}
