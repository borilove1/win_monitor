using System;
using System.IO;
using System.Security.Cryptography;

namespace WinMonitor.AgentService.Services
{
    /// <summary>
    /// 실행 파일 무결성 검사 — 위변조 방지
    /// 배포 시 checksum.txt에 기록된 SHA256 해시와 현재 exe의 해시를 비교
    /// </summary>
    public static class IntegrityChecker
    {
        public static bool Verify()
        {
            try
            {
                var exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                var checksumPath = Path.Combine(Path.GetDirectoryName(exePath), "checksum.txt");

                // checksum.txt가 없으면 개발 모드로 간주 → 통과
                if (!File.Exists(checksumPath))
                    return true;

                // 현재 exe의 SHA256 계산
                var currentHash = ComputeFileHash(exePath);

                // checksum.txt에서 해시 읽기
                var lines = File.ReadAllLines(checksumPath);
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    // certutil 형식: 해시값만 있는 줄 (64자 hex)
                    if (trimmed.Length == 64 && IsHex(trimmed))
                    {
                        if (string.Equals(currentHash, trimmed, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }

                Logger.Log("무결성 검사 실패 - 실행 파일이 변조되었을 수 있습니다!");
                return false;
            }
            catch (Exception ex)
            {
                Logger.Log("무결성 검사 오류: " + ex.Message);
                return true; // 오류 시 통과 (실행은 허용)
            }
        }

        private static string ComputeFileHash(string filePath)
        {
            using (var sha256 = SHA256.Create())
            using (var stream = File.OpenRead(filePath))
            {
                var hash = sha256.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        private static bool IsHex(string s)
        {
            foreach (var c in s)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                    return false;
            }
            return true;
        }
    }
}
