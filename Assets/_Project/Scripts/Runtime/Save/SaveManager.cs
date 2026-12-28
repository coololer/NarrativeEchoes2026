using System;
using System.IO;
using System.Runtime.ExceptionServices;
using Newtonsoft.Json;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 负责存档文件的 JSON 序列化与本地文件读写。
    /// 不负责采集或恢复游戏运行时状态。
    /// 读取时支持 .bak 自动兜底恢复与版本迁移链。
    /// </summary>
    public class SaveManager
    {
        public const int SlotCount = 3;

        private readonly string _saveDirectory;
        private readonly SaveMigrationRegistry _migrationRegistry;
        private readonly int _currentVersion;

        private readonly JsonSerializerSettings _jsonSettings =
            new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                TypeNameHandling = TypeNameHandling.None
            };

        /// <summary>
        /// 创建存档管理器。
        /// currentVersion 默认取 SaveData.CurrentVersion；
        /// 仅测试或前向兼容场景需要显式指定目标版本。
        /// </summary>
        public SaveManager(
            string saveDirectory = null,
            SaveMigrationRegistry migrationRegistry = null,
            int currentVersion = SaveData.CurrentVersion)
        {
            if (currentVersion < 1)
                throw new ArgumentOutOfRangeException(nameof(currentVersion), currentVersion, "存档版本必须大于等于 1。");

            _saveDirectory = string.IsNullOrWhiteSpace(saveDirectory)
                ? Path.Combine(
                    UnityEngine.Application.persistentDataPath,
                    "Saves")
                : saveDirectory;

            _migrationRegistry =
                migrationRegistry ?? SaveMigrationRegistry.Default;
            _currentVersion = currentVersion;
        }

        public string GetSlotPath(int slot)
        {
            ValidateSlot(slot);

            return Path.Combine(_saveDirectory, $"slot_{slot:00}.json");
        }

        /// <summary>
        /// 槽位是否存在可读取的存档。
        /// 主存档缺失但备份文件仍在时也视为存在，以配合 Load 的自动兜底。
        /// </summary>
        public bool Exists(int slot)
        {
            string path = GetSlotPath(slot);
            return File.Exists(path) || File.Exists(path + ".bak");
        }

        public void Save(int slot, SaveData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            string finalPath = GetSlotPath(slot);
            string tempPath = finalPath + ".tmp";
            string backupPath = finalPath + ".bak";

            Directory.CreateDirectory(_saveDirectory);

            data.SaveVersion = _currentVersion;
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

                    // 主存档此前缺失（例如上次保存中断），
                    // 新文件已成功落盘后清理残留备份，避免后续误回退到旧数据。
                    if (File.Exists(backupPath))
                        File.Delete(backupPath);
                }
            }
            finally
            {
                // 只清理临时文件，不主动删除备份文件。
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }

        /// <summary>
        /// 读取指定槽位并迁移到当前版本。
        /// 主存档缺失或损坏而 .bak 仍可读时，回退读取备份、
        /// 记录 Warning 并尝试把备份恢复为主存档。
        /// 版本不受支持（高于当前版本）不属于损坏，不回退备份。
        /// </summary>
        public SaveData Load(int slot)
        {
            string path = GetSlotPath(slot);
            string backupPath = path + ".bak";

            if (TryReadDataFile(path, out SaveData data, out Exception primaryError))
            {
                return _migrationRegistry.Migrate(data, _currentVersion);
            }

            if (File.Exists(backupPath) &&
                TryReadDataFile(
                    backupPath,
                    out data,
                    out _))
            {
                data = _migrationRegistry.Migrate(data, _currentVersion);

                UnityEngine.Debug.LogWarning(
                    $"[Save] 槽位 {slot} 主存档不可用（{primaryError.Message}），" +
                    "已从备份文件恢复读取。");

                TryRestorePrimaryFromBackup(path, backupPath);
                return data;
            }

            if (primaryError != null)
                ExceptionDispatchInfo.Capture(primaryError).Throw();

            throw new FileNotFoundException("存档文件不存在。", path);
        }

        public void Delete(int slot)
        {
            string path = GetSlotPath(slot);
            string tempPath = path + ".tmp";
            string backupPath = path + ".bak";
            string restoreTempPath = path + ".restore.tmp";

            if (File.Exists(path))
                File.Delete(path);

            if (File.Exists(tempPath))
                File.Delete(tempPath);

            if (File.Exists(backupPath))
                File.Delete(backupPath);

            if (File.Exists(restoreTempPath))
                File.Delete(restoreTempPath);
        }

        /// <summary>
        /// 尝试读取并反序列化存档文件，不校验版本。
        /// 失败时通过 error 返回原始异常，保留原有异常类型语义。
        /// </summary>
        private bool TryReadDataFile(
            string path,
            out SaveData data,
            out Exception error)
        {
            data = null;
            error = null;

            if (!File.Exists(path))
            {
                error = new FileNotFoundException(
                    "存档文件不存在。",
                    path);
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);

                if (string.IsNullOrWhiteSpace(json))
                {
                    error = new InvalidDataException("存档文件为空。");
                    return false;
                }

                data = JsonConvert.DeserializeObject<SaveData>(
                    json,
                    _jsonSettings);

                if (data == null)
                {
                    error = new InvalidDataException("存档数据无法解析。");
                    return false;
                }

                return true;
            }
            catch (Exception exception)
                when (exception is JsonException ||
                      exception is IOException ||
                      exception is UnauthorizedAccessException)
            {
                data = null;
                error = exception;
                return false;
            }
        }

        /// <summary>
        /// 尽力把可读的备份复制回主路径；失败时只记录 Warning，
        /// 后续读取仍会继续走 .bak 兜底。
        /// </summary>
        private static void TryRestorePrimaryFromBackup(
            string primaryPath,
            string backupPath)
        {
            string restoreTempPath = primaryPath + ".restore.tmp";

            try
            {
                File.Copy(backupPath, restoreTempPath, true);

                if (File.Exists(primaryPath))
                    File.Delete(primaryPath);

                File.Move(restoreTempPath, primaryPath);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogWarning(
                    $"[Save] 从备份恢复主存档失败，后续读取将继续回退到 .bak：" +
                    exception.Message);
            }
            finally
            {
                try
                {
                    if (File.Exists(restoreTempPath))
                        File.Delete(restoreTempPath);
                }
                catch (Exception)
                {
                    // 清理恢复临时文件失败不影响本次读取结果。
                }
            }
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
