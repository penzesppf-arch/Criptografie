using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace substPolialfabetica_cifrul_vigenere
{
    public class Vigenere
    {
        public static bool CheieValida(string cheie)
        {
            if(cheie.Length == 0)
             return false;
            foreach(char c in cheie)
            { if(c< 'A' || c > 'Z')
                    return false;
            }
            return true;
        }
        public static string Criptare(string text, string cheie)
        {
            string rezultat = "";
            int j = 0;
            text = text.ToUpperInvariant();
            cheie = cheie.ToUpperInvariant();
            if(!CheieValida(cheie))
                throw new ArgumentException("Cheie invalida");
            foreach(char c in text)

            {
                if(c>= 'A' && c <= 'Z')
                {
                    int p= c - 'A';
                    int k = cheie[j % cheie.Length] - 'A';
                   int pozitie = (p + k) % 26;
                    rezultat += (char)('A' + pozitie);
                    j++;
                }
                else
                {
                    rezultat += c;
                }
            }
            return rezultat;
        }
        public static string Decriptare(string text, string cheie)
        {
            string rezultat = "";
            int j = 0;
            text = text.ToUpperInvariant();
            cheie = cheie.ToUpperInvariant();
            if (!CheieValida(cheie))
                throw new ArgumentException("Cheie invalida");
            foreach (char c in text)
            {
                if (c >= 'A' && c <= 'Z')
                {
                    int p = c - 'A';
                    int k = cheie[j % cheie.Length] - 'A';
                    int pozitie = (p - k + 26) % 26;
                    rezultat += (char)('A' + pozitie);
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
