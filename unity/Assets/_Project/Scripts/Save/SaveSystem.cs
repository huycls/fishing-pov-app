using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace FishingPOV.Save
{
    /// <summary>
    /// Lưu/đọc PlayerProfile ra file mã hóa AES.
    /// - Ghi an toàn: ghi file tạm rồi mới thay file chính, giữ 1 bản .bak.
    /// - Khóa AES ngẫu nhiên, cất trong PlayerPrefs.
    /// LƯU Ý: đây chỉ là che mắt, KHÔNG phải bảo mật thật. Bảng xếp hạng an toàn là nhờ server kiểm tra.
    /// </summary>
    public class SaveSystem
    {
        private const string FileName = "profile.sav";
        private const string KeyPref = "fp_save_key";

        private readonly string _path;
        private readonly string _bakPath;
        private readonly string _tmpPath;
        private readonly byte[] _key;

        public string SavePath => _path;

        public SaveSystem()
        {
            var dir = Application.persistentDataPath;
            _path = Path.Combine(dir, FileName);
            _bakPath = _path + ".bak";
            _tmpPath = _path + ".tmp";
            _key = LoadOrCreateKey();
        }

        public PlayerProfile Load()
        {
            var p = TryLoad(_path) ?? TryLoad(_bakPath);
            if (p != null && !CatchLedger.Verify(p, out var err))
                Debug.LogWarning($"[Save] Sổ câu cá không hợp lệ: {err}. Server sẽ từ chối các bản ghi lỗi.");
            return p;
        }

        public void Save(PlayerProfile profile)
        {
            try
            {
                var json = JsonUtility.ToJson(profile);
                var data = Encrypt(Encoding.UTF8.GetBytes(json));
                File.WriteAllBytes(_tmpPath, data);
                if (File.Exists(_path)) File.Copy(_path, _bakPath, true);
                if (File.Exists(_path)) File.Delete(_path);
                File.Move(_tmpPath, _path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Lỗi ghi file: {e}");
            }
        }

        public void DeleteAll()
        {
            foreach (var f in new[] { _path, _bakPath, _tmpPath }) if (File.Exists(f)) File.Delete(f);
        }

        private PlayerProfile TryLoad(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var json = Encoding.UTF8.GetString(Decrypt(File.ReadAllBytes(path)));
                return JsonUtility.FromJson<PlayerProfile>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Không đọc được {path}: {e.Message}");
                return null;
            }
        }

        private static byte[] LoadOrCreateKey()
        {
            var s = PlayerPrefs.GetString(KeyPref, null);
            if (!string.IsNullOrEmpty(s)) return Convert.FromBase64String(s);
            var key = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(key);
            PlayerPrefs.SetString(KeyPref, Convert.ToBase64String(key));
            PlayerPrefs.Save();
            return key;
        }

        private byte[] Encrypt(byte[] plain)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = _key;
                aes.GenerateIV();
                using (var enc = aes.CreateEncryptor())
                {
                    var cipher = enc.TransformFinalBlock(plain, 0, plain.Length);
                    var result = new byte[aes.IV.Length + cipher.Length];
                    Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
                    Buffer.BlockCopy(cipher, 0, result, aes.IV.Length, cipher.Length);
                    return result;
                }
            }
        }

        private byte[] Decrypt(byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = _key;
                var iv = new byte[16];
                Buffer.BlockCopy(data, 0, iv, 0, 16);
                aes.IV = iv;
                using (var dec = aes.CreateDecryptor())
                    return dec.TransformFinalBlock(data, 16, data.Length - 16);
            }
        }
    }
}
