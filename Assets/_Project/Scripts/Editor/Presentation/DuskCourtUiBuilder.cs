using NarrativeEchoes.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 只调整对话框的肖像陈列，保留现有 uGUI 层级、按钮和事件绑定。
    /// </summary>
    internal static class DuskCourtUiBuilder
    {
        private const string ClassicCardName = "DuskCourtClassicPortrait";
        private const string AiCardName = "DuskCourtAiPortrait";

        // 四个 AI 守护者用自身 NPC ID；固定叙事（NPC_Plain、守门者、留声灯、回响核心）
        // 复用同一批肖像，让经典对话卡也能按说话者切换
        private static readonly string[] PortraitNpcIds =
        {
            "yan",
            "zhuo",
            "lan",
            "ya",
            "plain_guard",
            "npc_ruins_guard",
            "testimony_yan",
            "testimony_zhuo",
            "testimony_lan",
            "testimony_ya",
            "dusk_core"
        };

        private static readonly string[] PortraitFiles =
        {
            "Yan.png",
            "Zhuo.png",
            "Lan.png",
            "Ya.png",
            "PlainGuard.png",
            "Yan.png",
            "Yan.png",
            "Zhuo.png",
            "Lan.png",
            "Ya.png",
            "GuardianCore.png"
        };

        public static void Build()
        {
            Transform dialoguePanel = Find("DialoguePanel");
            Transform aiPanel = Find("AIDialoguePanel");
            RemoveChild(dialoguePanel, ClassicCardName);
            RemoveChild(aiPanel, AiCardName);

            RectTransform nameText =
                Find("NPCNameText").GetComponent<RectTransform>();
            RectTransform dialogueText =
                Find("DialogueText").GetComponent<RectTransform>();
            nameText.anchoredPosition = new Vector2(188f, -14f);
            nameText.sizeDelta = new Vector2(1176f, 36f);
            dialogueText.anchoredPosition = new Vector2(188f, -54f);
            dialogueText.sizeDelta = new Vector2(1176f, 116f);

            RectTransform replyText =
                Find("ReplyText").GetComponent<RectTransform>();
            replyText.sizeDelta = new Vector2(1160f, 288f);

            Image classicPortrait = CreatePortraitCard(
                dialoguePanel,
                ClassicCardName,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(24f, 24f),
                new Vector2(148f, 148f));
            Image aiPortrait = CreatePortraitCard(
                aiPanel,
                AiCardName,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-28f, -68f),
                new Vector2(196f, 196f));

            classicPortrait.transform.parent.gameObject
                .SetActive(false);
            aiPortrait.transform.parent.gameObject.SetActive(false);

            Transform manager = Find("AI Dialogue Manager");
            DialoguePortraitPresenter oldPresenter =
                manager.GetComponent<DialoguePortraitPresenter>();

            if (oldPresenter != null)
            {
                Object.DestroyImmediate(oldPresenter);
            }

            DialoguePortraitPresenter presenter =
                manager.gameObject.AddComponent<DialoguePortraitPresenter>();
            SerializedObject serialized = new SerializedObject(presenter);
            serialized.FindProperty("_classicPortraitRoot")
                .objectReferenceValue =
                classicPortrait.transform.parent.gameObject;
            serialized.FindProperty("_classicPortrait")
                .objectReferenceValue = classicPortrait;
            serialized.FindProperty("_aiPortraitRoot")
                .objectReferenceValue =
                aiPortrait.transform.parent.gameObject;
            serialized.FindProperty("_aiPortrait")
                .objectReferenceValue = aiPortrait;

            SerializedProperty portraits =
                serialized.FindProperty("_portraits");
            portraits.arraySize = PortraitNpcIds.Length;
            for (int i = 0; i < PortraitNpcIds.Length; i++)
            {
                SetPortrait(
                    portraits.GetArrayElementAtIndex(i),
                    PortraitNpcIds[i],
                    DuskCourtAssetFactory.LoadPortrait(
                        PortraitFiles[i]));
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Image CreatePortraitCard(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 position,
            Vector2 size)
        {
            GameObject root = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            root.layer = 5;
            root.transform.SetParent(parent, false);
            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = anchorMin;
            rootRect.anchorMax = anchorMax;
            rootRect.pivot = pivot;
            rootRect.anchoredPosition = position;
            rootRect.sizeDelta = size;
            Image background = root.GetComponent<Image>();
            background.color = new Color(0.095f, 0.12f, 0.17f, 0.96f);
            background.raycastTarget = false;

            GameObject portraitObject = new GameObject(
                "Portrait",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            portraitObject.layer = 5;
            portraitObject.transform.SetParent(root.transform, false);
            RectTransform portraitRect =
                (RectTransform)portraitObject.transform;
            portraitRect.anchorMin = Vector2.zero;
            portraitRect.anchorMax = Vector2.one;
            portraitRect.offsetMin = new Vector2(10f, 10f);
            portraitRect.offsetMax = new Vector2(-10f, -10f);
            Image portrait = portraitObject.GetComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            GameObject accentObject = new GameObject(
                "GoldRule",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            accentObject.layer = 5;
            accentObject.transform.SetParent(root.transform, false);
            RectTransform accentRect =
                (RectTransform)accentObject.transform;
            accentRect.anchorMin = new Vector2(0f, 1f);
            accentRect.anchorMax = new Vector2(1f, 1f);
            accentRect.pivot = new Vector2(0.5f, 1f);
            accentRect.anchoredPosition = new Vector2(0f, -5f);
            accentRect.sizeDelta = new Vector2(-24f, 3f);
            Image accent = accentObject.GetComponent<Image>();
            accent.color = new Color(0.84f, 0.68f, 0.38f, 0.9f);
            accent.raycastTarget = false;
            return portrait;
        }

        private static void SetPortrait(
            SerializedProperty binding,
            string npcId,
            Sprite sprite)
        {
            binding.FindPropertyRelative("_npcId").stringValue = npcId;
            binding.FindPropertyRelative("_portrait").objectReferenceValue =
                sprite;
        }

        private static void RemoveChild(
            Transform parent,
            string childName)
        {
            Transform child = parent.Find(childName);

            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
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
