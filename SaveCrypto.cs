using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace FarFarWestSaveTransfer
{
    public class DetectedAccount
    {
        public string SteamId;
        public string SourceLabel;

        public DetectedAccount(string steamId, string sourceLabel)
        {
            SteamId = steamId;
            SourceLabel = sourceLabel;
        }

        public override string ToString()
        {
            return string.Format("{0} ({1})", SteamId, SourceLabel);
        }
    }

    public class SaveInspectResult
    {
        public bool IsValid;
        public string ErrorMessage;
        public int FileSize;
        public int PlaintextSize;
        public uint FfwtVersion;
        public uint Crc32;
        public byte[] Tail;
        public byte[] Plaintext;
    }

    public class TransferResult
    {
        public string OutputPath;
        public string BackupFolder;
        public int OutputSize;
        public List<string> CleanedFiles;

        public TransferResult()
        {
            CleanedFiles = new List<string>();
        }
    }

    public static class SaveCrypto
    {
        public const string PartySuffix = "NicoArnoEvilRaptorFireshineRobbo";
        public const long SteamId64Base = 76561197960265728L;

        private static readonly uint[] Crc32Table = BuildCrc32Table();

        private static uint[] BuildCrc32Table()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                {
                    if ((c & 1u) != 0)
                    {
                        c = 0xEDB88320u ^ (c >> 1);
                    }
                    else
                    {
                        c >>= 1;
                    }
                }
                table[i] = c;
            }
            return table;
        }

        public static uint ComputeCrc32(byte[] data, int offset, int length)
        {
            uint crc = 0xFFFFFFFFu;
            int end = offset + length;
            for (int i = offset; i < end; i++)
            {
                byte b = data[i];
                crc = Crc32Table[(crc ^ b) & 0xFFu] ^ (crc >> 8);
            }
            return crc ^ 0xFFFFFFFFu;
        }

        public static string GetDefaultSaveDir()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, @"FarFarWest\Saved\SaveGames");
        }

        public static bool IsGameRunning()
        {
            try
            {
                int currentPid = Process.GetCurrentProcess().Id;
                Process[] procs = Process.GetProcesses();
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        if (procs[i].Id == currentPid)
                        {
                            continue;
                        }
                        string name = procs[i].ProcessName;
                        if (string.IsNullOrEmpty(name))
                        {
                            continue;
                        }
                        if (name.IndexOf("SaveTransfer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("SaveEditor", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            continue;
                        }
                        if (string.Equals(name, "FarFarWest", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("FarFarWest-", StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static string TryExtractSteamIdFromFilename(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }
            string name = Path.GetFileNameWithoutExtension(path);
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }
            Match m = Regex.Match(name, @"^(\d{5,20})");
            if (m.Success)
            {
                return m.Groups[1].Value;
            }
            return string.Empty;
        }

        public static bool ValidateSteamId(string steamId)
        {
            if (string.IsNullOrEmpty(steamId))
            {
                return false;
            }
            string trimmed = steamId.Trim();
            return Regex.IsMatch(trimmed, @"^\d{5,20}$");
        }

        public static List<DetectedAccount> DetectLocalSteamIds(string saveDir)
        {
            List<DetectedAccount> results = new List<DetectedAccount>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            if (string.IsNullOrEmpty(saveDir) || !Directory.Exists(saveDir))
            {
                return results;
            }

            string vdfPath = Path.Combine(saveDir, "steam_autocloud.vdf");
            if (File.Exists(vdfPath))
            {
                try
                {
                    string vdfText = File.ReadAllText(vdfPath, Encoding.UTF8);
                    Match m = Regex.Match(vdfText, "\"accountid\"\\s+\"(\\d+)\"");
                    if (m.Success)
                    {
                        long id32;
                        if (long.TryParse(m.Groups[1].Value, out id32) && id32 > 0)
                        {
                            string id64 = (SteamId64Base + id32).ToString();
                            if (seen.Add(id64))
                            {
                                results.Add(new DetectedAccount(id64, "từ steam_autocloud.vdf"));
                            }
                        }
                    }
                }
                catch
                {
                }
            }

            try
            {
                List<string> candidateFiles = new List<string>();
                candidateFiles.AddRange(Directory.GetFiles(saveDir, "*.save"));
                candidateFiles.AddRange(Directory.GetFiles(saveDir, "*.save.bak"));

                candidateFiles.Sort(delegate(string a, string b)
                {
                    return File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a));
                });

                for (int i = 0; i < candidateFiles.Count; i++)
                {
                    string filePath = candidateFiles[i];
                    string id = TryExtractSteamIdFromFilename(filePath);
                    if (!string.IsNullOrEmpty(id) && seen.Add(id))
                    {
                        results.Add(new DetectedAccount(id, "từ " + Path.GetFileName(filePath)));
                    }
                }
            }
            catch
            {
            }

            return results;
        }

        public static byte[] DeriveKey(string steamId)
        {
            string cleanId = steamId == null ? string.Empty : steamId.Trim();
            byte[] seedBytes = Encoding.UTF8.GetBytes(cleanId + PartySuffix);
            using (SHA256 sha = SHA256.Create())
            {
                return sha.ComputeHash(seedBytes);
            }
        }

        public static void SplitSave(byte[] data, out byte[] envelope, out byte[] tail)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }
            if (data.Length >= 36 && (data.Length % 16) == 4)
            {
                int envLen = data.Length - 4;
                envelope = new byte[envLen];
                tail = new byte[4];
                Buffer.BlockCopy(data, 0, envelope, 0, envLen);
                Buffer.BlockCopy(data, envLen, tail, 0, 4);
                return;
            }
            if (data.Length >= 32 && (data.Length % 16) == 0)
            {
                envelope = new byte[data.Length];
                Buffer.BlockCopy(data, 0, envelope, 0, data.Length);
                tail = new byte[0];
                return;
            }
            throw new InvalidDataException(string.Format(
                "Kích thước file save không hợp lệ ({0} bytes). Không đúng định dạng Far Far West.", data.Length));
        }

        public static byte[] DecryptRaw(byte[] data, byte[] key, out byte[] tail)
        {
            byte[] envelope;
            SplitSave(data, out envelope, out tail);

            byte[] iv = new byte[16];
            Buffer.BlockCopy(envelope, 0, iv, 0, 16);

            byte[] plaintext;
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.None;
                aes.Key = key;
                aes.IV = iv;

                using (ICryptoTransform decryptor = aes.CreateDecryptor())
                {
                    plaintext = decryptor.TransformFinalBlock(envelope, 16, envelope.Length - 16);
                }
            }

            if (plaintext.Length < 4 ||
                plaintext[0] != (byte)'G' ||
                plaintext[1] != (byte)'V' ||
                plaintext[2] != (byte)'A' ||
                plaintext[3] != (byte)'S')
            {
                throw new InvalidDataException(
                    "Sai SteamID nguồn hoặc file không phải save hợp lệ (không thấy header GVAS).");
            }

            return plaintext;
        }

        private static uint ReadUInt32LE(byte[] buf, int offset)
        {
            return (uint)buf[offset]
                | ((uint)buf[offset + 1] << 8)
                | ((uint)buf[offset + 2] << 16)
                | ((uint)buf[offset + 3] << 24);
        }

        public static void ValidateFfwtFooter(byte[] plaintext, byte[] tail, out uint version, out uint crc32)
        {
            if (plaintext == null || plaintext.Length < 16)
            {
                throw new InvalidDataException("Dữ liệu giải mã quá ngắn.");
            }

            int pad = plaintext[plaintext.Length - 1];
            if (pad < 1 || pad > 16 || plaintext.Length < pad)
            {
                throw new InvalidDataException("Padding PKCS#7 không hợp lệ.");
            }

            for (int i = plaintext.Length - pad; i < plaintext.Length; i++)
            {
                if (plaintext[i] != (byte)pad)
                {
                    throw new InvalidDataException("Padding PKCS#7 bị hỏng.");
                }
            }

            int end = plaintext.Length - pad;
            if (end < 16)
            {
                throw new InvalidDataException("Không tìm thấy footer FFWT.");
            }

            if (plaintext[end - 16] != (byte)'F' ||
                plaintext[end - 15] != (byte)'F' ||
                plaintext[end - 14] != (byte)'W' ||
                plaintext[end - 13] != (byte)'T')
            {
                throw new InvalidDataException("Không tìm thấy chữ ký FFWT trong file save.");
            }

            version = ReadUInt32LE(plaintext, end - 12);
            uint gvasLen = ReadUInt32LE(plaintext, end - 8);
            uint storedCrc = ReadUInt32LE(plaintext, end - 4);

            int gvasLengthExpected = end - 16;
            if ((version != 1u && (version & 0xFFFFu) != 2u) || gvasLen != (uint)gvasLengthExpected)
            {
                throw new InvalidDataException(string.Format(
                    "Thông số footer FFWT không khớp (version=0x{0:X8}, gvasLen={1}, expected={2}).",
                    version, gvasLen, gvasLengthExpected));
            }

            uint actualCrc = ComputeCrc32(plaintext, 0, gvasLengthExpected);
            if (actualCrc != storedCrc)
            {
                throw new InvalidDataException(string.Format(
                    "Sai checksum FFWT CRC32 (lưu={0:X8}, thực tế={1:X8}).", storedCrc, actualCrc));
            }

            if ((version & 0xFFFFu) == 2u)
            {
                byte expected2 = (byte)((version >> 16) & 0xFFu);
                byte expected3 = (byte)((version >> 24) & 0xFFu);
                if (tail == null || tail.Length != 4 ||
                    tail[0] != (byte)'F' || tail[1] != (byte)'K' ||
                    tail[2] != expected2 || tail[3] != expected3)
                {
                    throw new InvalidDataException("Trailer 4 byte cuối file (FFWT v2) không khớp với footer.");
                }
            }
            else if (version == 1u)
            {
                if (tail != null && tail.Length != 0)
                {
                    throw new InvalidDataException("File FFWT v1 nhưng lại có trailer dư ở cuối.");
                }
            }

            crc32 = actualCrc;
        }

        public static byte[] EncryptRaw(byte[] plaintext, byte[] key, byte[] tail)
        {
            if (plaintext == null || plaintext.Length < 4 ||
                plaintext[0] != (byte)'G' ||
                plaintext[1] != (byte)'V' ||
                plaintext[2] != (byte)'A' ||
                plaintext[3] != (byte)'S')
            {
                throw new InvalidDataException("Plaintext phải bắt đầu bằng GVAS.");
            }
            if ((plaintext.Length % 16) != 0)
            {
                throw new InvalidDataException("Plaintext phải chia hết cho 16 bytes.");
            }
            if (tail == null)
            {
                tail = new byte[0];
            }
            if (tail.Length != 0 && tail.Length != 4)
            {
                throw new InvalidDataException("Độ dài tail không hợp lệ.");
            }

            byte[] iv = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(iv);
            }

            byte[] ciphertext;
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.None;
                aes.Key = key;
                aes.IV = iv;

                using (ICryptoTransform encryptor = aes.CreateEncryptor())
                {
                    ciphertext = encryptor.TransformFinalBlock(plaintext, 0, plaintext.Length);
                }
            }

            byte[] result = new byte[16 + ciphertext.Length + tail.Length];
            Buffer.BlockCopy(iv, 0, result, 0, 16);
            Buffer.BlockCopy(ciphertext, 0, result, 16, ciphertext.Length);
            if (tail.Length > 0)
            {
                Buffer.BlockCopy(tail, 0, result, 16 + ciphertext.Length, tail.Length);
            }
            return result;
        }

        public static SaveInspectResult InspectSave(string filePath, string sourceSteamId)
        {
            SaveInspectResult res = new SaveInspectResult();
            try
            {
                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                {
                    res.ErrorMessage = "Không tìm thấy file save nguồn.";
                    return res;
                }
                if (!ValidateSteamId(sourceSteamId))
                {
                    res.ErrorMessage = "SteamID nguồn phải là dãy số (5–20 chữ số).";
                    return res;
                }

                byte[] raw = File.ReadAllBytes(filePath);
                res.FileSize = raw.Length;

                byte[] tail;
                byte[] plaintext = DecryptRaw(raw, DeriveKey(sourceSteamId.Trim()), out tail);

                uint version;
                uint crc;
                ValidateFfwtFooter(plaintext, tail, out version, out crc);

                res.IsValid = true;
                res.PlaintextSize = plaintext.Length;
                res.FfwtVersion = version;
                res.Crc32 = crc;
                res.Tail = tail;
                res.Plaintext = plaintext;
                return res;
            }
            catch (Exception ex)
            {
                res.IsValid = false;
                res.ErrorMessage = ex.Message;
                return res;
            }
        }

        public static byte[] ConvertSaveBytes(byte[] rawInput, string sourceSteamId, string targetSteamId)
        {
            if (!ValidateSteamId(sourceSteamId))
            {
                throw new ArgumentException("SteamID nguồn không hợp lệ (cần 5–20 chữ số).");
            }
            if (!ValidateSteamId(targetSteamId))
            {
                throw new ArgumentException("SteamID đích không hợp lệ (cần 5–20 chữ số).");
            }

            string cleanSrc = sourceSteamId.Trim();
            string cleanDst = targetSteamId.Trim();

            byte[] tail;
            byte[] plaintext = DecryptRaw(rawInput, DeriveKey(cleanSrc), out tail);

            uint version;
            uint crc;
            ValidateFfwtFooter(plaintext, tail, out version, out crc);

            byte[] dstKey = DeriveKey(cleanDst);
            byte[] encrypted = EncryptRaw(plaintext, dstKey, tail);

            // Mandatory round-trip verification before returning
            byte[] verifyTail;
            byte[] verifyPlaintext = DecryptRaw(encrypted, dstKey, out verifyTail);
            uint verifyVersion;
            uint verifyCrc;
            ValidateFfwtFooter(verifyPlaintext, verifyTail, out verifyVersion, out verifyCrc);

            if (verifyPlaintext.Length != plaintext.Length || verifyCrc != crc || verifyVersion != version)
            {
                throw new InvalidDataException("Lỗi kiểm tra chéo sau khi mã hóa lại.");
            }
            for (int i = 0; i < plaintext.Length; i++)
            {
                if (verifyPlaintext[i] != plaintext[i])
                {
                    throw new InvalidDataException("Dữ liệu kiểm tra chéo không khớp từng byte.");
                }
            }

            return encrypted;
        }

        public static TransferResult TransferToFile(
            string inputPath,
            string sourceSteamId,
            string targetSteamId,
            string outputPath,
            bool writeBakFile,
            bool backupAndCleanSaveDir)
        {
            if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
            {
                throw new FileNotFoundException("Không tìm thấy file save nguồn.", inputPath);
            }
            if (string.IsNullOrEmpty(outputPath))
            {
                throw new ArgumentException("Đường dẫn file đích không được để trống.");
            }

            byte[] rawInput = File.ReadAllBytes(inputPath);
            byte[] converted = ConvertSaveBytes(rawInput, sourceSteamId, targetSteamId);

            string cleanDst = targetSteamId.Trim();
            string outDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            TransferResult result = new TransferResult();
            result.OutputPath = Path.GetFullPath(outputPath);
            result.OutputSize = converted.Length;

            if (backupAndCleanSaveDir && !string.IsNullOrEmpty(outDir) && Directory.Exists(outDir))
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string dirName = Path.GetFileName(outDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                string backupDir;
                if (string.Equals(dirName, "SaveGames", StringComparison.OrdinalIgnoreCase))
                {
                    string parentDir = Path.GetDirectoryName(outDir);
                    backupDir = Path.Combine(parentDir, "SaveGames_Backup_" + stamp);
                }
                else
                {
                    backupDir = Path.Combine(outDir, "Backup_" + stamp);
                }

                Directory.CreateDirectory(backupDir);
                string[] existing = Directory.GetFiles(outDir);
                for (int i = 0; i < existing.Length; i++)
                {
                    string srcFile = existing[i];
                    string nameOnly = Path.GetFileName(srcFile);
                    if (nameOnly.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    File.Copy(srcFile, Path.Combine(backupDir, nameOnly), true);
                }
                result.BackupFolder = backupDir;
            }

            string tmpPath = result.OutputPath + ".tmp";
            File.WriteAllBytes(tmpPath, converted);

            // Read-back verification from disk before replacing target
            byte[] diskBytes = File.ReadAllBytes(tmpPath);
            byte[] verifyTail;
            byte[] verifyPt = DecryptRaw(diskBytes, DeriveKey(cleanDst), out verifyTail);
            uint vVer;
            uint vCrc;
            ValidateFfwtFooter(verifyPt, verifyTail, out vVer, out vCrc);

            if (File.Exists(result.OutputPath))
            {
                File.Delete(result.OutputPath);
            }
            File.Move(tmpPath, result.OutputPath);

            if (writeBakFile)
            {
                string bakPath = result.OutputPath + ".bak";
                File.WriteAllBytes(bakPath, converted);
            }

            if (backupAndCleanSaveDir && !string.IsNullOrEmpty(outDir) && Directory.Exists(outDir))
            {
                string targetSaveName = cleanDst + ".save";
                string targetBakName = cleanDst + ".save.bak";
                string[] remaining = Directory.GetFiles(outDir);
                for (int i = 0; i < remaining.Length; i++)
                {
                    string f = remaining[i];
                    string name = Path.GetFileName(f);
                    if (string.Equals(name, targetSaveName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, targetBakName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    bool isOldAutoBackup = name.StartsWith("backup_", StringComparison.OrdinalIgnoreCase) &&
                                           name.EndsWith(".sav", StringComparison.OrdinalIgnoreCase);
                    bool isOtherAccountSave = name.EndsWith(".save", StringComparison.OrdinalIgnoreCase) ||
                                              name.EndsWith(".save.bak", StringComparison.OrdinalIgnoreCase);

                    if (isOldAutoBackup || isOtherAccountSave)
                    {
                        File.Delete(f);
                        result.CleanedFiles.Add(name);
                    }
                }
            }

            return result;
        }
    }
}
