using System;

namespace substPolialfabetica_cifrul_vigenere
{
    internal class Program
    {
        static void Main(string[] args)

        {

            SubstitutiePolialfabetica substitutie = null;
            cilindrulJefferson cilindru = null;
            while (true)
            {
                Console.WriteLine("\n=== CRIPTOGRAFIE ===");
                Console.WriteLine("1. Substitutie Polialfabetica");
                Console.WriteLine("2. Vigenere");
                Console.WriteLine("3. Cilindrul Jefferson");
                Console.WriteLine("0. Iesire");

                Console.Write("Alegeti algoritmul: ");
                string alegere = Console.ReadLine() ?? "";

                if (alegere == "0")
                {
                    break;
                }
                if (alegere != "1" && alegere != "2" && alegere != "3")
                {
                    Console.WriteLine("Optiune invalida. Alegeti 1, 2 sau 3.");
                    continue;
                }
                if (alegere == "1" && substitutie == null)


                {
                    Console.WriteLine("Numarul de alfabete: ");

                    if (!int.TryParse(Console.ReadLine(), out int n) || n < 2 || n > 100)
                    {
                        Console.WriteLine("Numar invalid de alfabete. Alegeti intre 2 si 100.");
                        continue;
                    }
                    substitutie = new SubstitutiePolialfabetica(n);
                    substitutie.AfisareAlfabete();
                }
                if (alegere == "3" && cilindru == null)
                {
                    try
                    {
                        cilindru = new cilindrulJefferson();
                        Console.WriteLine("Cilindrul Jefferson - 36 discuri");
                        cilindru.AfisareDiscuri();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Eroare la initializarea cilindrului Jefferson: {ex.Message}");
                        continue;
                    }
                }

                Console.WriteLine("\n1. Criptare");
                Console.WriteLine("2. Decriptare");
                Console.WriteLine("0. Inapoi");

                Console.WriteLine("Alegeti optiunea: ");
                string optiune = Console.ReadLine() ?? "";

                if (optiune == "0")
                {
                    continue;
                }

                if (optiune == "1" && optiune == "2")

                {
                    Console.WriteLine("Optiune invalida. Alegeti 1, 2 sau 0.");
                    continue;
                }

                Console.Write("Introduceti textul: ");
                string text = Console.ReadLine() ?? "";

                string rezultat = "";
                try
                {
                    if (alegere == "1")
                    {
                        if (substitutie == null)
                            continue;
                        if (optiune == "1")
                        {
                            rezultat = substitutie.Criptare(text);
                            Console.WriteLine($"Text criptat: {rezultat}");
                        }
                        else
                        {
                            rezultat = substitutie.Decriptare(text);
                            Console.WriteLine($"Text decriptat: {rezultat}");
                        }
                    }
                    else if (alegere == "2")
                    {
                        Console.WriteLine("Introduceti cheia: ");
                        string cheia = (Console.ReadLine() ?? "").ToUpperInvariant();
                        if (!Vigenere.CheieValida(cheia))
                        {
                            Console.WriteLine("Cheie invalida. Cheia trebuie sa contina doar litere.");
                            continue;
                        }

                        if (optiune == "1")
                            rezultat = Vigenere.Criptare(text, cheia);
                        else
                            rezultat = Vigenere.Decriptare(text, cheia);

                    }
                    else if (alegere == "3")
                    {
                        if (cilindru == null)
                            continue;
                        if (optiune == "1")
                            rezultat = cilindru.Criptare(text);
                        else
                            rezultat = cilindru.Decriptare(text);
                    }

                    Console.WriteLine($"\nRezultat: {rezultat}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Eroare: {ex.Message}");


                }
            }
        }
    }
}
