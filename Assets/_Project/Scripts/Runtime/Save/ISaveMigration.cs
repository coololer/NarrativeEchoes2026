namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 存档版本迁移器：把某一个版本的存档升级到下一个版本。
    /// 未来升级存档结构（例如 V2 加入 NPC 好感度与长期对话摘要）时，
    /// 实现该接口并注册到 <see cref="SaveMigrationRegistry"/>，
    /// 旧存档会在 Load 时按版本链自动迁移，不再直接因版本不符失败。
    /// </summary>
    public interface ISaveMigration
    {
        /// <summary>
        /// 迁移前的存档版本号，必须大于等于 1。
        /// </summary>
        int FromVersion { get; }

        /// <summary>
        /// 迁移后的存档版本号，必须等于 FromVersion + 1。
        /// </summary>
        int ToVersion { get; }

        /// <summary>
        /// 就地补全或转换存档数据。
        /// 返回值不能为 null；SaveVersion 由迁移管线统一写入，迁移器无需自行设置。
        /// </summary>
        SaveData Migrate(SaveData data);
    }
}
