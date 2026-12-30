using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace playfair_cipher
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.Write("Introduceti cheia:");
            string cheie = Console.ReadLine() ?? "";
            playfair playfair;
            try
            {
                playfair = new playfair(cheie);

            }
            catch (Exception ex)
            {
                Console.WriteLine("Eroare " + ex.Message);
                return;
            }
            playfair.AfisareMatrice();
            while(true)
            {
                Console.WriteLine("\n=== Cifrul Playfair ===");
                Console.WriteLine("1. Criptare");
                Console.WriteLine("2. Decriptare");
                Console.WriteLine("0. Iesire");

                Console.Write("Alegeti o optiune: ");
                string optiune = Console.ReadLine() ?? "";
                if (optiune == "0")
                {
                    break;
                }
                if(optiune != "1" && optiune != "2")
                {
                    Console.WriteLine("Optiune invalida");
                    continue;
                }
                Console.WriteLine("Introduceti textul:");
                string text = Console.ReadLine() ?? "";

                try
                {
                    if(optiune == "1")
                    
                    Console.WriteLine("Text criptat: " + playfair.Criptare(text));
                    else
                        Console.WriteLine("Text decriptat: " + playfair.Decriptare(text));
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Eroare " + ex.Message);
                }
            }
        }
    }
}
