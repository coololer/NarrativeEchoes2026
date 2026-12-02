namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// 可交互对象的统一契约。
    /// 检测器只认这个接口，不关心交互者是 NPC、宝箱还是地上的物品。
    /// 新增可交互类型时实现本接口即可，检测与触发逻辑无需改动。
    /// </summary>
    public interface IInteractable
    {
        /// <summary>
        /// 执行一次交互。由 InteractionDetector 在玩家按下交互键时调用。
        /// </summary>
        void Interact();
    }
}
