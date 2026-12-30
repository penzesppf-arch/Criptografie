using System;
using System.Linq;
using System.Text;

namespace playfair_cipher
{
    internal class playfair
    {
        private char[,] matrice = new char[5, 5];
        public playfair(string cheie)
        {
            cheie = PregatireText(cheie);
            if (cheie.Length == 0)
                throw new Exception("Cheia nu poate fi goala");
            string alfabet = "ABCDEFGHIKLMNOPQRSTUVWXYZ";
            string litere = "";
            foreach (char c in cheie + alfabet)
            {
                if (!litere.Contains(c))
                    litere += c;
            }
            int k = 0;
            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    matrice[i, j] = litere[k];
                    k++;
                }
            }
        }
        private string PregatireText(string text)
        {
            StringBuilder rezultat = new StringBuilder();
            foreach (char c in text.ToUpperInvariant())
            {
                if (c >= 'A' && c <= 'Z')
                    rezultat.Append(c=='J' ? 'I' : c);
            }
            return rezultat.ToString();
        }
        private string PregatirePerechi(string text)
        {
            text = PregatireText(text);
            StringBuilder rezultat = new StringBuilder();
            int i = 0;
            while (i < text.Length)
            {
                char a = text[i];
                char b;
                if(i+1<text.Length && text[i+1] != a)
                {
                    b = text[i+1];
                    i += 2;
                }
                else
                {
                    b = a== 'X' ? 'Q' : 'X';
                    i += 1;
                }
                rezultat.Append(a);
                rezultat.Append(b);
            }
            return rezultat.ToString();
        }
        public void AfisareMatrice()
        {
            Console.WriteLine("Matricea Playfair:");
            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    Console.Write(matrice[i, j] + " ");
                }
                Console.WriteLine();
            }
        }
        private void GasestePozitie(char c, out int linie, out int coloana)
        {
            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    if (matrice[i, j] == c)
                    {
                        linie = i;
                        coloana = j;
                        return;
                    }
                }
            }
            throw new Exception("Litera nu se afla in matrice");
        }
        private string Proceseaza(string text,bool criptare)
        {
            StringBuilder rezultat = new StringBuilder();
            int pas = criptare ? 1 : 4;
            for (int i = 0; i < text.Length; i += 2)
            {
                char a = text[i];
                char b = text[i + 1];
             
                GasestePozitie(a, out int l1, out int c1);
                GasestePozitie(b, out int l2, out int c2);
                if (l1 == l2)
                {
                    rezultat.Append(matrice[l1, (c1 + pas) % 5]);
                    rezultat.Append(matrice[l2, (c2 + pas) % 5]);
                }
                else if (c1 == c2)
                {
                    rezultat.Append(matrice[(l1 + pas) % 5, c1]);
                    rezultat.Append(matrice[(l2 + pas) % 5, c2]);
                }
                else
                {
                    rezultat.Append(matrice[l1, c2]);
                    rezultat.Append(matrice[l2, c1]);
                }
            }
            return rezultat.ToString();
        }
        public string Criptare(string text)
        {
          
            return Proceseaza(PregatirePerechi(text), true);
        }
        public string Decriptare(string text)
        {
           text = PregatireText(text);
            if (text.Length % 2 != 0)
                throw new Exception("Textul criptat trebuie sa aiba lungime para");
            return Proceseaza(text, false);
        }
    }
}
