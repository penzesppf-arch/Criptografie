using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace cifruBloc
{
    // Formatul .enc:
    // CBLK | versiune | algoritm | mod | padding |
    // lungime IV | lungime originala | IV |
    // date criptate | HMAC-SHA256

    public static class FileCipher
    {
        private const int TagLength = 32;

        private static readonly byte[] Magic =
            Encoding.ASCII.GetBytes("CBLK");

        public sealed class Result
        {
            public byte[] Key { get; set; } = Array.Empty<byte>();
            public byte[] IV { get; set; } = Array.Empty<byte>();
            public int AlgorithmIndex { get; set; }
            public int ModeIndex { get; set; }
            public int PaddingIndex { get; set; }
        }

        // CRIPTARE
        public static async Task<Result> EncryptAsync(
            string inputPath,
            string outputPath,
            int algorithmIndex,
            int modeIndex,
            int paddingIndex,
            byte[]? requestedKey)
        {
            CheckPaths(inputPath, outputPath);
            CheckOptions(algorithmIndex, modeIndex, paddingIndex);

            using SymmetricAlgorithm algorithm =
                MakeAlgorithm(algorithmIndex);

            if (requestedKey == null)
                algorithm.GenerateKey();
            else
                algorithm.Key = requestedKey;

            byte[] key = algorithm.Key;

            algorithm.GenerateIV();

            byte[] iv = modeIndex == 0
                ? Array.Empty<byte>()
                : algorithm.IV;

            string tempPath = TemporaryPath(outputPath);

            try
            {
                using (var source = new FileStream(
                    inputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var output = new FileStream(
                    tempPath, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None))
                {
                    // Scriem antetul fisierului criptat
                    using (var header = new BinaryWriter(
                        output, Encoding.UTF8, leaveOpen: true))
                    {
                        header.Write(Magic);
                        header.Write((byte)1);
                        header.Write((byte)algorithmIndex);
                        header.Write((byte)modeIndex);
                        header.Write((byte)paddingIndex);
                        header.Write((byte)iv.Length);
                        header.Write(source.Length);
                        header.Write(iv);
                        header.Flush();
                    }

                    if (modeIndex == 2)
                    {
                        // OFB
                        await ProcessOfbAsync(
                            source, output, algorithm, iv,
                            source.Length, paddingIndex, true);
                    }
                    else if (modeIndex == 4 &&
                        source.Length % (algorithm.BlockSize / 8) != 0)
                    {
                        // CTS cu ultimul bloc incomplet
                        await EncryptCtsAsync(
                            source, output, algorithm, iv,
                            source.Length);
                    }
                    else
                    {
                        // ECB, CBC, CFB si CTS aliniat
                        SetupBuiltInMode(
                            algorithm, modeIndex, paddingIndex);

                        using var encryptor =
                            algorithm.CreateEncryptor();

                        using var crypto = new CryptoStream(
                            output, encryptor,
                            CryptoStreamMode.Write,
                            leaveOpen: true);

                        await source.CopyToAsync(crypto);
                        crypto.FlushFinalBlock();
                    }
                }

                // Calculam HMAC pentru verificarea integritatii
                byte[] tag;

                using (var read = File.OpenRead(tempPath))
                {
                    tag = await CalculateHmacAsync(
                        read, read.Length, key);
                }

                using (var append = new FileStream(
                    tempPath, FileMode.Append, FileAccess.Write))
                {
                    await append.WriteAsync(tag, 0, tag.Length);
                }

                PublishOutput(tempPath, outputPath);

                return new Result
                {
                    Key = key,
                    IV = iv,
                    AlgorithmIndex = algorithmIndex,
                    ModeIndex = modeIndex,
                    PaddingIndex = paddingIndex
                };
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }

        // DECRIPTARE
        public static async Task<Result> DecryptAsync(
            string inputPath,
            string outputPath,
            byte[] key)
        {
            CheckPaths(inputPath, outputPath);

            if (key == null || key.Length == 0)
                throw new ArgumentException(
                    "Introdu cheia folosita la criptare.");

            using var source = new FileStream(
                inputPath, FileMode.Open,
                FileAccess.Read, FileShare.Read);

            if (source.Length < 17 + TagLength)
                throw new InvalidDataException(
                    "Fisierul .enc este invalid.");

            int algorithmIndex;
            int modeIndex;
            int paddingIndex;
            int ivLength;

            long originalLength;
            byte[] iv;

            // Citim antetul
            using (var reader = new BinaryReader(
                source, Encoding.UTF8, leaveOpen: true))
            {
                if (!EqualBytes(reader.ReadBytes(4), Magic) ||
                    reader.ReadByte() != 1)
                {
                    throw new InvalidDataException(
                        "Format necunoscut. Selecteaza un fisier creat de aplicatie.");
                }

                algorithmIndex = reader.ReadByte();
                modeIndex = reader.ReadByte();
                paddingIndex = reader.ReadByte();
                ivLength = reader.ReadByte();
                originalLength = reader.ReadInt64();

                CheckOptions(
                    algorithmIndex, modeIndex, paddingIndex);

                if (originalLength < 0 || ivLength > 16)
                    throw new InvalidDataException(
                        "Antet invalid.");

                using SymmetricAlgorithm check =
                    MakeAlgorithm(algorithmIndex);

                int expectedIV = modeIndex == 0
                    ? 0
                    : check.BlockSize / 8;

                if (ivLength != expectedIV)
                    throw new InvalidDataException(
                        "Dimensiune IV invalida.");

                iv = reader.ReadBytes(ivLength);

                if (iv.Length != ivLength)
                    throw new EndOfStreamException(
                        "Fisier incomplet.");
            }

            long payloadOffset = source.Position;

            long cipherLength =
                source.Length - payloadOffset - TagLength;

            if (cipherLength < 0)
                throw new InvalidDataException(
                    "Fisier criptat incomplet.");

            // Verificam HMAC inainte de decriptare
            source.Position = source.Length - TagLength;

            byte[] expectedTag =
                await ReadBytesAsync(source, TagLength);

            source.Position = 0;

            byte[] actualTag = await CalculateHmacAsync(
                source, source.Length - TagLength, key);

            if (!CryptographicOperations.FixedTimeEquals(
                expectedTag, actualTag))
            {
                throw new CryptographicException(
                    "Cheia este gresita sau fisierul a fost modificat.");
            }

            using SymmetricAlgorithm algorithm =
                MakeAlgorithm(algorithmIndex);

            algorithm.Key = key;

            if (iv.Length > 0)
                algorithm.IV = iv;

            source.Position = payloadOffset;

            string tempPath = TemporaryPath(outputPath);

            try
            {
                using (var output = new FileStream(
                    tempPath, FileMode.CreateNew,
                    FileAccess.ReadWrite, FileShare.None))
                {
                    if (modeIndex == 2)
                    {
                        await ProcessOfbAsync(
                            source, output, algorithm, iv,
                            cipherLength, paddingIndex, false);
                    }
                    else if (modeIndex == 4 &&
                        cipherLength % (algorithm.BlockSize / 8) != 0)
                    {
                        await DecryptCtsAsync(
                            source, output, algorithm,
                            iv, cipherLength);
                    }
                    else
                    {
                        SetupBuiltInMode(
                            algorithm, modeIndex, paddingIndex);

                        using var decryptor =
                            algorithm.CreateDecryptor();

                        using var crypto = new CryptoStream(
                            output, decryptor,
                            CryptoStreamMode.Write,
                            leaveOpen: true);

                        byte[] buffer = new byte[64 * 1024];
                        long remaining = cipherLength;

                        while (remaining > 0)
                        {
                            int count = await source.ReadAsync(
                                buffer, 0,
                                (int)Math.Min(
                                    buffer.Length, remaining));

                            if (count == 0)
                                throw new EndOfStreamException(
                                    "Fisier incomplet.");

                            await crypto.WriteAsync(
                                buffer, 0, count);

                            remaining -= count;
                        }

                        crypto.FlushFinalBlock();
                    }

                    // Refacem lungimea originala
                    if (output.Length < originalLength)
                    {
                        throw new InvalidDataException(
                            "Dimensiunea rezultatului este invalida.");
                    }

                    output.SetLength(originalLength);
                }

                PublishOutput(tempPath, outputPath);

                return new Result
                {
                    Key = key,
                    IV = iv,
                    AlgorithmIndex = algorithmIndex,
                    ModeIndex = modeIndex,
                    PaddingIndex = paddingIndex
                };
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }

        // SELECTAREA ALGORITMULUI
        private static SymmetricAlgorithm MakeAlgorithm(int index)
        {
            return index switch
            {
                0 => DES.Create(),
                1 => TripleDES.Create(),
                2 => Aes.Create(),
                3 => Aes.Create(),
                4 => RC2.Create(),
                _ => throw new ArgumentException(
                    "Algoritm necunoscut.")
            };
        }

        // VALIDAREA OPTIUNILOR
        private static void CheckOptions(
            int alg, int mode, int padding)
        {
            if (alg < 0 || alg > 4 ||
                mode < 0 || mode > 4 ||
                padding < 0 || padding > 4)
            {
                throw new ArgumentException(
                    "Selecteaza algoritmul, modul si padding-ul.");
            }

            if (mode == 4 && padding != 0)
            {
                throw new ArgumentException(
                    "Modul CTS foloseste obligatoriu padding None.");
            }
        }

        // CONFIGURAREA MODULUI SI PADDING-ULUI
        private static void SetupBuiltInMode(
            SymmetricAlgorithm algorithm,
            int modeIndex,
            int paddingIndex)
        {
            algorithm.Mode = modeIndex switch
            {
                0 => CipherMode.ECB,
                1 => CipherMode.CBC,
                3 => CipherMode.CFB,
                4 => CipherMode.CBC,
                _ => throw new ArgumentException(
                    "Modul nu este implementat nativ.")
            };

            algorithm.Padding = modeIndex == 4
                ? PaddingMode.None
                : paddingIndex switch
                {
                    0 => PaddingMode.None,
                    1 => PaddingMode.PKCS7,
                    2 => PaddingMode.Zeros,
                    3 => PaddingMode.ANSIX923,
                    4 => PaddingMode.ISO10126,
                    _ => throw new ArgumentException(
                        "Padding invalid.")
                };

            if (modeIndex == 3)
                algorithm.FeedbackSize = 8;
        }

        // OFB - IMPLEMENTARE CU ECB SI XOR
        private static async Task ProcessOfbAsync(
            Stream input,
            Stream output,
            SymmetricAlgorithm algorithm,
            byte[] iv,
            long inputLength,
            int paddingIndex,
            bool encrypt)
        {
            int blockSize = algorithm.BlockSize / 8;

            algorithm.Mode = CipherMode.ECB;
            algorithm.Padding = PaddingMode.None;

            using ICryptoTransform blockEncryptor =
                algorithm.CreateEncryptor();

            byte[] feedback = (byte[])iv.Clone();
            byte[] keyStream = new byte[blockSize];

            int position = blockSize;

            void XorInPlace(byte[] data, int length)
            {
                for (int i = 0; i < length; i++)
                {
                    if (position == blockSize)
                    {
                        blockEncryptor.TransformBlock(
                            feedback, 0, blockSize,
                            keyStream, 0);

                        Buffer.BlockCopy(
                            keyStream, 0,
                            feedback, 0, blockSize);

                        position = 0;
                    }

                    data[i] ^= keyStream[position++];
                }
            }

            byte[] buffer = new byte[64 * 1024];
            long remaining = inputLength;

            while (remaining > 0)
            {
                int count = await input.ReadAsync(
                    buffer, 0,
                    (int)Math.Min(buffer.Length, remaining));

                if (count == 0)
                    throw new EndOfStreamException(
                        "Fisier incomplet.");

                XorInPlace(buffer, count);

                await output.WriteAsync(buffer, 0, count);

                remaining -= count;
            }

            if (!encrypt)
                return;

            int remainder = (int)(inputLength % blockSize);

            int amount = paddingIndex == 0 ? 0 :
                paddingIndex == 2 && remainder == 0 ? 0 :
                remainder == 0
                    ? blockSize
                    : blockSize - remainder;

            if (amount == 0)
                return;

            byte[] pad = new byte[amount];

            if (paddingIndex == 1)
            {
                Array.Fill(pad, (byte)amount);
            }
            else if (paddingIndex == 3)
            {
                pad[^1] = (byte)amount;
            }
            else if (paddingIndex == 4)
            {
                RandomNumberGenerator.Fill(pad);
                pad[^1] = (byte)amount;
            }

            XorInPlace(pad, amount);

            await output.WriteAsync(pad, 0, amount);
        }

        // CTS - CRIPTARE (CBC-CS3)
        private static async Task EncryptCtsAsync(
            Stream input,
            Stream output,
            SymmetricAlgorithm algorithm,
            byte[] iv,
            long length)
        {
            int b = algorithm.BlockSize / 8;

            if (length < b)
                throw new ArgumentException(
                    "CTS necesita cel putin un bloc complet.");

            int r = (int)(length % b);

            if (r == 0)
                throw new InvalidOperationException(
                    "Eroare interna CTS.");

            algorithm.Mode = CipherMode.ECB;
            algorithm.Padding = PaddingMode.None;

            using ICryptoTransform ecb =
                algorithm.CreateEncryptor();

            byte[] feedback = (byte[])iv.Clone();
            byte[] plain = new byte[b];
            byte[] crypt = new byte[b];

            long prefixBlocks = length / b - 1;

            for (long i = 0; i < prefixBlocks; i++)
            {
                plain = await ReadBytesAsync(input, b);

                Xor(plain, feedback, b);

                ecb.TransformBlock(plain, 0, b, crypt, 0);

                await output.WriteAsync(crypt, 0, b);

                Buffer.BlockCopy(
                    crypt, 0, feedback, 0, b);
            }

            plain = await ReadBytesAsync(input, b);
            Xor(plain, feedback, b);

            byte[] previous = new byte[b];

            ecb.TransformBlock(
                plain, 0, b, previous, 0);

            byte[] last = new byte[b];
            byte[] tail = await ReadBytesAsync(input, r);

            Buffer.BlockCopy(tail, 0, last, 0, r);
            Xor(last, previous, b);

            ecb.TransformBlock(last, 0, b, crypt, 0);

            await output.WriteAsync(crypt, 0, b);
            await output.WriteAsync(previous, 0, r);
        }

        // CTS - DECRIPTARE
        private static async Task DecryptCtsAsync(
            Stream input,
            Stream output,
            SymmetricAlgorithm algorithm,
            byte[] iv,
            long length)
        {
            int b = algorithm.BlockSize / 8;

            if (length < b)
                throw new InvalidDataException(
                    "Fisier CTS prea scurt.");

            int r = (int)(length % b);

            if (r == 0)
                throw new InvalidOperationException(
                    "Eroare interna CTS.");

            algorithm.Mode = CipherMode.ECB;
            algorithm.Padding = PaddingMode.None;

            using ICryptoTransform ecb =
                algorithm.CreateDecryptor();

            byte[] feedback = (byte[])iv.Clone();
            byte[] plain = new byte[b];

            long prefixBlocks = length / b - 1;

            for (long i = 0; i < prefixBlocks; i++)
            {
                byte[] crypt =
                    await ReadBytesAsync(input, b);

                ecb.TransformBlock(
                    crypt, 0, b, plain, 0);

                Xor(plain, feedback, b);

                await output.WriteAsync(plain, 0, b);

                feedback = crypt;
            }

            byte[] lastComplete =
                await ReadBytesAsync(input, b);

            byte[] stolen =
                await ReadBytesAsync(input, r);

            byte[] x = new byte[b];

            ecb.TransformBlock(
                lastComplete, 0, b, x, 0);

            byte[] previous = new byte[b];

            Buffer.BlockCopy(
                stolen, 0, previous, 0, r);

            Buffer.BlockCopy(
                x, r, previous, r, b - r);

            ecb.TransformBlock(
                previous, 0, b, plain, 0);

            Xor(plain, feedback, b);

            await output.WriteAsync(plain, 0, b);

            for (int i = 0; i < r; i++)
                x[i] ^= stolen[i];

            await output.WriteAsync(x, 0, r);
        }

        // XOR INTRE DOUA BLOCURI
        private static void Xor(
            byte[] data, byte[] other, int length)
        {
            for (int i = 0; i < length; i++)
                data[i] ^= other[i];
        }

        // CITIREA UNUI NUMAR EXACT DE OCTETI
        private static async Task<byte[]> ReadBytesAsync(
            Stream stream, int count)
        {
            byte[] data = new byte[count];
            int total = 0;

            while (total < count)
            {
                int n = await stream.ReadAsync(
                    data, total, count - total);

                if (n == 0)
                    throw new EndOfStreamException(
                        "Fisier incomplet.");

                total += n;
            }

            return data;
        }

        // CALCULAREA HMAC-SHA256
        private static async Task<byte[]> CalculateHmacAsync(
            Stream stream, long length, byte[] key)
        {
            byte[] macKey = HMACSHA256.HashData(
                key,
                Encoding.UTF8.GetBytes("cifruBloc:HMAC:v1"));

            using IncrementalHash mac =
                IncrementalHash.CreateHMAC(
                    HashAlgorithmName.SHA256, macKey);

            byte[] buffer = new byte[64 * 1024];
            long remaining = length;

            while (remaining > 0)
            {
                int read = await stream.ReadAsync(
                    buffer, 0,
                    (int)Math.Min(remaining, buffer.Length));

                if (read == 0)
                    throw new EndOfStreamException(
                        "Fisier incomplet.");

                mac.AppendData(buffer, 0, read);
                remaining -= read;
            }

            return mac.GetHashAndReset();
        }

        // COMPARAREA OCTETILOR
        private static bool EqualBytes(
            byte[] a, byte[] b)
        {
            return a.Length == b.Length &&
                CryptographicOperations.FixedTimeEquals(a, b);
        }

        // VERIFICAREA FISIERELOR
        private static void CheckPaths(
            string input, string output)
        {
            if (!File.Exists(input))
                throw new FileNotFoundException(
                    "Selecteaza un fisier de intrare existent.");

            if (string.IsNullOrWhiteSpace(output))
                throw new ArgumentException(
                    "Alege o cale pentru fisierul de iesire.");

            if (string.Equals(
                Path.GetFullPath(input),
                Path.GetFullPath(output),
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Fisierele de intrare si iesire trebuie sa fie diferite.");
            }

            if (File.Exists(output) &&
                new FileInfo(output).Length > 0)
            {
                throw new IOException(
                    "Fisierul de iesire exista deja. Alege alt nume.");
            }

            string? directory =
                Path.GetDirectoryName(Path.GetFullPath(output));

            if (!Directory.Exists(directory))
                throw new DirectoryNotFoundException(
                    "Folderul de iesire nu exista.");
        }

        // NUME PENTRU FISIERUL TEMPORAR
        private static string TemporaryPath(string output)
        {
            return Path.GetFullPath(output) + "." +
                Guid.NewGuid().ToString("N") + ".tmp";
        }

        // SALVAREA REZULTATULUI
        private static void PublishOutput(
            string tempPath, string target)
        {
            if (File.Exists(target) &&
                new FileInfo(target).Length > 0)
            {
                throw new IOException(
                    "Fisierul de iesire exista deja. Alege alt nume.");
            }

            File.Move(tempPath, target, overwrite: true);
        }
    }
}

