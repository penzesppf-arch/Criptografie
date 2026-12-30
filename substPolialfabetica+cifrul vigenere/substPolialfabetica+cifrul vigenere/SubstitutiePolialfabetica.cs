using System;
using System.Collections.Generic;

namespace substPolialfabetica_cifrul_vigenere
{
    public class SubstitutiePolialfabetica
    {
        private const string alfabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private string[] alfabete;
        public SubstitutiePolialfabetica(int n)
        {
            alfabete = new string[n];
            HashSet<string> folosite = new HashSet<string>();
            for (int i = 0; i < n; i++)
            {
                string alfabetNou;
                do
                {
                    char[] litere = alfabet.ToCharArray();

                    //amestecare litere
                    for (int j = litere.Length - 1; j > 0; j--)
                    {
                        Random rnd = new Random();
                        int k = rnd.Next(j + 1);
                        char aux = litere[j];
                        litere[j] = litere[k];
                        litere[k] = aux;
                    }
                    alfabetNou = new string(litere);
                } while (!folosite.Add(alfabetNou));
                alfabete[i] = alfabetNou;
            }
        }
        //afisare alfabete generate
        public void AfisareAlfabete()
        {
            Console.WriteLine("Alfabet normal: " + alfabet);
            for (int i = 0; i < alfabete.Length; i++)
            {
                Console.WriteLine("Alfabet " + (i + 1) + ": " + alfabete[i]);
            }
        }
        //criptare text
        public String Criptare(string text)
        {
            string rezultat = "";
            int j = 0;
            foreach (char c in text.ToUpperInvariant())
            {
                int pozitie = alfabet.IndexOf(c);
                if (pozitie != -1)
                {
                    int nrAlfabet = j % alfabete.Length;
                    rezultat += alfabete[nrAlfabet][pozitie];
                    j++;
                }
                else
                {
                    rezultat += c;
                }
            }
            return rezultat;

        }
        //decriptare text
        public string Decriptare(string text)
        {
            string rezultat = "";
            int j = 0;
            foreach (char c in text.ToUpperInvariant())
            {
                if (alfabet.IndexOf(c) != -1)
                {
                    int nrAlfabet = j % alfabete.Length;
                    int pozitie = alfabete[nrAlfabet].IndexOf(c);
                    rezultat += alfabet[pozitie];
                    j++;
                }
                else
                {
                    rezultat += c;
                }
            }
            return rezultat;
        }

    }


}

