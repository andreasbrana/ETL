using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ETL.TariUtentiSepi.Classi
{
    /// <summary>Riscontro prodotto all'origine sul lotto definitivo, prima del trasferimento.</summary>
    internal sealed class ManifestCsv
    {
        private readonly long _byte;
        private readonly int _record;
        private readonly string _sha256;

        private ManifestCsv(long dimensione, int record, string sha256)
        {
            _byte = dimensione;
            _record = record;
            _sha256 = sha256;
        }

        // Solo una vera assenza consente la modalità transitoria. File.Exists nasconde anche gli errori di accesso.
        public static FileStream Apre(string csv, bool obbligatorio)
        {
            try
            {
                return File.OpenRead(csv + ".manifest");
            }
            catch (FileNotFoundException)
            {
                if (!obbligatorio)
                    return null;
                throw new ErroreProcedura("manifest del lotto assente");
            }
            catch (Exception causa) when (causa is IOException or UnauthorizedAccessException)
            {
                throw new ErroreProcedura("manifest del lotto non leggibile", causa);
            }
        }

        public static ManifestCsv Legge(Stream flusso, string lotto)
        {
            if (flusso.Length is <= 0 or > 128)
                throw new ErroreProcedura("dimensione del manifest non valida");

            using var lettore = new BinaryReader(flusso, Encoding.ASCII, leaveOpen: true);
            byte[] dati = lettore.ReadBytes(129);
            var campi = Regex.Match(Encoding.ASCII.GetString(dati),
                @"\ASEPI1;([0-9]{8});([1-9][0-9]{0,18});([1-9][0-9]{0,9});([0-9A-Fa-f]{64})(?:\r?\n)?\z");
            if (dati.Length != flusso.Length || !campi.Success ||
                !long.TryParse(campi.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long dimensione) ||
                !int.TryParse(campi.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int record))
                throw new ErroreProcedura("formato del manifest non valido");
            if (campi.Groups[1].Value != lotto)
                throw new ErroreProcedura("lotto del manifest non corrispondente al CSV");
            return new ManifestCsv(dimensione, record, campi.Groups[4].Value);
        }

        public void VerificaDimensione(long dimensione)
        {
            if (dimensione != _byte)
                throw new ErroreProcedura("dimensione CSV diversa dal manifest");
        }

        public void VerificaContenuto(byte[] impronta, long validate)
        {
            if (!string.Equals(BitConverter.ToString(impronta).Replace("-", ""), _sha256, StringComparison.OrdinalIgnoreCase))
                throw new ErroreProcedura("SHA-256 del CSV diverso dal manifest");
            if (validate != _record)
                throw new ErroreProcedura($"conteggio CSV diverso dal manifest, attesi={_record}, validati={validate}");
        }
    }
}
