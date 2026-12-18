using System;
using System.Data.SqlClient;

namespace ETL.TariUtentiSepi.Classi
{
    /// <summary>
    /// Definisce il contratto minimo per la gestione della connessione
    /// al database utilizzata dalla procedura di importazione.
    /// </summary>
    internal interface IDatabase : IDisposable
    {
        /// <summary>
        /// Configurazione applicativa contenente i parametri di connessione
        /// e lo schema database da utilizzare.
        /// </summary>
        Configurazione Configurazione { get; set; }

        /// <summary>
        /// Connessione SQL Server correntemente associata al database.
        /// </summary>
        SqlConnection Connessione { get; }

        /// <summary>
        /// Connette al database.
        /// </summary>
        /// <param name="errore">Messaggio di errore in caso di connessione non riuscita.</param>
        /// <returns>
        /// Restituisce <c>true</c> se la connessione è avvenuta con successo,
        /// altrimenti <c>false</c>.
        /// </returns>
        bool Connette(out string errore);

        /// <summary>
        /// Restituisce false solo se la lettura del registro conferma l'assenza del lotto.
        /// </summary>
        bool LottoGiaAcquisito(string aggiornamento);

        /// <summary>
        /// Disconnette dal database.
        /// </summary>
        void Disconnette();

        /// <summary>
        /// Verifica lo stato della connessione al database.
        /// </summary>
        /// <returns>
        /// Restituisce <c>true</c> se la connessione è aperta,
        /// altrimenti <c>false</c>.
        /// </returns>
        bool VerificaConnessione();
    }
}
