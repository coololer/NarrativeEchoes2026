namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 存档槽位摘要，只用于 UI 展示。
    /// 不包含完整游戏状态。
    /// </summary>
    public class SaveSlotInfo
    {
        public int SlotIndex { get; set; }

        /// <summary>
        /// 槽位是否存在存档文件。
        /// </summary>
        public bool HasSave { get; set; }

        /// <summary>
        /// 存档是否能正常读取且版本兼容。
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// 转换为本地时间后的显示文本。
        /// </summary>
        public string SaveTimeText { get; set; } = string.Empty;

        /// <summary>
        /// 无效存档的错误说明。
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// 保存时玩家所处地点，由存档内已有坐标换算；空串表示未知或无效存档。
        /// 只用于界面展示，不写入存档结构。
        /// </summary>
        public string LocationText { get; set; } = string.Empty;

        /// <summary>
        /// 地点对应的记忆肖像 ID（yan / zhuo / lan / ya / plain / core）；空串表示无缩略图。
        /// </summary>
        public string PortraitId { get; set; } = string.Empty;
    }
}
