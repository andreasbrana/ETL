namespace ETL.TariUtentiSepi.Classi
{
    internal enum EsitoImportazione
    {
        Importato,
        GiaAcquisito
    }

    /// <summary>
    /// Definisce il contratto per la gestione
    /// dell'importazione delle utenze TARI.
    /// </summary>
    internal interface IUtenze
    {
        /// <summary>
        /// Carica i dati dal file CSV nella tabella dati.
        /// </summary>
        void OttieneDati();

        /// <summary>
        /// Restituisce la cardinalità riconciliata dopo il commit, oppure
        /// GiaAcquisito e zero righe scritte se un altro processo ha già pubblicato il lotto.
        /// </summary>
        (EsitoImportazione Esito, int Cardinalita) SovrascriveDati();
    }
}