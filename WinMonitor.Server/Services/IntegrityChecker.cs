using System.Security.Cryptography;

namespace WinMonitor.Server.Services
{
    public static class IntegrityChecker
    {
        public static bool Verify()
        {
            try
            {
                var exePath = Environment.ProcessPath
                    ?? AppContext.BaseDirectory + Path.DirectorySeparatorChar + "WinMonitor.Server.exe";
                var checksumPath = Path.Combine(Path.GetDirectoryName(exePath)!, "checksum.txt");

                if (!File.Exists(checksumPath))
                    return true;

                var currentHash = ComputeFileHash(exePath);

                var lines = File.ReadAllLines(checksumPath);
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    if (trimmed.Length == 64 && trimmed.All(c => "0123456789abcdefABCDEF".Contains(c)))
                    {
                        if (string.Equals(currentHash, trimmed, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }

                return false;
            }
            catch
            {
                return true;
            }
        }

        private static string ComputeFileHash(string filePath)
        {
            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha256.ComputeHash(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
