using System;

namespace ETL.TariUtentiSepi.Classi
{
    // Definisce l'eccezione personalizzata NomeException
    public class NomeException : Exception
    {
        // Costruttore predefinito
        public NomeException() : base() { }

        // Costruttore con un messaggio di errore
        public NomeException(string messaggio) : base(messaggio) { }

        // Costruttore con un messaggio di errore e un'eccezione interna
        public NomeException(string messaggio, Exception innerException)
            : base(messaggio, innerException) { }

        // Puoi aggiungere ulteriori proprietà o metodi se necessario
        public int codiceErrore { get; set; }
    }
}
