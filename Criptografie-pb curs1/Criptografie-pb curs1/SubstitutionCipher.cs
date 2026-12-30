using System.Collections.Generic;

namespace Criptografie_pb_curs1
{
    abstract public class SubstitutionCipher : EncyptionAlgorithm
    {
        protected string Substitute(string message, Dictionary<char, char> key)
        {
            List<char> buffer = new List<char>();
            foreach (char c in message)
            {
                if (key.ContainsKey(c))
                    buffer.Add(key[c]);
                else
                    buffer.Add(c);
            }
            return new string(buffer.ToArray());
        }
        public override void Decrypt()
        {
            plainText = Substitute(cipherText, decryptionKey);
        }
        public override void Encrypt()
        {
            cipherText = Substitute(plainText, encryptionKey);
        }
    }
}
