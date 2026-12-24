using System;
using System.IO;
using Newtonsoft.Json;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 负责存档文件的 JSON 序列化与本地文件读写。
    /// 不负责采集或恢复游戏运行时状态。
    /// </summary>
    public class SaveManager
    {
        public const int SlotCount = 3;

        private readonly string _saveDirectory;

        private readonly JsonSerializerSettings _jsonSettings =
            new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                TypeNameHandling = TypeNameHandling.None
            };

        public SaveManager(string saveDirectory = null)
        {
            _saveDirectory = string.IsNullOrWhiteSpace(saveDirectory)
                ? Path.Combine(
                    UnityEngine.Application.persistentDataPath,
                    "Saves")
                : saveDirectory;
        }

        public string GetSlotPath(int slot)
        {
            ValidateSlot(slot);

            return Path.Combine(
                _saveDirectory,
                $"slot_{slot:00}.json");
        }

        public bool Exists(int slot)
        {
            string path = GetSlotPath(slot);
            return File.Exists(path);
        }

        public void Save(int slot, SaveData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            string finalPath = GetSlotPath(slot);
            string tempPath = finalPath + ".tmp";
            string backupPath = finalPath + ".bak";

            Directory.CreateDirectory(_saveDirectory);

            data.SaveVersion = SaveData.CurrentVersion;
            data.SaveTimeUtc = DateTime.UtcNow.ToString("O");

            string json = JsonConvert.SerializeObject(
                data,
                _jsonSettings);

            try
            {
                File.WriteAllText(tempPath, json);

                if (File.Exists(finalPath))
                {
                    // 先保留旧存档，再将新文件移动到正式路径。
                    if (File.Exists(backupPath))
                        File.Delete(backupPath);

                    File.Move(finalPath, backupPath);

                    try
                    {
                        File.Move(tempPath, finalPath);
                        File.Delete(backupPath);
                    }
                    catch
                    {
                        // 新文件替换失败时，尽量恢复旧存档。
                        if (!File.Exists(finalPath) &&
                            File.Exists(backupPath))
                        {
                            File.Move(backupPath, finalPath);
                        }

                        throw;
                    }
                }
                else
                {
                    File.Move(tempPath, finalPath);
                }
            }
            finally
            {
                // 只清理临时文件，不主动删除备份文件。
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }

        public SaveData Load(int slot)
        {
            string path = GetSlotPath(slot);

            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "存档文件不存在。",
                    path);

            string json = File.ReadAllText(path);

            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidDataException("存档文件为空。");

            SaveData data = JsonConvert.DeserializeObject<SaveData>(
                json,
                _jsonSettings);

            if (data == null)
                throw new InvalidDataException("存档数据无法解析。");

            if (data.SaveVersion != SaveData.CurrentVersion)
                throw new InvalidDataException(
                    $"不支持的存档版本：{data.SaveVersion}。");

            return data;
        }

        public void Delete(int slot)
        {
            string path = GetSlotPath(slot);
            string tempPath = path + ".tmp";
            string backupPath = path + ".bak";

            if (File.Exists(path))
                File.Delete(path);

            if (File.Exists(tempPath))
                File.Delete(tempPath);

            if (File.Exists(backupPath))
                File.Delete(backupPath);
        }

        private static void ValidateSlot(int slot)
        {
            if (slot < 1 || slot > SlotCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slot),
                    slot,
                    "存档槽位必须在 1 到 3 之间。");
            }
        }
    }
}