using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UFlex.Tests
{
    public sealed class PlayModeTests
    {
        private GameObject _canvas;
        private FlexRoot _root;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Canvas", typeof(Canvas));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _root = Add<FlexRoot>("Root", _canvas.transform);
            _root.RectTransform.sizeDelta = new Vector2(400, 300);
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_canvas);

        private static T Add<T>(string name, Transform parent) where T : FlexElement
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.AddComponent<T>();
        }

        private FlexElement Box(string name, float height)
        {
            FlexElement box = Add<FlexElement>(name, _root.transform);
            box.Height = height;
            return box;
        }

        private FlexElement Text(string content)
        {
            FlexElement element = Add<FlexElement>("Text", _root.transform);
            var text = element.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 24;
            text.text = content;
            return element;
        }

        private static float Top(FlexElement e) => -e.RectTransform.offsetMax.y;
        private static float Height(FlexElement e) => e.RectTransform.rect.height;

        private static IEnumerator Frame()
        {
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TextChangedAtRuntime()
        {
            FlexElement text = Text("One"), below = Box("Below", 20);
            yield return Frame();
            float one = Height(text);
            Assert.Greater(one, 10);
            text.GetComponent<TMP_Text>().text = "One\nTwo\nThree";
            yield return Frame();
            Assert.Greater(Height(text), one * 2.5f);
            Assert.AreEqual(Height(text), Top(below), 0.01f);
        }

        [UnityTest]
        public IEnumerator LayoutNowIsImmediate()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            _root.LayoutNow();
            Assert.AreEqual(40, Top(b), 0.01f);
            a.Height = 70;
            _root.LayoutNow();
            Assert.AreEqual(70, Top(b), 0.01f);
            yield break;
        }

        [UnityTest]
        public IEnumerator SpawnHideDestroy()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            yield return Frame();
            FlexElement c = Box("C", 60);
            c.transform.SetAsFirstSibling();
            yield return Frame();
            Assert.AreEqual(100, Top(b), 0.01f);
            c.gameObject.SetActive(false);
            yield return Frame();
            Assert.AreEqual(40, Top(b), 0.01f);
            Object.Destroy(a.gameObject);
            yield return Frame();
            Assert.AreEqual(0, Top(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator ScrollContentFitsHeight()
        {
            var view = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            view.transform.SetParent(_canvas.transform, false);
            ((RectTransform)view.transform).sizeDelta = new Vector2(200, 100);
            FlexRoot content = Add<FlexRoot>("Content", view.transform);
            content.RectTransform.anchorMin = new Vector2(0, 1);
            content.RectTransform.anchorMax = Vector2.one;
            content.RectTransform.sizeDelta = Vector2.zero;
            content.FitHeight = true;
            view.GetComponent<ScrollRect>().content = content.RectTransform;
            for (int i = 0; i < 10; i++) Add<FlexElement>("Row", content.transform).Height = 30;
            yield return Frame();
            Assert.AreEqual(new Vector2(200, 300), content.RectTransform.rect.size);
            Object.Destroy(content.transform.GetChild(0).gameObject);
            yield return Frame();
            Assert.AreEqual(270, content.RectTransform.rect.height, 0.01f);
        }

        [UnityTest]
        public IEnumerator ChangeRequestedDuringLayoutIsNotLost()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            var trigger = a.gameObject.AddComponent<ResizeListener>();
            trigger.Changed = () => b.Height = Height(a) * 2;
            yield return Frame();
            a.Height = 45;
            for (int i = 0; i < 4; i++) yield return null;
            Assert.AreEqual(90, Height(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator RowWithWrapAndPercent()
        {
            _root.FlexDirection = FlexDirection.Row;
            _root.FlexWrap = Wrap.Wrap;
            var items = new FlexElement[4];
            for (int i = 0; i < 4; i++)
            {
                items[i] = Box("Item", 30);
                items[i].Width = Length.Percent(50);
            }
            _root.AlignContent = Align.FlexStart;
            yield return Frame();
            Assert.AreEqual(200, items[1].RectTransform.offsetMin.x, 0.01f);
            Assert.AreEqual(30, Top(items[2]), 0.01f);
        }

        [UnityTest]
        public IEnumerator OneLayoutPerFrameAndNoneWhenIdle()
        {
            FlexElement text = Text("One"), box = Box("Box", 20.3f);
            yield return Frame();
            int before = FlexRoot.LayoutCount;
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(before, FlexRoot.LayoutCount);

            box.RectTransform.localScale = Vector3.one * 1.5f;
            box.RectTransform.localRotation = Quaternion.Euler(0, 0, 30);
            yield return Frame();
            Assert.AreEqual(before, FlexRoot.LayoutCount);

            Box("Added", 10);
            Text("Added");
            for (int i = 0; i < 4; i++) yield return null;
            Assert.AreEqual(before + 1, FlexRoot.LayoutCount);

            text.GetComponent<TMP_Text>().text = "One\nTwo";
            text.GetComponent<TMP_Text>().fontSize = 30;
            box.Height = 60;
            box.Margin = 5;
            _root.RowGap = 3;
            yield return Frame();
            Assert.AreEqual(before + 2, FlexRoot.LayoutCount);
        }

        [UnityTest]
        public IEnumerator TextTallerThanRootKeepsItsHeight()
        {
            _root.RectTransform.sizeDelta = new Vector2(400, 50);
            FlexElement text = Text("1\n2\n3\n4\n5\n6"), below = Box("Below", 20);
            yield return Frame();
            Assert.Greater(Height(text), 120);
            Assert.AreEqual(Height(text), Top(below), 0.01f);
            text.FlexShrink = 1;
            text.MinHeight = 0;
            yield return Frame();
            Assert.AreEqual(30, Height(text), 0.01f);
        }

        [UnityTest]
        public IEnumerator SpriteChangedAtRuntime()
        {
            FlexElement e = Add<FlexElement>("Image", _root.transform);
            var image = e.gameObject.AddComponent<Image>();
            image.sprite = Sprite.Create(new Texture2D(16, 16), new Rect(0, 0, 16, 16), Vector2.zero, 100);
            yield return Frame();
            Assert.AreEqual(16, Height(e), 0.01f);
            image.sprite = Sprite.Create(new Texture2D(16, 48), new Rect(0, 0, 16, 48), Vector2.zero, 100);
            yield return Frame();
            Assert.AreEqual(48, Height(e), 0.01f);
        }

        [UnityTest]
        public IEnumerator MaxHeightLimitsText()
        {
            FlexElement text = Text("1\n2\n3\n4\n5\n6"), below = Box("Below", 20);
            text.MaxHeight = 40;
            yield return Frame();
            Assert.AreEqual(40, Height(text), 0.01f);
            Assert.AreEqual(40, Top(below), 0.01f);
        }

        [UnityTest]
        public IEnumerator TextMarginIsCountedOnce()
        {
            FlexElement text = Text("One");
            yield return Frame();
            float plain = Height(text);
            text.GetComponent<TMP_Text>().margin = new Vector4(0, 10, 0, 20);
            text.MarkContentDirty();
            yield return Frame();
            Assert.AreEqual(plain + 30, Height(text), 1.01f);
        }

        [UnityTest]
        public IEnumerator CustomMeasureFollowsMarkContentDirty()
        {
            FlexElement e = Add<FlexElement>("Custom", _root.transform);
            var source = e.gameObject.AddComponent<CustomMeasure>();
            source.Size = new Vector2(10, 25);
            yield return Frame();
            Assert.AreEqual(25, Height(e), 0.01f);
            source.Size = new Vector2(10, 45);
            e.MarkContentDirty();
            yield return Frame();
            Assert.AreEqual(45, Height(e), 0.01f);
            Object.Destroy(source);
            yield return Frame();
            e.RefreshContent();
            yield return Frame();
            Assert.AreEqual(0, Height(e), 0.01f);
        }

        private sealed class CustomMeasure : MonoBehaviour, IFlexMeasure
        {
            public Vector2 Size;
            public Vector2 Measure(float maxWidth, float maxHeight) => Size;
        }

        private sealed class ResizeListener : MonoBehaviour
        {
            public System.Action Changed;
            private void OnRectTransformDimensionsChange() => Changed?.Invoke();
        }
    }
}
