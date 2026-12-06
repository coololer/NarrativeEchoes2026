
namespace NarrativeEchoes.Inventory
{
    public enum ItemType
    {
        //消耗品：药水 卷轴 使用后数量-1
        //任务物品：钥匙 任务道具 不消耗 可被任务条件检查
        Consumable,
        QuestItem,
        NarrativeKey,
    }
}