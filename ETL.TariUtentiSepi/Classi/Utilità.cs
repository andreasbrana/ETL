using System;                // Namespace per la gestione delle eccezioni
using System.Collections.Generic;
using System.Globalization;  // Namespace per la gestione delle culture

// Namespace del progetto
namespace ETL.TariUtentiSepi.Classi
{
    // Classe interna Uti che contiene metodi di utilità
    internal class Utilità
    {
        /// <summary>
        /// Ottiene la lista di date comprese tra 2 date.
        /// </summary>
        /// <param name="dataDa"></param>
        /// <param name="dataA"></param>
        /// <returns></returns>
        internal static List<string> OttieniDate(string dataDa, string dataA)
        {
            // Verifica che entrambe le date siano valide
            bool isDataDaValid = DateTime.TryParseExact(dataDa,
                                                        "yyyyMMdd",
                                                        CultureInfo.InvariantCulture,
                                                        DateTimeStyles.None,
                                                        out DateTime dataDaParsed);

            bool isDataAValid = DateTime.TryParseExact(dataA,
                                                       "yyyyMMdd",
                                                       CultureInfo.InvariantCulture,
                                                       DateTimeStyles.None,
                                                       out DateTime dataAParsed);

            // Se una delle due date non è valida, restituisci una lista nulla
            if (!isDataDaValid || !isDataAValid)
            {
                return null;
            }

            // Determina le date estreme in ordine crescente
            DateTime dataInizio = dataDaParsed < dataAParsed ? dataDaParsed : dataAParsed;
            DateTime dataFine = dataDaParsed > dataAParsed ? dataDaParsed : dataAParsed;

            // Istanzia la lista delle date
            List<string> date = new();

            // Popola la lista di date in ordine crescente
            for (DateTime data = dataInizio; data <= dataFine; data = data.AddDays(1))
            {
                date.Add(data.ToString("yyyyMMdd"));
            }

            // Restituisci la liste delle date
            return date;
        }

        /// <summary>
        /// Verifica la data nel formato previsto e che sia superiore al giorno attuale.
        /// </summary>
        /// <param name="strData">La data da verificare nel formato "yyyyMMdd"</param>
        /// <returns>True se la data è nel formato previsto e successiva o uguale al 1° gennaio 2017 e precedente al giorno attuale, altrimenti false</returns>
        internal static bool VerificaData(string strData)
        {
            // Verifica se la data è nel formato "yyyyMMdd"
            bool formatoValido = DateTime.TryParseExact(strData, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime data);

            // Definisce la data del 1° gennaio 2017
            DateTime dataIniziale = new (2017, 1, 1);

            // Verifica se la data è successiva o uguale al 1° gennaio 2017 e precedente al giorno attuale
            if (formatoValido && data.Date >= dataIniziale && data.Date < DateTime.Now.Date)
            {
                // Restituisce true se la data è nel formato previsto, successiva o uguale al 1° gennaio 2017 e precedente al giorno attuale
                return true;
            }

            // Restituisce false se la data non è nel formato previsto, non è successiva o uguale al 1° gennaio 2017 o non è precedente al giorno attuale
            return false;
        }
    }
}
