using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace Vms.Helper
{
    public class EncryptionUtility
    {
        //public static string Encrypt(string plainText)
        //{
        //    // ... (Encryption logic remains the same) ...

        //    using (MemoryStream msEncrypt = new MemoryStream())
        //    {
        //        // ... (CryptoStream logic remains the same) ...

        //        // 1. Get the standard Base64 string
        //        string standardBase64 = Convert.ToBase64String(msEncrypt.ToArray());

        //        // 2. Convert to URL-safe format (Base64URL)
        //        string urlSafe = standardBase64
        //            .Replace('+', '-')   // Replace '+' with '-'
        //            .Replace('/', '_')   // Replace '/' with '_'
        //            .TrimEnd('=');       // Remove padding '='

        //        // Return the secure, URL-safe string
        //        return urlSafe;
        //    }
        //}

        public static string Encrypt(string plainText)
        {
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = Encoding.UTF8.GetBytes(ConstVariable.CryptoKey);
                aesAlg.IV = Encoding.UTF8.GetBytes(ConstVariable.CryptoIV);

                ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

                using (MemoryStream msEncrypt = new MemoryStream())
                {
                    using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                        {
                            swEncrypt.Write(plainText);
                        }
                    }                    
                    return HttpUtility.UrlEncode(Convert.ToBase64String(msEncrypt.ToArray())).Replace("%", "_");
                }
            }

        }

        public static string Decrypt(string cipherText)
        {
            cipherText= HttpUtility.UrlDecode(cipherText.Replace("_", "%"));

            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = Encoding.UTF8.GetBytes(ConstVariable.CryptoKey);
                aesAlg.IV = Encoding.UTF8.GetBytes(ConstVariable.CryptoIV);

                ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

                using (MemoryStream msDecrypt = new MemoryStream(Convert.FromBase64String(cipherText)))
                {
                    using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                        {
                            return srDecrypt.ReadToEnd();
                        }
                    }
                }
            }
        }
        //public static string GenerateAesKey(int keySize)
        //{
        //    using (AesManaged aesAlg = new AesManaged())
        //    {
        //        aesAlg.KeySize = keySize;
        //        aesAlg.GenerateKey();

        //        return Convert.ToBase64String(aesAlg.Key);
        //    }
        //}
        //public static string GenerateAesIV()
        //{
        //    using (AesManaged aesAlg = new AesManaged())
        //    {
        //        aesAlg.GenerateIV();

        //        return Convert.ToBase64String(aesAlg.IV);
        //    }
        //}

        ///*Generates Salt (a string of random characters).*/
        //public static string GenerateSalt()
        //{
        //    byte[] saltBytes = new byte[16];
        //    using (var rng = new RNGCryptoServiceProvider())
        //    {
        //        rng.GetBytes(saltBytes);
        //    }
        //    return Convert.ToBase64String(saltBytes);
        //}

        ///* Salt is appended to password then it is converted to the hash value. */
        //public static string GenerateHash(string password, string salt)
        //{
        //    using (var sha256 = SHA256.Create())
        //    {
        //        // Combine password and salt, then compute the hash
        //        byte[] passwordBytes = Encoding.UTF8.GetBytes(password + salt);
        //        byte[] hashBytes = sha256.ComputeHash(passwordBytes);

        //        // Convert the byte array to a hexadecimal string
        //        StringBuilder hashStringBuilder = new StringBuilder();
        //        foreach (byte b in hashBytes)
        //        {
        //            hashStringBuilder.Append(b.ToString("x2"));
        //        }

        //        return hashStringBuilder.ToString();
        //    }
        //}
    }
}
