using NarrativeEchoes.Narrative;
using NarrativeEchoes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 正式场景结局摘要面板构建器：在 WindowRoot 最上层创建（或复用）默认隐藏的
    /// EndingSummaryPanel，把常驻组件挂到 Canvas 上的 WindowManager 同一对象，
    /// 并通过 SerializedObject 完成字段与 WindowManager 的面板引用接线。
    /// 重复执行按名称复用既有节点，不产生重复对象。
    /// </summary>
    internal static class DuskCourtEndingUiBuilder
    {
        private const int UiLayer = 5;

        internal const string PanelName = "EndingSummaryPanel";
        private const string WindowRootName = "WindowRoot";
        private const string TitleRuleName = "TitleRule";
        private const string TitleName = "TitleText";
        private const string DescriptionName = "DescriptionText";
        private const string CountName = "UnlockCountText";
        private const string NamesName = "ReachedEndingNamesText";
        private const string ContinueButtonName = "ContinueButton";
        private const string ContinueLabelName = "Text";

        private static readonly Color Gold =
            new Color(0.839f, 0.678f, 0.384f, 1f);
        private static readonly Color Body =
            new Color(0.941f, 0.910f, 0.847f, 1f);
        private static readonly Color PanelBackground =
            new Color(0.095f, 0.12f, 0.17f, 0.96f);

        public static void Build()
        {
            Transform windowRoot = Find(WindowRootName);
            WindowManager windowManager = FindSceneComponent<WindowManager>();

            if (windowManager == null)
            {
                throw new System.InvalidOperationException(
                    "[DuskCourtEndingUiBuilder] 场景中找不到 WindowManager 组件。");
            }

            TMP_Text fontSource = FindFontSource();

            if (fontSource == null)
            {
                throw new System.InvalidOperationException(
                    "[DuskCourtEndingUiBuilder] 场景中找不到可用的中文字体来源。");
            }

            Transform panel = EnsurePanelRoot(windowRoot);

            RectTransform rule = EnsureImage(panel, TitleRuleName);
            rule.anchorMin = new Vector2(0f, 1f);
            rule.anchorMax = new Vector2(1f, 1f);
            rule.pivot = new Vector2(0.5f, 1f);
            rule.anchoredPosition = new Vector2(0f, -30f);
            rule.sizeDelta = new Vector2(-96f, 3f);
            Image ruleImage = rule.GetComponent<Image>();
            ruleImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.9f);
            ruleImage.raycastTarget = false;

            RectTransform titleRect = EnsureText(
                panel,
                TitleName,
                fontSource,
                out TMP_Text titleText);
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -48f);
            titleRect.sizeDelta = new Vector2(-96f, 64f);
            titleText.text = "结局";
            titleText.fontSize = 40f;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Gold;
            titleText.raycastTarget = false;

            RectTransform descriptionRect = EnsureText(
                panel,
                DescriptionName,
                fontSource,
                out TMP_Text descriptionText);
            descriptionRect.anchorMin = new Vector2(0f, 1f);
            descriptionRect.anchorMax = new Vector2(1f, 1f);
            descriptionRect.pivot = new Vector2(0.5f, 1f);
            descriptionRect.anchoredPosition = new Vector2(0f, -120f);
            descriptionRect.sizeDelta = new Vector2(-120f, 176f);
            descriptionText.text = string.Empty;
            descriptionText.fontSize = 23f;
            descriptionText.alignment = TextAlignmentOptions.TopLeft;
            descriptionText.color = Body;
            descriptionText.raycastTarget = false;

            RectTransform countRect = EnsureText(
                panel,
                CountName,
                fontSource,
                out TMP_Text countText);
            countRect.anchorMin = new Vector2(0f, 1f);
            countRect.anchorMax = new Vector2(1f, 1f);
            countRect.pivot = new Vector2(0.5f, 1f);
            countRect.anchoredPosition = new Vector2(0f, -306f);
            countRect.sizeDelta = new Vector2(-120f, 40f);
            countText.text = "当前存档结局：0 / 3";
            countText.fontSize = 24f;
            countText.alignment = TextAlignmentOptions.Center;
            countText.color = Gold;
            countText.raycastTarget = false;

            RectTransform namesRect = EnsureText(
                panel,
                NamesName,
                fontSource,
                out TMP_Text namesText);
            namesRect.anchorMin = new Vector2(0f, 1f);
            namesRect.anchorMax = new Vector2(1f, 1f);
            namesRect.pivot = new Vector2(0.5f, 1f);
            namesRect.anchoredPosition = new Vector2(0f, -350f);
            namesRect.sizeDelta = new Vector2(-120f, 72f);
            namesText.text = "已达成结局：尚未达成";
            namesText.fontSize = 19f;
            namesText.alignment = TextAlignmentOptions.Center;
            namesText.color = Body;
            namesText.raycastTarget = false;

            Button continueButton = EnsureContinueButton(panel, fontSource);

            NarrativePresenter presenter =
                FindSceneComponent<NarrativePresenter>();
            if (presenter == null)
            {
                throw new System.InvalidOperationException(
                    "[DuskCourtEndingUiBuilder] 场景中找不到 NarrativePresenter。");
            }

            DuskCourtEndingStager stager =
                FindSceneComponent<DuskCourtEndingStager>();
            if (stager == null)
            {
                throw new System.InvalidOperationException(
                    "[DuskCourtEndingUiBuilder] 场景中找不到 DuskCourtEndingStager。");
            }

            EndingSummaryPanel panelComponent =
                windowManager.GetComponent<EndingSummaryPanel>();
            if (panelComponent == null)
            {
                panelComponent =
                    windowManager.gameObject.AddComponent<EndingSummaryPanel>();
            }

            SerializedObject serialized = new SerializedObject(panelComponent);
            serialized.FindProperty("_panelRoot").objectReferenceValue =
                panel.gameObject;
            serialized.FindProperty("_titleText").objectReferenceValue = titleText;
            serialized.FindProperty("_descriptionText").objectReferenceValue =
                descriptionText;
            serialized.FindProperty("_unlockCountText").objectReferenceValue =
                countText;
            serialized.FindProperty("_reachedEndingNamesText").objectReferenceValue =
                namesText;
            serialized.FindProperty("_continueButton").objectReferenceValue =
                continueButton;
            serialized.FindProperty("_narrativePresenter").objectReferenceValue =
                presenter;
            serialized.FindProperty("_endingStager").objectReferenceValue = stager;
            serialized.FindProperty("_windowManager").objectReferenceValue =
                windowManager;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject managerSerialized = new SerializedObject(windowManager);
            managerSerialized.FindProperty("_endingSummaryPanel")
                .objectReferenceValue = panel.gameObject;
            managerSerialized.ApplyModifiedPropertiesWithoutUndo();

            // 面板默认隐藏，且保持在 WindowRoot 最后一个子节点（最上层）
            panel.SetAsLastSibling();
            panel.gameObject.SetActive(false);
        }

        private static Transform EnsurePanelRoot(Transform windowRoot)
        {
            Transform existing = windowRoot.Find(PanelName);
            GameObject go;

            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(
                    PanelName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                go.layer = UiLayer;
                go.transform.SetParent(windowRoot, false);
            }

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(920f, 560f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;

            Image background = go.GetComponent<Image>();
            if (background == null)
            {
                background = go.AddComponent<Image>();
            }

            background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(
                "UI/Skin/UISprite.psd");
            background.type = Image.Type.Sliced;
            background.color = PanelBackground;
            background.raycastTarget = true;

            return go.transform;
        }

        private static Button EnsureContinueButton(
            Transform panel,
            TMP_Text fontSource)
        {
            Transform existing = panel.Find(ContinueButtonName);
            GameObject go;

            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(
                    ContinueButtonName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button));
                go.layer = UiLayer;
                go.transform.SetParent(panel, false);
            }

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 36f);
            rect.sizeDelta = new Vector2(280f, 56f);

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

            RectTransform labelRect = EnsureText(
                go.transform,
                ContinueLabelName,
                fontSource,
                out TMP_Text label);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            label.text = "继续探索";
            label.fontSize = 24f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Gold;
            label.raycastTarget = false;

            return button;
        }

        private static RectTransform EnsureImage(Transform parent, string name)
        {
            Transform existing = parent.Find(name);

            if (existing != null)
            {
                if (existing.GetComponent<Image>() == null)
                {
                    existing.gameObject.AddComponent<Image>();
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
            return (RectTransform)go.transform;
        }

        private static RectTransform EnsureText(
            Transform parent,
            string name,
            TMP_Text fontSource,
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
            }
            else
            {
                GameObject go = new GameObject(name, typeof(RectTransform));
                go.layer = UiLayer;
                go.transform.SetParent(parent, false);
                text = go.AddComponent<TextMeshProUGUI>();
            }

            text.raycastTarget = false;
            ApplyFont(text, fontSource);
            return (RectTransform)text.transform;
        }

        private static void ApplyFont(TMP_Text target, TMP_Text source)
        {
            if (target == null || source == null || source.font == null)
            {
                return;
            }

            if (target.font != source.font)
            {
                target.font = source.font;
            }

            Material material = source.fontSharedMaterial;
            if (material != null && target.fontSharedMaterial != material)
            {
                target.fontSharedMaterial = material;
            }
        }

        /// <summary>
        /// 优先取对话正文作为中文字体来源，其次回退到委托面板内的任意 TMP 文本。
        /// </summary>
        private static TMP_Text FindFontSource()
        {
            string[] preferred = { "DialogueText", "QuestTitle", "QuestDetailText" };

            for (int i = 0; i < preferred.Length; i++)
            {
                Transform node = TryFind(preferred[i]);

                if (node != null)
                {
                    TMP_Text candidate = node.GetComponent<TMP_Text>();

                    if (candidate != null && candidate.font != null)
                    {
                        return candidate;
                    }
                }
            }

            Transform questPanel = TryFind("QuestPanel");

            if (questPanel != null)
            {
                TMP_Text[] texts =
                    questPanel.GetComponentsInChildren<TMP_Text>(true);

                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].font != null)
                    {
                        return texts[i];
                    }
                }
            }

            return null;
        }

        private static T FindSceneComponent<T>() where T : Component
        {
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                T[] components = roots[i].GetComponentsInChildren<T>(true);

                for (int j = 0; j < components.Length; j++)
                {
                    if (components[j] != null)
                    {
                        return components[j];
                    }
                }
            }

            return null;
        }

        private static Transform Find(string name)
        {
            Transform found = TryFind(name);

            if (found == null)
            {
                throw new System.InvalidOperationException(
                    "场景中找不到 UI 对象：" + name);
            }

            return found;
        }

        private static Transform TryFind(string name)
        {
            GameObject[] roots =
                SceneManager.GetActiveScene().GetRootGameObjects();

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

            return null;
        }
    }
}
