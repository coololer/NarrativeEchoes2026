using System;
using System.Collections.Generic;
using System.IO;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 存档迁移链：按版本号依次应用已注册的 <see cref="ISaveMigration"/>。
    /// 当前存档版本为 V1，默认注册表为空链；
    /// 未来升至 V2 时只需在 <see cref="CreateDefault"/> 中注册一个 V1→V2 迁移器。
    /// </summary>
    public class SaveMigrationRegistry
    {
        private const int MaxMigrationSteps = 64;

        private readonly Dictionary<int, ISaveMigration> _migrations =
            new Dictionary<int, ISaveMigration>();

        private static readonly SaveMigrationRegistry DefaultRegistry =
            CreateDefault();

        /// <summary>
        /// 内置迁移注册表。默认 <see cref="SaveManager"/> 使用该实例。
        /// </summary>
        public static SaveMigrationRegistry Default => DefaultRegistry;

        /// <summary>
        /// 创建内置迁移链。
        /// 升至 V2（NPC 好感度 / 长期对话摘要）时在此注册 V1→V2 迁移器即可，
        /// 例如：registry.Register(new SaveV1ToV2Migration());
        /// </summary>
        public static SaveMigrationRegistry CreateDefault()
        {
            SaveMigrationRegistry registry = new SaveMigrationRegistry();
            return registry;
        }

        /// <summary>
        /// 注册一个迁移器。同一 FromVersion 只允许注册一次。
        /// </summary>
        public void Register(ISaveMigration migration)
        {
            if (migration == null)
                throw new ArgumentNullException(nameof(migration));

            if (migration.FromVersion < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(migration),
                    migration.FromVersion,
                    "迁移起始版本必须大于等于 1。");
            }

            if (migration.ToVersion != migration.FromVersion + 1)
            {
                throw new ArgumentException(
                    "迁移目标版本必须等于起始版本 + 1。",
                    nameof(migration));
            }

            if (_migrations.ContainsKey(migration.FromVersion))
            {
                throw new InvalidOperationException(
                    $"版本 {migration.FromVersion} 的迁移器已注册。");
            }

            _migrations.Add(migration.FromVersion, migration);
        }

        /// <summary>
        /// 将存档迁移到指定版本。
        /// 版本相同直接返回原对象；高于目标版本或缺少任一迁移器时抛
        /// <see cref="InvalidDataException"/>，保留原有「不支持版本」语义。
        /// </summary>
        public SaveData Migrate(SaveData data, int targetVersion)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (targetVersion < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(targetVersion),
                    targetVersion,
                    "目标存档版本必须大于等于 1。");
            }

            if (data.SaveVersion < 1 || data.SaveVersion > targetVersion)
            {
                throw new InvalidDataException(
                    $"不支持的存档版本：{data.SaveVersion}。");
            }

            SaveData current = data;
            int steps = 0;

            while (current.SaveVersion < targetVersion)
            {
                if (steps >= MaxMigrationSteps)
                {
                    throw new InvalidDataException(
                        "存档迁移步骤过多，已中止。");
                }

                if (!_migrations.TryGetValue(
                    current.SaveVersion,
                    out ISaveMigration migration))
                {
                    throw new InvalidDataException(
                        $"不支持的存档版本：{current.SaveVersion}，" +
                        $"缺少到版本 {current.SaveVersion + 1} 的迁移器。");
                }

                SaveData migrated;

                try
                {
                    migrated = migration.Migrate(current);
                }
                catch (InvalidDataException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    throw new InvalidDataException(
                        $"存档从版本 {migration.FromVersion} 迁移到 " +
                        $"{migration.ToVersion} 失败：{exception.Message}",
                        exception);
                }

                if (migrated == null)
                {
                    throw new InvalidDataException(
                        $"存档从版本 {migration.FromVersion} 迁移到 " +
                        $"{migration.ToVersion} 失败：迁移器返回空数据。");
                }

                migrated.SaveVersion = migration.ToVersion;
                current = migrated;
                steps++;
            }

            return current;
        }
    }
}
