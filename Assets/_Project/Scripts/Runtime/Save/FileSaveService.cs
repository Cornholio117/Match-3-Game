using System;
using System.IO;
using System.Text;
using Game.Core.Services;

namespace Game.Runtime.Save
{
    /// <summary>
    /// Keeps each save as a text file in one folder. A save is written to a temporary file first and then swapped in,
    /// so a crash or a full disk in the middle of saving leaves the previous good save untouched.
    /// </summary>
    public sealed class FileSaveService : ISaveService
    {
        private const string Extension = ".json";
        private const string TempSuffix = ".tmp";

        // UTF-8 without a byte-order mark, so the file is plain text any tool can read.
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private readonly string _folder;

        public FileSaveService(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
                throw new ArgumentException("A save folder is required.", nameof(folder));

            _folder = folder;
        }

        public void Save(string key, string json)
        {
            var path = PathFor(key);
            var temp = path + TempSuffix;

            Directory.CreateDirectory(_folder);
            File.WriteAllText(temp, json, Utf8);

            if (File.Exists(path))
            {
                try
                {
                    File.Replace(temp, path, null);
                }
                catch (PlatformNotSupportedException)
                {
                    // Not every platform can swap files in one step; delete and move is the next best thing.
                    File.Delete(path);
                    File.Move(temp, path);
                }
            }
            else
            {
                File.Move(temp, path);
            }
        }

        public bool TryLoad(string key, out string json)
        {
            json = null;
            var path = PathFor(key);
            if (!File.Exists(path))
                return false;

            try
            {
                json = File.ReadAllText(path, Utf8);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // An unreadable file counts as "nothing saved"; the caller starts fresh.
                return false;
            }
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            if (File.Exists(path))
                File.Delete(path);

            if (File.Exists(path + TempSuffix))
                File.Delete(path + TempSuffix);
        }

        // Only letters, digits, dots, dashes and underscores, and never "..": a key can never point outside the folder.
        private string PathFor(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Contains("..") || !IsSafe(key))
                throw new ArgumentException($"'{key}' is not a valid save key.", nameof(key));

            return Path.Combine(_folder, key + Extension);
        }

        private static bool IsSafe(string key)
        {
            for (var i = 0; i < key.Length; i++)
            {
                var c = key[i];
                var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '_';
                if (!ok)
                    return false;
            }

            return true;
        }
    }
}
