using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ETL.TariUtentiSepi.Tests
{
    // Oracolo indipendente dal codice applicativo. Solo file sintetici delle due suite.
    internal static class FlussoSintetico
    {
        internal const string Intestazione =
            "Codice soggetto;Cognome/Denominazione;Nome;Codice Fiscale;Partita IVA;Indirizzo residenza;" +
            "Comune residenza;CAP residenza;Provincia residenza;U.I.;Specie;Denominazione via;Civico;Bis;" +
            "CAP U.I.;Domestica/Non domestica;Data inizio occupazione;Data fine occupazione;Codice tessera;" +
            "Tessera piattaforma;Codice via;Categoria;SubCategoria;Descrizione categoria;Foglio;Numero;" +
            "Subalterno;NCF;Fonte aggiornamento NCF;Superficie;\n";

        internal static string Csv(string prefisso, int quanti)
        {
            var testo = new StringBuilder(Intestazione);
            for (int i = 1; i <= quanti; i++)
            {
                string[] campi = new string[30];
                campi[0] = $"{prefisso}{i:D7}";
                campi[1] = "Città ’Test’";
                campi[16] = "29/02/2024";
                campi[17] = i == 1 ? "29/02/2024" : i == 2 ? "01/03/2024" : "";
                if (i == 1)
                {
                    campi[24] = " 0007,00 ";
                    campi[25] = "0045/2,00";
                    campi[26] = " 00A  01234,00 ";
                }
                else if (i == 2)
                {
                    campi[24] = "0000,00";
                    campi[25] = "   ";
                }
                campi[27] = i == 1 ? "0003" : i == 2 ? "0000" : "";
                campi[28] = i switch
                {
                    2 => " 00DA  ANAGRAFE,00 ",
                    3 => "000,00",
                    4 => " 00DICHIARAZIONE  UTENTE 1234567890,00 ",
                    _ => ""
                };
                campi[29] = i switch { 1 => "1.234,56", 2 => "0,00", 3 => "0012,00", _ => "0,50" };
                testo.Append(string.Join(";", campi)).Append(";\n");
            }
            return testo.ToString();
        }

        public static string Manifest(string lotto, byte[] csv, int attesi)
        {
            using var sha = SHA256.Create();
            string impronta = BitConverter.ToString(sha.ComputeHash(csv)).Replace("-", "");
            return $"SEPI1;{lotto};{csv.Length};{attesi};{impronta}\n";
        }

        public static void Consegna(string file, string lotto, string testo)
        {
            byte[] dati = Encoding.GetEncoding(1252).GetBytes(testo);
            File.WriteAllBytes(file, dati);
            // Nei casi di intestazione senza dati il parser deve poter segnalare l'errore originale.
            int record = testo.Split('\n').Skip(1).Count(r => !string.IsNullOrWhiteSpace(r));
            File.WriteAllText(file + ".manifest", Manifest(lotto, dati, Math.Max(record, 1)));
        }
    }
}
