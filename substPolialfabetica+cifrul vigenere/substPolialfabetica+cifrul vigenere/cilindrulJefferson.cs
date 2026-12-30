using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace substPolialfabetica_cifrul_vigenere
{
    internal class cilindrulJefferson
    {
        private static readonly Random rnd = new Random();
        private const string alfabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const int n = 36;
        private readonly string[] discuri;
        private readonly string caleDiscuri = Path.Combine(AppContext.BaseDirectory, "discuri.txt");
        private readonly string caleCuvinte = Path.Combine(AppContext.BaseDirectory, "cuvinte.in");
        public cilindrulJefferson()
        {
            if (File.Exists(caleDiscuri))
            {
                discuri = File.ReadAllLines(caleDiscuri);
                if (discuri.Length != n)
                {
                    throw new Exception($"Fisierul {caleDiscuri} trebuie sa contina exact 36 linii.");
                }
                HashSet<string> folosite = new HashSet<string>();
                for (int i = 0; i < n; i++)
                {
                    discuri[i] = discuri[i].Trim().ToUpperInvariant();
                    if (!DiscValid(discuri[i]) || !folosite.Add(discuri[i]))
                    {
                        throw new Exception($"Fisierul contine discuri invalide.");
                    }
                }
            }

            else
            {
                discuri = new string[n];
                HashSet<string> folosite = new HashSet<string>();
                for (int i = 0; i < n; i++)
                {
                    string discNou;
                    do
                    {
                        char[] litere = alfabet.ToCharArray();
                        for (int j = litere.Length - 1; j > 0; j--)
                        {
                            Random rnd = new Random();
                            int k = rnd.Next(j + 1);
                            char aux = litere[j];
                            litere[j] = litere[k];
                            litere[k] = aux;
                        }
                        discNou = new string(litere);
                    } while (!folosite.Add(discNou));
                    discuri[i] = discNou;
                }
                File.WriteAllLines(caleDiscuri, discuri);
            }
        }

        //verificam daca un disc contine fircare liera o singura data
        private bool DiscValid(string disc)
        {
            if (disc.Length != 26)
                return false;
            HashSet<char> litere = new HashSet<char>();
            foreach (char c in disc)
            {
                if (c < 'A' || c > 'Z' || !litere.Add(c))
                    return false;
            }
            return true;
        }
        //afisam discurile
        public void AfisareDiscuri()
        {
            Console.WriteLine("\n=== CELE 36 DISCURI ===");
            for (int i = 0; i < n; i++)
            {
                Console.WriteLine($"Disc {i + 1}: {discuri[i]}");
            }
        }
        private string PregatireText(string text)
        {
            StringBuilder rezultat = new StringBuilder();
            foreach (char c in text.ToUpperInvariant())
            {
                if (c >= 'A' && c <= 'Z')
                {
                    rezultat.Append(c);
                }
            }
            return rezultat.ToString();
        }
        public string Criptare(string text)
        {
            string mesaj = PregatireText(text);
            if (mesaj.Length == 0)
                return "";
            //completam ultimul bloc cu x
            while (mesaj.Length % n != 0)
            {
                mesaj += 'X';
            }
            StringBuilder rezultat = new StringBuilder();
            for (int start = 0; start < mesaj.Length; start += n)
            {
                int deplasare = rnd.Next(1, 26);
                for (int i = 0; i < n; i++)
                {
                    string disc = discuri[i];
                    char c = mesaj[start + i];
                    int pozitie = disc.IndexOf(c);
                    int pozitieNoua = (pozitie + deplasare) % 26;
                    rezultat.Append(disc[pozitieNoua]);

                }
                if (start + n < mesaj.Length)
                    rezultat.Append(' ');

            }
            return rezultat.ToString();
        }
        private string DecriptareBloc(string bloc, int deplasare)
        {
            StringBuilder rezultat = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                string disc = discuri[i];
                int pozitie = disc.IndexOf(bloc[i]);
                int pozitieNoua = (pozitie - deplasare + 26) % 26;
                rezultat.Append(disc[pozitieNoua]);
            }
            return rezultat.ToString();
        }
        private HashSet<string> CitesteCuvinte()

        {
            HashSet<string> cuvinte = new HashSet<string>();
            if (!File.Exists(caleCuvinte))
            {
                Console.WriteLine($"Fisierul {caleCuvinte} nu exista. Nu se poate decripta.");

                return cuvinte;
            }
            string[] linii = File.ReadAllLines(caleCuvinte);
            foreach (string linie in linii)
            {
                string cuvant = linie.Trim().ToUpperInvariant();
                if (cuvant.Length < 1 || cuvant.Length > 36)
                    continue;
                bool valid = true;
                foreach (char c in cuvant)
                {
                    if (c < 'A' || c > 'Z')
                    {
                        valid = false;
                        break;
                    }
                }
                if (valid)
                    cuvinte.Add(cuvant);
            }
            return cuvinte;
        }
        private int CalculeazaScor(string text, HashSet<string> cuvinte)
        {
            int scor = 0;
            foreach (string cuvant in cuvinte)
            {
                if (text.Contains(cuvant))
                    scor += cuvant.Length * cuvant.Length;
            }
            return scor;
        }
        public string Decriptare(string text)
        {
            string mesaj = PregatireText(text);
            if (mesaj.Length == 0)
                return "";
            if (mesaj.Length % n != 0)
            {
                Console.WriteLine("Textul criptat nu este valid. Lungimea trebuie sa fie multiplu de 36.");
                return "";
            }
            HashSet<string> cuvinte = CitesteCuvinte();
            StringBuilder rezultat = new StringBuilder();
            for (int start = 0; start < mesaj.Length; start += n)
            {
                string bloc = mesaj.Substring(start, n);
                string[] variante = new string[25];
                int scorMaxim = -1;
                int CeaMaiBunaVarianta = 0;
                Console.WriteLine($"\n=== Blocul {start / n + 1} ===");
                for (int deplasare = 1; deplasare <= 25; deplasare++)
                {
                    variante[deplasare - 1] = DecriptareBloc(bloc, deplasare);
                    int scor = CalculeazaScor(variante[deplasare - 1], cuvinte);
                    Console.WriteLine($"Deplasare {deplasare}: {variante[deplasare - 1]} (scor: {scor})");
                    if (scor > scorMaxim)
                    {
                        scorMaxim = scor;
                        CeaMaiBunaVarianta = deplasare - 1;
                    }
                }
                if (scorMaxim > 0)
                {
                    Console.WriteLine($"\nVarianta recomandata: {CeaMaiBunaVarianta + 1}");
                    Console.WriteLine($"Text decriptat: {variante[CeaMaiBunaVarianta]}");
                    Console.WriteLine($"Scor: {scorMaxim}");
                }
                else
                    Console.WriteLine("Nu s-au gasit cuvinte valide in acest bloc.");
                Console.WriteLine("Alegeti varianta corecta (1-25): ");
                int alegere;
                if (!int.TryParse(Console.ReadLine(), out alegere) || alegere < 1 || alegere > 25)
                {
                    Console.WriteLine("Optiune invalida.");
                    return "";
                }
                if (start >= 0)
                    rezultat.Append(' ');
                rezultat.Append(variante[alegere - 1]);
            }
            return rezultat.ToString();
        }
    }
}

