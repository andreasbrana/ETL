using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace ImportazioneUtenzeTari.Classi
{
    internal class Notifiche
    {
        // Sconsigliato
        /*
        public static async void InviaNotifica(string testo)
        {
            await TrasmetteMessaggioTelegram(testo);
        }
        */

        // Sconsigliato
        public static void InviaNotifica(string testo)
        {
            TrasmetteMessaggioTelegram(testo).Wait(); //Notifiche.InviaNotifica($"{DateTime.Now:yyyy.MM.dd} - UTENZE TARI");
        }

        // Consigliato
        public static async Task InviaMessaggio(string testo)
        {
            await TrasmetteMessaggioTelegram(testo);
        }

        /*
        class Program
        {
            static async Task Main(string[] args)
            {
                await Messaggistica.InviaMessaggio("Messaggio async!");
            }
        }
        */

        private static async Task TrasmetteMessaggioTelegram(string messaggio)
        {
            string botToken = "7617264912:AAGxpR_10Wt0HbQOYKGx_1Zl8C3llnkm5g4";  // Inserisci il token del tuo bot
            string chatId = "78169052";  // Inserisci l'ID della chat (mio ID telegram)

            string url = $"https://api.telegram.org/bot{botToken}/sendMessage?chat_id={chatId}&text={Uri.EscapeDataString(messaggio)}";

            using (HttpClient client = new HttpClient())
            {
                HttpResponseMessage response = await client.GetAsync(url);
                string responseString = await response.Content.ReadAsStringAsync();

                Console.WriteLine("Risposta Telegram: " + responseString);
            }
        }
    }
}
