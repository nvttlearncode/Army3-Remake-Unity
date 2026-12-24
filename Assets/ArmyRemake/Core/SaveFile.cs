using System;
using System.IO;
using System.Text;

namespace ArmyRemake.Core
{
    /// <summary>
    /// Ghi qua file tạm rồi mới thay file chính, nên mất điện giữa chừng không làm hỏng save.
    /// Bộ chuyển JSON do lớp gọi truyền vào để Core không phụ thuộc Unity.
    /// </summary>
    public sealed class SaveFile
    {
        private readonly string _path;
        private readonly Func<SaveData, string> _toJson;
        private readonly Func<string, SaveData> _fromJson;

        public string BackupPath => _path + ".bak";
        public string RejectedPath => _path + ".bad";

        public SaveFile(string path, Func<SaveData, string> toJson, Func<string, SaveData> fromJson)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));
            _toJson = toJson ?? throw new ArgumentNullException(nameof(toJson));
            _fromJson = fromJson ?? throw new ArgumentNullException(nameof(fromJson));
        }

        public void Write(SaveData data)
        {
            string directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            string temporary = _path + ".tmp";
            byte[] bytes = new UTF8Encoding(false).GetBytes(_toJson(data));
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(_path)) File.Replace(temporary, _path, BackupPath);
            else File.Move(temporary, _path);
        }

        /// <summary>Trả về null nếu chưa có save dùng được. File hỏng được giữ lại với đuôi .bad.</summary>
        public SaveData Read()
        {
            SaveData data = TryRead(_path);
            if (data != null) return data;
            if (File.Exists(_path))
            {
                File.Copy(_path, RejectedPath, overwrite: true);
                File.Delete(_path);
            }
            return TryRead(BackupPath);
        }

        private SaveData TryRead(string path)
        {
            if (!File.Exists(path)) return null;
            string json = File.ReadAllText(path);
            try
            {
                SaveData data = _fromJson(json);
                return data != null && data.Version is >= 1 and <= SaveData.CurrentVersion ? data : null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
