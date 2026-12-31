using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.UI;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI.Tests
{
    /// <summary>
    /// HUD 血条/蓝条填充方式的测试。锁住两件事：
    /// ① Filled 类型走 fillAmount（HUDEnemy 既有用法不被破坏）；
    /// ② Sliced 九宫格类型改走 RectTransform 右锚点收放，圆角贴图不再被拉伸；
    /// ③ 比例 0 隐藏填充、比例越界夹紧。
    /// EditMode 下不驱动生命周期，这里直接反射调用私有静态方法。
    /// </summary>
    public class CharacterStatsUIFillTests
    {
        private static readonly MethodInfo ApplyFillMethod =
            typeof(CharacterStatsUI).GetMethod(
                "ApplyFill", BindingFlags.NonPublic | BindingFlags.Static);

        private static readonly MethodInfo CaptureMethod =
            typeof(CharacterStatsUI).GetMethod(
                "CaptureFullAnchorMaxX", BindingFlags.NonPublic | BindingFlags.Static);

        private GameObject _go;
        private Image _fill;
        private RectTransform _rect;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Fill", typeof(RectTransform));
            _rect = (RectTransform)_go.transform;
            _rect.anchorMin = new Vector2(0f, 0f);
            _rect.anchorMax = new Vector2(1f, 1f);
            _fill = _go.AddComponent<Image>();
            _fill.fillAmount = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void ApplyFill_OnSlicedImage_DrivesAnchorMaxWidth()
        {
            _fill.type = Image.Type.Sliced;

            ApplyFill(_fill, 1f, 0.5f);

            Assert.AreEqual(0.5f, _rect.anchorMax.x, 1e-4f);
            Assert.AreEqual(1f, _rect.anchorMax.y, 1e-4f);
            Assert.AreEqual(1f, _fill.fillAmount, 1e-4f);
            Assert.IsTrue(_fill.enabled);
        }

        [Test]
        public void ApplyFill_OnFilledImage_WritesFillAmountOnly()
        {
            _fill.type = Image.Type.Filled;

            ApplyFill(_fill, 1f, 0.25f);

            Assert.AreEqual(0.25f, _fill.fillAmount, 1e-4f);
            Assert.AreEqual(1f, _rect.anchorMax.x, 1e-4f);
        }

        [Test]
        public void ApplyFill_ClampsRatioAndHidesAtZero()
        {
            _fill.type = Image.Type.Sliced;

            ApplyFill(_fill, 1f, 0f);
            Assert.AreEqual(0f, _rect.anchorMax.x, 1e-4f);
            Assert.IsFalse(_fill.enabled);

            ApplyFill(_fill, 1f, 1.5f);
            Assert.AreEqual(1f, _rect.anchorMax.x, 1e-4f);
            Assert.IsTrue(_fill.enabled);
        }

        [Test]
        public void ApplyFill_WithInsetAnchors_MapsBetweenMinAndFullRight()
        {
            _rect.anchorMin = new Vector2(0.1f, 0f);
            _rect.anchorMax = new Vector2(0.9f, 1f);
            _fill.type = Image.Type.Sliced;

            float fullRight = CaptureFullAnchorMaxX(_fill);
            ApplyFill(_fill, fullRight, 0.5f);

            Assert.AreEqual(0.9f, fullRight, 1e-4f);
            Assert.AreEqual(0.5f, _rect.anchorMax.x, 1e-4f);
        }

        private static float CaptureFullAnchorMaxX(Image fill)
        {
            return (float)CaptureMethod.Invoke(null, new object[] { fill });
        }

        private static void ApplyFill(Image fill, float fullAnchorMaxX, float ratio)
        {
            ApplyFillMethod.Invoke(null, new object[] { fill, fullAnchorMaxX, ratio });
        }
    }
}
