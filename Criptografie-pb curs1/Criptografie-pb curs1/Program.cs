using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
//github 
namespace Criptografie_pb_curs1
{
    internal class Program
    {
        static void Main(string[] args)
        {
            CaesarCipher c = new CaesarCipher();
            c.PlainText = "ABC";
            Console.WriteLine(c.CipherText);
            MonoalphabeticSubstitution ms = new MonoalphabeticSubstitution();
            ms.PlainText = "ATTACKATDAWN";
            Console.WriteLine(ms.CipherText);
            Console.WriteLine(ms.EncryptionKey);
        }
    }
}
