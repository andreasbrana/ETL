using System;
using System.Data.SqlClient;

namespace ETL.TariUtentiSepi.Classi
{
    /// <summary>Diagnostica applicativa priva di valori del CSV e credenziali.</summary>
    internal sealed class ErroreProcedura : InvalidOperationException
    {
        public ErroreProcedura(string messaggio, Exception causa = null) : base(messaggio, causa) { }

        // I messaggi dei provider possono contenere dati del CSV, percorsi o informazioni di accesso.
        public static string Descrive(Exception errore) => errore switch
        {
            ErroreProcedura => errore.Message,
            SqlException sql => $"errore SQL {sql.Number}",
            _ => $"errore imprevisto ({errore.GetType().Name})"
        };
    }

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
