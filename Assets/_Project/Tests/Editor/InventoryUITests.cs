using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.UI.Tests
{
    /// <summary>
    /// 背包详情标签中文化：英文标签映射为中文，未知标签保留原文；
    /// 详情区只显示映射后的文案，不改写 ItemData.Tags 原数据。
    /// 没有格位模板时走文字列表降级路径，这里顺便锁定降级路径仍能正常展示详情。
    /// </summary>
    public class InventoryUITests
    {
        private GameObject _worldObject;
        private InventoryManager _inventoryManager;
        private ItemData _item;

        private GameObject _uiObject;
        private InventoryUI _inventoryUI;
        private TextMeshProUGUI _detailText;
        private TextMeshProUGUI _listText;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _worldObject = new GameObject("InventoryUITests_World");
            _inventoryManager = _worldObject.AddComponent<InventoryManager>();

            _item = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject itemSerialized = new SerializedObject(_item);
            itemSerialized.FindProperty("_itemId").stringValue = "AncientKey";
            itemSerialized.FindProperty("_displayName").stringValue = "古旧钥匙";
            itemSerialized.FindProperty("_description").stringValue = "一把看起来年代久远的钥匙。";
            itemSerialized.FindProperty("_itemType").intValue = (int)ItemType.QuestItem;
            itemSerialized.FindProperty("_maxStack").intValue = 99;
            SerializedProperty tags = itemSerialized.FindProperty("_tags");
            tags.arraySize = 3;
            tags.GetArrayElementAtIndex(0).stringValue = "KeyItem";
            tags.GetArrayElementAtIndex(1).stringValue = "QuestItem";
            tags.GetArrayElementAtIndex(2).stringValue = "Ancient";
            itemSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject inventorySerialized = new SerializedObject(_inventoryManager);
            SerializedProperty catalog = inventorySerialized.FindProperty("_itemCatalog");
            catalog.arraySize = 1;
            catalog.GetArrayElementAtIndex(0).objectReferenceValue = _item;
            inventorySerialized.ApplyModifiedPropertiesWithoutUndo();

            _uiObject = new GameObject("InventoryUI", typeof(RectTransform));
            _detailText = CreateText(_uiObject, "Detail");
            _listText = CreateText(_uiObject, "List");
            _inventoryUI = _uiObject.AddComponent<InventoryUI>();

            SerializedObject uiSerialized = new SerializedObject(_inventoryUI);
            uiSerialized.FindProperty("_inventory").objectReferenceValue = _inventoryManager;
            uiSerialized.FindProperty("_detailText").objectReferenceValue = _detailText;
            uiSerialized.FindProperty("_listText").objectReferenceValue = _listText;
            uiSerialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(1, _inventoryManager.AddItem("AncientKey", 1), "测试物品应成功入包");
            Invoke(_inventoryUI, "OnEnable");
            Invoke(_inventoryUI, "OnSlotClicked", 0);
        }

        [TearDown]
        public void TearDown()
        {
            if (_inventoryUI != null)
                Invoke(_inventoryUI, "OnDisable");

            if (_uiObject != null) Object.DestroyImmediate(_uiObject);
            if (_worldObject != null) Object.DestroyImmediate(_worldObject);
            if (_item != null) Object.DestroyImmediate(_item);

            _uiObject = null;
            _inventoryUI = null;
            _detailText = null;
            _listText = null;
            _worldObject = null;
            _inventoryManager = null;
            _item = null;

            EventBus.ClearAll();
        }

        // ---------- 标签映射 ----------

        [TestCase("Healing", "恢复")]
        [TestCase("Consumble", "消耗品")]
        [TestCase("Consumable", "消耗品")]
        [TestCase("QuestItem", "任务物品")]
        [TestCase("KeyItem", "关键物品")]
        [TestCase("Ancient", "古旧")]
        [TestCase("UnknownTag", "UnknownTag")]
        public void Describe_Tag_MapsKnownAndKeepsUnknown(string tag, string expected)
        {
            Assert.AreEqual(expected, ItemTagText.Describe(tag));
        }

        [Test]
        public void Describe_Tag_BlankOrNull_ReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, ItemTagText.Describe(null));
            Assert.AreEqual(string.Empty, ItemTagText.Describe("   "));
        }

        [Test]
        public void DescribeAll_JoinsKnownTagsWithChineseDelimiter()
        {
            Assert.AreEqual(
                "关键物品、任务物品、古旧",
                ItemTagText.DescribeAll(new[] { "KeyItem", "QuestItem", "Ancient" }));
            Assert.AreEqual(
                "恢复、消耗品",
                ItemTagText.DescribeAll(new[] { "Healing", "Consumble" }));
        }

        [Test]
        public void DescribeAll_EmptyOrBlank_ReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, ItemTagText.DescribeAll(null));
            Assert.AreEqual(string.Empty, ItemTagText.DescribeAll(new string[0]));
            Assert.AreEqual(string.Empty, ItemTagText.DescribeAll(new[] { " ", string.Empty }));
        }

        // ---------- 详情区 ----------

        [Test]
        public void Detail_ShowsMappedChineseTagsInsteadOfRawEnglish()
        {
            StringAssert.Contains("标签：关键物品、任务物品、古旧", _detailText.text);
            StringAssert.DoesNotContain("KeyItem", _detailText.text);
            StringAssert.DoesNotContain("QuestItem", _detailText.text);
        }

        [Test]
        public void Detail_DoesNotModifyRawTagsData()
        {
            Assert.AreEqual("KeyItem", _item.Tags[0], "原数据标签不应被改写");
            Assert.AreEqual("QuestItem", _item.Tags[1]);
            Assert.AreEqual("Ancient", _item.Tags[2]);
        }

        private static TextMeshProUGUI CreateText(GameObject parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            return go.AddComponent<TextMeshProUGUI>();
        }

        private static void Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "找不到方法：" + methodName);
            method.Invoke(target, args);
        }
    }
}
