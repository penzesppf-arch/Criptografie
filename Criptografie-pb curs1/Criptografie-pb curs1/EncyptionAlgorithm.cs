using System.Collections.Generic;
using System.Text;

namespace Criptografie_pb_curs1
{
    abstract public class EncyptionAlgorithm
    {
        protected string plainText = "";
        protected string cipherText = "";
        protected Dictionary<char, char> encryptionKey = new Dictionary<char, char>();
        protected Dictionary<char, char> decryptionKey = new Dictionary<char, char>();
                    abstract public void Encrypt();
        abstract public void Decrypt();
        abstract protected void GenerateEncryptionKey();
        abstract protected void GenerateDecryptionKey();
        public string PlainText
        {
            get
            {
                return plainText;
            }
            set
            {
                plainText = value;
                Encrypt();
            }
        }
        public string CipherText
        {
            get
            {
                return cipherText;
            }
            set
            {
                cipherText = value;
                Decrypt();
            }
        }
        public string EncryptionKey
        {
            get
            {
                StringBuilder sb = new StringBuilder();
                foreach (char c in encryptionKey.Values)

                    sb.Append(c);
                return sb.ToString();
            }
        }
        public string DecryptionKey
        {
            get
            {
                StringBuilder sb = new StringBuilder();
                foreach (char c in decryptionKey.Values)
                    sb.Append(c);
                return sb.ToString();
            }
        }
    }
}
