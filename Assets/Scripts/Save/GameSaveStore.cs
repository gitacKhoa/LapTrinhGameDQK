using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// Một tệp cho mỗi bản đồ. Tên nhân vật và nông trại không bao giờ được dùng làm đường dẫn.
public sealed class GameSaveStore
{
    [Serializable]
    private sealed class Document
    {
        public string json, checksum;
    }

    private readonly string path;
    private bool preserveBackup;
    public bool Exists => File.Exists(path) || File.Exists(path + ".bak");

    public GameSaveStore(string path) => this.path = path;

    public void Write(GameSnapshot data)
    {
        var json = JsonUtility.ToJson(data);
        var document = new Document { json = json, checksum = Checksum(json) };
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(document));
        // Thay tệp trên cùng ổ đĩa sau khi đã đóng tệp tạm. Giữ bản tốt nếu vừa phục hồi.
        if (File.Exists(path)) File.Replace(temp, path, preserveBackup ? null : path + ".bak");
        else File.Move(temp, path);
        preserveBackup = false;
    }

    public GameSnapshot Read(Func<GameSnapshot, bool> validate, out bool fromBackup)
    {
        var state = ReadFile(path, validate);
        fromBackup = false;
        if (state != null) return state;
        state = ReadFile(path + ".bak", validate);
        preserveBackup = fromBackup = state != null;
        return state;
    }

    private static GameSnapshot ReadFile(string file, Func<GameSnapshot, bool> validate)
    {
        if (!File.Exists(file)) return null;
        try
        {
            var document = JsonUtility.FromJson<Document>(File.ReadAllText(file));
            if (string.IsNullOrEmpty(document?.json) || Checksum(document.json) != document.checksum)
                return null;
            var state = JsonUtility.FromJson<GameSnapshot>(document.json);
            return state != null && validate(state) ? state : null;
        }
        catch (ArgumentException) { return null; } // JSON bị cắt hoặc sai định dạng.
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static string Checksum(string json)
    {
        using var hash = SHA256.Create();
        return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(json)));
    }
}
