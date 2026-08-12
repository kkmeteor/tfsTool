using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace TfsTool.TfsService.Services
{
    /// <summary>
    /// 凭证管理器，使用 Windows DPAPI 加密/解密 TFS 凭证，
    /// 加密后的凭证存储在 credentials.json 文件中。
    /// 仅同一台机器可以解密，防止明文密码泄露。
    /// </summary>
    internal static class CredentialManager
    {
        private const string CredentialFileName = "credentials.json";

        /// <summary>
        /// 从 credentials.json 读取并解密 TFS 用户名
        /// </summary>
        internal static string GetUsername()
        {
            var cred = LoadCredentials();
            if (string.IsNullOrEmpty(cred?.EncryptedUsername))
            {
                throw new InvalidOperationException(
                    "TFS username not configured. Please run credential setup first.");
            }
            return Decrypt(cred.EncryptedUsername);
        }

        /// <summary>
        /// 从 credentials.json 读取并解密 TFS 密码
        /// </summary>
        internal static string GetPassword()
        {
            var cred = LoadCredentials();
            if (string.IsNullOrEmpty(cred?.EncryptedPassword))
            {
                throw new InvalidOperationException(
                    "TFS password not configured. Please run credential setup first.");
            }
            return Decrypt(cred.EncryptedPassword);
        }

        /// <summary>
        /// 加密用户名和密码并保存到 credentials.json
        /// </summary>
        /// <param name="username">TFS 用户名（格式：DOMAIN\username）</param>
        /// <param name="password">TFS 密码</param>
        internal static void SaveCredentials(string username, string password)
        {
            var cred = new CredentialStore
            {
                EncryptedUsername = Encrypt(username),
                EncryptedPassword = Encrypt(password),
                UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };

            var json = JsonConvert.SerializeObject(cred, Formatting.Indented);
            var filePath = GetCredentialFilePath();
            File.WriteAllText(filePath, json);
        }

        /// <summary>
        /// 检查凭证文件是否已配置
        /// </summary>
        internal static bool IsConfigured()
        {
            try
            {
                var cred = LoadCredentials();
                return !string.IsNullOrEmpty(cred?.EncryptedUsername)
                    && !string.IsNullOrEmpty(cred?.EncryptedPassword);
            }
            catch
            {
                return false;
            }
        }

        private static CredentialStore LoadCredentials()
        {
            var filePath = GetCredentialFilePath();
            if (!File.Exists(filePath))
            {
                return null;
            }

            var json = File.ReadAllText(filePath);
            return JsonConvert.DeserializeObject<CredentialStore>(json);
        }

        private static string GetCredentialFilePath()
        {
            // credentials.json 与 exe 同目录
            var exeDir = Path.GetDirectoryName(typeof(CredentialManager).Assembly.Location);
            return Path.Combine(exeDir, CredentialFileName);
        }

        private static string Encrypt(string plainText)
        {
            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var encryptedBytes = ProtectedData.Protect(
                plainBytes, null, DataProtectionScope.LocalMachine);
            return Convert.ToBase64String(encryptedBytes);
        }

        private static string Decrypt(string encryptedText)
        {
            var encryptedBytes = Convert.FromBase64String(encryptedText);
            var plainBytes = ProtectedData.Unprotect(
                encryptedBytes, null, DataProtectionScope.LocalMachine);
            return Encoding.UTF8.GetString(plainBytes);
        }

        /// <summary>
        /// 凭证存储模型
        /// </summary>
        private class CredentialStore
        {
            public string EncryptedUsername { get; set; }
            public string EncryptedPassword { get; set; }
            public string UpdatedAt { get; set; }
        }
    }
}
