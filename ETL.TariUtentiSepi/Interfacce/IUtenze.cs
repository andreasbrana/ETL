namespace ETL.TariUtentiSepi.Classi
{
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
        /// Sovrascrive i dati presenti nel database
        /// con quelli caricati nella tabella dati.
        /// </summary>
        void SovrascriveDati();
    }
}