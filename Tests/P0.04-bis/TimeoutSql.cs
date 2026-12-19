using System;
using System.IO;
using System.Text.RegularExpressions;

namespace ETL.TariUtentiSepi.Tests
{
    internal sealed partial class Program
    {
        private void MisuraCaricamento()
        {
            int lotti = 0;
            foreach (int righe in new[] { 10000, 100000 })
            {
                // Il secondo lancio sostituisce uno snapshot della stessa dimensione.
                Carica("Prepara volume di prova", "2026110" + ++lotti, "M", righe, lotti);
                Carica("Misura sostituzione", "2026110" + ++lotti, "N", righe, lotti);
                string finale = UltimoEvento(LeggeLog());
                var tempi = Regex.Match(finale, @"preparazione_ms=\d+ copia_ms=\d+");
                var totale = Regex.Match(finale, @"durata_ms=\d+");
                if (!tempi.Success || !totale.Success)
                    throw new InvalidDataException("Misure del caricamento mancanti.");
                Console.WriteLine($"[P1.01] {_argomenti} righe={righe} {tempi.Value} {totale.Value}");
            }
        }
    }
}
