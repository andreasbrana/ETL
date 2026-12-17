using System;

namespace it.pisa.comune.ambiente.sepi.ImportazioneUtenzeTari.Classi
{
    internal class JaroWinkler
    {
        // Metodo per calcolare la distanza di Jaro-Winkler
        public static double JaroWinklerDistance(string s, string t)
        {
            // Calcola la distanza di Jaro
            double jaroDistance = JaroDistance(s, t);

            // Calcola il prefisso comune (massimo 4 caratteri)
            int prefixLength = 0;
            int maxPrefixLength = Math.Min(4, Math.Min(s.Length, t.Length));

            for (int i = 0; i < maxPrefixLength; i++)
            {
                if (s[i] == t[i])
                {
                    prefixLength++;
                }
                else
                {
                    break;
                }
            }

            // Applica il fattore di scaling di Winkler (default: 0.1)
            double winklerFactor = 0.1;

            // Calcola la distanza di Jaro-Winkler
            double jaroWinklerDistance = jaroDistance + (prefixLength * winklerFactor * (1 - jaroDistance));

            return jaroWinklerDistance;
        }

        // Metodo per calcolare la distanza di Jaro
        private static double JaroDistance(string s, string t)
        {
            int sLen = s.Length;
            int tLen = t.Length;

            if (sLen == 0 || tLen == 0)
                return 0.0;

            // Definisce la distanza massima per i match
            int matchDistance = Math.Max(sLen, tLen) / 2 - 1;

            // Array per memorizzare i match
            bool[] sMatches = new bool[sLen];
            bool[] tMatches = new bool[tLen];

            int matches = 0;
            int transpositions = 0;

            // Trova i match
            for (int i = 0; i < sLen; i++)
            {
                int start = Math.Max(0, i - matchDistance);
                int end = Math.Min(i + matchDistance + 1, tLen);

                for (int j = start; j < end; j++)
                {
                    if (!tMatches[j] && s[i] == t[j])
                    {
                        sMatches[i] = true;
                        tMatches[j] = true;
                        matches++;
                        break;
                    }
                }
            }

            if (matches == 0)
                return 0.0;

            // Trova le trasposizioni
            int k = 0;
            for (int i = 0; i < sLen; i++)
            {
                if (sMatches[i])
                {
                    while (!tMatches[k])
                        k++;

                    if (s[i] != t[k])
                        transpositions++;

                    k++;
                }
            }

            // Calcola la distanza di Jaro
            double jaro = ((double)matches / sLen + (double)matches / tLen + (double)(matches - transpositions / 2) / matches) / 3.0;

            return jaro;
        }
    }

    internal class Levenshtein
    {
        public static int LevenshteinDistance(string s, string t)
        {
            int n = s.Length;
            int m = t.Length;
            int[,] d = new int[n + 1, m + 1];

            if (n == 0) return m;
            if (m == 0) return n;

            for (int i = 0; i <= n; d[i, 0] = i++) ;
            for (int j = 0; j <= m; d[0, j] = j++) ;

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);
                }
            }

            return d[n, m];
        }
    }
}
