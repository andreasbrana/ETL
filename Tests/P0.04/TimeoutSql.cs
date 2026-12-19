using System;
using System.Collections.Generic;
using System.IO;
using ETL.TariUtentiSepi.Classi;

namespace ETL.TariUtentiSepi.Tests
{
    internal static partial class Program
    {
        private static IEnumerable<(string Nome, Action<Prova> Esegue)> ProveTimeout()
        {
            const string preparazione = "timeout_preparazione_secondi";
            const string copia = "timeout_copia_secondi";
            foreach (string avvio in new[] { "-a", "-a -p" })
            {
                foreach (var caso in new (string Nome, string Ini, int Preparazione, int Copia)[]
                {
                    ("INI precedente", "", 60, 120),
                    ("solo preparazione", preparazione + "=1", 1, 120),
                    ("solo copia", copia + "=3600", 60, 3600),
                    ("estremi e spazi", preparazione.ToUpperInvariant() + " = 3600 \n" + copia + "= 1 ", 3600, 1)
                })
                    yield return ($"Timeout {avvio}, {caso.Nome}", p =>
                    {
                        File.AppendAllText(p.Ini, "\n" + caso.Ini);
                        p.CreaLotti();
                        p.Verifica(0, $"connessione registro-{Ultimo} utenze-{Ultimo} lettura scrittura rilascio",
                            "aggiornamento importato", avvio);
                        var accesso = p.Db.Configurazione.Accesso;
                        VerificaCondizione(accesso.TimeoutPreparazioneSecondi == caso.Preparazione &&
                            accesso.TimeoutCopiaSecondi == caso.Copia, "limiti non indipendenti");
                    });

                foreach (string chiave in new[] { preparazione, copia })
                {
                    foreach (var caso in new (string Nome, string Valore)[]
                    {
                        ("vuoto", " "), ("zero", "0"), ("negativo", "-1"), ("segno", "+1"),
                        ("decimale", "1.5"), ("testo", Riservato), ("oltre il massimo", "3601"),
                        ("overflow", "2147483648"), ("duplicato", "1\n" + chiave.ToUpperInvariant() + "=1")
                    })
                        yield return ($"{chiave} {avvio}, {caso.Nome}", p =>
                        {
                            File.AppendAllText(p.Ini, $"\n{chiave}={caso.Valore}");
                            p.Verifica(1, "", caso.Nome == "duplicato" ? "duplicato" : "DATABASE-" + chiave,
                                avvio, logAtteso: false);
                            VerificaCondizione(!File.Exists(p.Log) && p.Output.Contains("categoria=Configurazione"),
                                "configurazione respinta troppo tardi");
                        });
                }
            }

            yield return ("Timeout incapsulato e riservatezza", p =>
            {
                var causa = new InvalidOperationException(Riservato, new TimeoutException(Riservato));
                VerificaCondizione(ErroreProcedura.TimeoutScaduto(causa) &&
                    !ErroreProcedura.TimeoutScaduto(new IOException("timeout")), "classificazione dipendente dal testo");
                p.CreaLotti();
                p.Db.Scrittura = () => throw ErroreProcedura.PerTimeout("copia", 4,
                    System.Diagnostics.Stopwatch.StartNew(), causa);
                p.Verifica(1, $"connessione registro-{Ultimo} utenze-{Ultimo} lettura scrittura rilascio",
                    "timeout operazione=copia limite_s=4 attesa_ms=");
            });
        }
    }
}
