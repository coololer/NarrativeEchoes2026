using NarrativeEchoes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 把现有 uGUI 面板统一成「回声档案」语言：背包图标与用途、委托单、
    /// 档案式选项条目、存档槽位地点与记忆肖像。只改表现，不改业务脚本契约。
    /// </summary>
    internal static class DuskCourtArchiveUiBuilder
    {
        private const int UiLayer = 5;
        private const string ChoiceButtonPrefabPath =
            "Assets/_Project/Prefabs/ChoiceButtonPrefab.prefab";

        private static readonly Color Gold =
            new Color(0.839f, 0.678f, 0.384f, 1f);
        private static readonly Color Body =
            new Color(0.941f, 0.910f, 0.847f, 1f);

        private static readonly string[] PortraitIds =
        {
            "yan",
            "zhuo",
            "lan",
            "ya",
            "plain",
            "core"
        };

        private static readonly string[] PortraitFiles =
        {
            "Yan.png",
            "Zhuo.png",
            "Lan.png",
            "Ya.png",
            "PlainGuard.png",
            "GuardianCore.png"
        };

        public static void Build()
        {
            DuskCourtIconFactory.PrepareAll();
            RestyleInventory();
            RestyleQuest();
            RestyleChoicePrefab();
            RestyleChoicePanel();
            RestyleSaveSlots();
        }

        private static void RestyleInventory()
        {
            Transform panel = Find("InventoryPanel");
            Transform template = Find("BackpackGrid").Find("SlotTemplate");

            if (template == null)
            {
                throw new System.InvalidOperationException(
                    "找不到背包格位模板 SlotTemplate。");
            }

            RectTransform iconRect =
                EnsureImage(template, "SlotIcon", out Image iconImage);
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 1f);
            iconRect.anchoredPosition = new Vector2(0f, -6f);
            iconRect.sizeDelta = new Vector2(34f, 34f);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            iconImage.enabled = false;

            Transform nameNode = template.Find("SlotName");

            if (nameNode != null)
            {
                RectTransform nameRect = (RectTransform)nameNode;
                nameRect.anchorMin = new Vector2(0f, 1f);
                nameRect.anchorMax = new Vector2(1f, 1f);
                nameRect.pivot = new Vector2(0.5f, 1f);
                nameRect.anchoredPosition = new Vector2(0f, -42f);
                nameRect.sizeDelta = new Vector2(-8f, 16f);
                TMP_Text nameText = nameNode.GetComponent<TMP_Text>();

                if (nameText != null)
                {
                    nameText.fontSize = 12f;
                    nameText.alignment = TextAlignmentOptions.Center;
                    nameText.color = Body;
                }
            }

            Transform amountNode = template.Find("SlotAmount");

            if (amountNode != null)
            {
                RectTransform amountRect = (RectTransform)amountNode;
                amountRect.anchorMin = new Vector2(1f, 0f);
                amountRect.anchorMax = new Vector2(1f, 0f);
                amountRect.pivot = new Vector2(1f, 0f);
                amountRect.anchoredPosition = new Vector2(-5f, 3f);
                amountRect.sizeDelta = new Vector2(44f, 16f);
                TMP_Text amountText = amountNode.GetComponent<TMP_Text>();

                if (amountText != null)
                {
                    amountText.fontSize = 12f;
                    amountText.alignment = TextAlignmentOptions.Right;
                    amountText.color = Gold;
                }
            }

            Transform detailPanel = panel.Find("InventoryDetailPanel");
            RectTransform detailIconRect =
                EnsureImage(detailPanel, "DetailIcon", out Image detailIcon);
            detailIconRect.anchorMin = new Vector2(0f, 1f);
            detailIconRect.anchorMax = new Vector2(0f, 1f);
            detailIconRect.pivot = new Vector2(0f, 1f);
            detailIconRect.anchoredPosition = new Vector2(20f, -14f);
            detailIconRect.sizeDelta = new Vector2(64f, 64f);
            detailIcon.preserveAspect = true;
            detailIcon.raycastTarget = false;
            detailIcon.enabled = false;

            Transform detailText = detailPanel.Find("InventoryDetailText");

            if (detailText != null)
            {
                RectTransform detailRect = (RectTransform)detailText;
                detailRect.anchorMin = Vector2.zero;
                detailRect.anchorMax = Vector2.one;
                detailRect.pivot = new Vector2(0.5f, 0.5f);
                detailRect.offsetMin = new Vector2(20f, 70f);
                detailRect.offsetMax = new Vector2(-20f, -88f);
            }

            TMP_Text labelSource = detailText != null
                ? detailText.GetComponent<TMP_Text>()
                : null;
            Button useButton = EnsureUseButton(detailPanel, labelSource);

            InventoryUI inventoryUi = panel.GetComponent<InventoryUI>();

            if (inventoryUi != null)
            {
                SerializedObject serialized = new SerializedObject(inventoryUi);
                serialized.FindProperty("_detailIcon")
                    .objectReferenceValue = detailIcon;
                serialized.FindProperty("_useButton")
                    .objectReferenceValue = useButton;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// 详情区底部的「使用」按钮：沿用关闭按钮的配色与九宫格底图，
        /// 文本字体从详情文本复制，保证中文不落到缺字的默认字体上。
        /// </summary>
        private static Button EnsureUseButton(
            Transform detailPanel,
            TMP_Text labelSource)
        {
            Transform existing = detailPanel.Find("InventoryUseButton");
            GameObject go;

            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(
                    "InventoryUseButton",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button));
                go.layer = UiLayer;
                go.transform.SetParent(detailPanel, false);
            }

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(20f, 18f);
            rect.sizeDelta = new Vector2(272f, 42f);

            Image image = go.GetComponent<Image>();

            if (image == null)
            {
                image = go.AddComponent<Image>();
            }

            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(
                "UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            image.color = Color.white;

            Button button = go.GetComponent<Button>();

            if (button == null)
            {
                button = go.AddComponent<Button>();
            }

            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.145098f, 0.172549f, 0.219608f, 1f);
            colors.highlightedColor = new Color(0.203922f, 0.243137f, 0.313725f, 1f);
            colors.pressedColor = new Color(0.090196f, 0.105882f, 0.141176f, 1f);
            colors.selectedColor = new Color(0.203922f, 0.243137f, 0.313725f, 1f);
            colors.disabledColor = new Color(0.211765f, 0.231373f, 0.266667f, 0.75f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            button.colors = colors;

            Transform textNode = go.transform.Find("Text");
            TMP_Text label;

            if (textNode != null)
            {
                label = textNode.GetComponent<TMP_Text>();

                if (label == null)
                {
                    label = textNode.gameObject.AddComponent<TextMeshProUGUI>();
                }
            }
            else
            {
                GameObject textGo = new GameObject(
                    "Text",
                    typeof(RectTransform),
                    typeof(CanvasRenderer));
                textGo.layer = UiLayer;
                textGo.transform.SetParent(go.transform, false);
                label = textGo.AddComponent<TextMeshProUGUI>();
            }

            RectTransform labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            label.text = "使用";
            label.fontSize = 22f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Gold;
            label.raycastTarget = false;

            if (labelSource != null && labelSource.font != null &&
                label.font != labelSource.font)
            {
                label.font = labelSource.font;
                label.fontSharedMaterial = labelSource.font.material;
            }

            return button;
        }

        private static void RestyleQuest()
        {
            Transform panel = Find("QuestPanel");
            Transform titleNode = panel.Find("QuestTitle");

            if (titleNode != null)
            {
                TMP_Text title = titleNode.GetComponent<TMP_Text>();

                if (title != null)
                {
                    title.text = "回声档案 · 委托单";
                }

                ((RectTransform)titleNode).sizeDelta = new Vector2(460f, 40f);
            }

            RectTransform ruleRect = EnsureImage(
                panel,
                "TitleRule",
                out Image ruleImage);
            ruleRect.anchorMin = new Vector2(0f, 1f);
            ruleRect.anchorMax = new Vector2(0f, 1f);
            ruleRect.pivot = new Vector2(0f, 1f);
            ruleRect.anchoredPosition = new Vector2(24f, -56f);
            ruleRect.sizeDelta = new Vector2(712f, 2f);
            ruleImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.45f);
            ruleImage.raycastTarget = false;

            StyleQuestColumn(panel, "QuestListBox", "委托列表");
            StyleQuestColumn(panel, "QuestDetailBox", "委托详情");

            Transform listText = panel.Find("QuestListBox/QuestListText");

            if (listText != null)
            {
                RectTransform listRect = (RectTransform)listText;
                listRect.anchorMin = Vector2.zero;
                listRect.anchorMax = Vector2.one;
                listRect.offsetMin = new Vector2(14f, 14f);
                listRect.offsetMax = new Vector2(-14f, -40f);
            }

            Transform detailText = panel.Find("QuestDetailBox/QuestDetailText");

            if (detailText != null)
            {
                RectTransform detailRect = (RectTransform)detailText;
                detailRect.anchorMin = Vector2.zero;
                detailRect.anchorMax = Vector2.one;
                detailRect.offsetMin = new Vector2(16f, 58f);
                detailRect.offsetMax = new Vector2(-16f, -44f);
            }
        }

        private static void StyleQuestColumn(
            Transform panel,
            string boxName,
            string caption)
        {
            Transform box = panel.Find(boxName);

            if (box == null)
            {
                return;
            }

            RectTransform captionRect =
                EnsureText(box, "ColumnCaption", out TMP_Text captionText);
            TMP_Text fontSource = box.GetComponentInChildren<TMP_Text>(true);

            if (fontSource != null)
            {
                // 新建 TMP 默认用内置西文字体，中文必须显式沿用项目里的中文字体
                captionText.font = fontSource.font;
            }

            captionText.text = caption;
            captionText.fontSize = 16f;
            captionText.color = Gold;
            captionText.alignment = TextAlignmentOptions.Left;
            captionRect.anchorMin = new Vector2(0f, 1f);
            captionRect.anchorMax = new Vector2(0f, 1f);
            captionRect.pivot = new Vector2(0f, 1f);
            captionRect.anchoredPosition = new Vector2(20f, -10f);
            captionRect.sizeDelta = new Vector2(200f, 24f);
        }

        private static void RestyleChoicePrefab()
        {
            GameObject root =
                PrefabUtility.LoadPrefabContents(ChoiceButtonPrefabPath);

            if (root == null)
            {
                throw new System.InvalidOperationException(
                    "找不到选项按钮预制体：" + ChoiceButtonPrefabPath);
            }

            try
            {
                Transform labelNode = root.transform.Find("Text (TMP)");

                if (labelNode == null)
                {
                    throw new System.InvalidOperationException(
                        "选项按钮预制体缺少 Text (TMP) 子节点。");
                }

                TMP_Text labelText = labelNode.GetComponent<TMP_Text>();
                RectTransform labelRect = (RectTransform)labelNode;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(70f, 0f);
                labelRect.offsetMax = new Vector2(-24f, 0f);
                labelText.alignment = TextAlignmentOptions.Left;
                labelText.color = Body;

                RectTransform accentRect = EnsureImage(
                    root.transform,
                    "Accent",
                    out Image accentImage);
                accentRect.anchorMin = new Vector2(0f, 0f);
                accentRect.anchorMax = new Vector2(0f, 1f);
                accentRect.pivot = new Vector2(0f, 0.5f);
                accentRect.anchoredPosition = Vector2.zero;
                accentRect.sizeDelta = new Vector2(4f, 0f);
                accentImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.85f);
                accentImage.raycastTarget = false;

                RectTransform indexRect = EnsureText(
                    root.transform,
                    "Index",
                    out TMP_Text indexText);
                indexRect.anchorMin = new Vector2(0f, 0.5f);
                indexRect.anchorMax = new Vector2(0f, 0.5f);
                indexRect.pivot = new Vector2(0f, 0.5f);
                indexRect.anchoredPosition = new Vector2(22f, 0f);
                indexRect.sizeDelta = new Vector2(40f, 32f);
                indexText.font = labelText.font;
                indexText.text = "01";
                indexText.fontSize = 18f;
                indexText.color = Gold;
                indexText.alignment = TextAlignmentOptions.Left;

                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    ChoiceButtonPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RestyleChoicePanel()
        {
            Transform container = Find("ButtonContainer");
            VerticalLayoutGroup layout =
                container.GetComponent<VerticalLayoutGroup>();

            if (layout == null)
            {
                return;
            }

            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            EditorUtility.SetDirty(layout);
        }

        private static void RestyleSaveSlots()
        {
            Sprite[] portraits = new Sprite[PortraitFiles.Length];

            for (int i = 0; i < PortraitFiles.Length; i++)
            {
                portraits[i] =
                    DuskCourtAssetFactory.LoadPortrait(PortraitFiles[i]);
            }

            for (int i = 1; i <= 3; i++)
            {
                RestyleSaveSlot("SaveSlot_" + i, portraits);
            }
        }

        private static void RestyleSaveSlot(
            string slotName,
            Sprite[] portraits)
        {
            Transform slot = Find(slotName);
            Transform titleNode = slot.Find("SlotTitle");
            Transform statusNode = slot.Find("Status");
            Transform saveTimeNode = slot.Find("SaveTime");
            TMP_Text title = titleNode.GetComponent<TMP_Text>();
            TMP_Text status = statusNode.GetComponent<TMP_Text>();
            TMP_Text saveTime = saveTimeNode.GetComponent<TMP_Text>();

            RectTransform titleRect = (RectTransform)titleNode;
            titleRect.anchoredPosition = new Vector2(22f, 102f);
            titleRect.sizeDelta = new Vector2(200f, 36f);
            title.alignment = TextAlignmentOptions.Left;

            RectTransform statusRect = (RectTransform)statusNode;
            statusRect.anchoredPosition = new Vector2(22f, 62f);
            statusRect.sizeDelta = new Vector2(200f, 30f);
            status.alignment = TextAlignmentOptions.Left;

            RectTransform locationRect =
                EnsureText(slot, "Location", out TMP_Text locationText);
            locationRect.anchorMin = new Vector2(0.5f, 0.5f);
            locationRect.anchorMax = new Vector2(0.5f, 0.5f);
            locationRect.pivot = new Vector2(0.5f, 0.5f);
            locationRect.anchoredPosition = new Vector2(0f, -26f);
            locationRect.sizeDelta = new Vector2(270f, 26f);

            if (saveTime != null)
            {
                // 新建 TMP 默认用内置西文字体，中文必须显式沿用项目里的中文字体
                locationText.font = saveTime.font;
            }

            locationText.text = string.Empty;
            locationText.fontSize = 16f;
            locationText.color = Gold;
            locationText.alignment = TextAlignmentOptions.Center;

            RectTransform portraitRect =
                EnsureImage(slot, "Portrait", out Image portraitImage);
            portraitRect.anchorMin = new Vector2(0.5f, 0.5f);
            portraitRect.anchorMax = new Vector2(0.5f, 0.5f);
            portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.anchoredPosition = new Vector2(-112f, 94f);
            portraitRect.sizeDelta = new Vector2(58f, 58f);
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;
            portraitImage.enabled = false;

            SaveSlotView view = slot.GetComponent<SaveSlotView>();

            if (view == null)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(view);
            serialized.FindProperty("_locationText")
                .objectReferenceValue = locationText;
            serialized.FindProperty("_portraitImage")
                .objectReferenceValue = portraitImage;
            SerializedProperty bindings =
                serialized.FindProperty("_portraitBindings");
            bindings.arraySize = PortraitIds.Length;

            for (int i = 0; i < PortraitIds.Length; i++)
            {
                SerializedProperty element =
                    bindings.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_portraitId").stringValue =
                    PortraitIds[i];
                element.FindPropertyRelative("_portrait")
                    .objectReferenceValue = portraits[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform EnsureImage(
            Transform parent,
            string name,
            out Image image)
        {
            Transform existing = parent.Find(name);

            if (existing != null)
            {
                image = existing.GetComponent<Image>();

                if (image == null)
                {
                    image = existing.gameObject.AddComponent<Image>();
                }

                return (RectTransform)existing;
            }

            GameObject go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);
            image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        private static RectTransform EnsureText(
            Transform parent,
            string name,
            out TMP_Text text)
        {
            Transform existing = parent.Find(name);

            if (existing != null)
            {
                text = existing.GetComponent<TMP_Text>();

                if (text == null)
                {
                    text = existing.gameObject.AddComponent<TextMeshProUGUI>();
                }

                return (RectTransform)existing;
            }

            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);
            text = go.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        private static Transform Find(string name)
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms =
                    roots[i].GetComponentsInChildren<Transform>(true);

                for (int j = 0; j < transforms.Length; j++)
                {
                    if (transforms[j].name == name)
                    {
                        return transforms[j];
                    }
                }
            }

            throw new System.InvalidOperationException(
                "场景中找不到 UI 对象：" + name);
        }
    }
}
