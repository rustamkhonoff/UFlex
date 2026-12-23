using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UFlex.Tests
{
    public sealed class EditModeTests
    {
        private FlexRoot _root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var canvas = new GameObject("Canvas", typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _root = Add<FlexRoot>("Root", canvas.transform);
            _root.RectTransform.sizeDelta = new Vector2(400, 300);
            yield return null;
        }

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

        private FlexElement Text(string name, string content)
        {
            FlexElement element = Add<FlexElement>(name, _root.transform);
            var text = element.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 24;
            text.text = content;
            return element;
        }

        private static float Top(FlexElement e) => -e.RectTransform.offsetMax.y;
        private static float Height(FlexElement e) => e.RectTransform.rect.height;

        private static IEnumerator Frames()
        {
            for (int i = 0; i < 4; i++) yield return null;
        }

        private static void Edit(Object target, string path, System.Action<SerializedProperty> change)
        {
            Undo.IncrementCurrentGroup();
            var serialized = new SerializedObject(target);
            change(serialized.FindProperty(path));
            serialized.ApplyModifiedProperties();
        }

        [UnityTest]
        public IEnumerator LaysOutByItself()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            yield return Frames();
            Assert.AreEqual(new Vector2(400, 40), a.RectTransform.rect.size);
            Assert.AreEqual(40, Top(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator TextEditedInInspectorMovesNextItem()
        {
            FlexElement text = Text("Text", "One line");
            FlexElement below = Box("Below", 20);
            yield return Frames();
            float oneLine = Height(text);
            Assert.Greater(oneLine, 10);
            Assert.AreEqual(oneLine, Top(below), 0.01f);

            Edit(text.GetComponent<TMP_Text>(), "m_text", p => p.stringValue = "First\nSecond\nThird");
            yield return Frames();
            Assert.Greater(Height(text), oneLine * 2.5f);
            Assert.AreEqual(Height(text), Top(below), 0.01f);

            float threeLines = Height(text);
            Undo.PerformUndo();
            yield return Frames();
            Assert.AreEqual(oneLine, Height(text), 0.01f);
            Assert.AreEqual(oneLine, Top(below), 0.01f);
            Undo.PerformRedo();
            yield return Frames();
            Assert.AreEqual(threeLines, Height(text), 0.01f);
            Assert.AreEqual(threeLines, Top(below), 0.01f);
        }

        [UnityTest]
        public IEnumerator LongTextWrapsToWidth()
        {
            FlexElement text = Text("Text", "Short");
            yield return Frames();
            float oneLine = Height(text);
            Edit(text.GetComponent<TMP_Text>(), "m_text", p => p.stringValue = string.Concat(System.Linq.Enumerable.Repeat("several words ", 20)));
            yield return Frames();
            float wide = Height(text);
            Assert.Greater(wide, oneLine * 2);
            _root.RectTransform.sizeDelta = new Vector2(200, 300);
            yield return Frames();
            Assert.Greater(Height(text), wide * 1.5f);
        }

        [UnityTest]
        public IEnumerator FontSizeEditedInInspector()
        {
            FlexElement text = Text("Text", "Text");
            yield return Frames();
            float before = Height(text);
            Edit(text.GetComponent<TMP_Text>(), "m_fontSize", p => p.floatValue = 48);
            Edit(text.GetComponent<TMP_Text>(), "m_fontSizeBase", p => p.floatValue = 48);
            yield return Frames();
            Assert.AreEqual(before * 2, Height(text), 1.5f);
        }

        [UnityTest]
        public IEnumerator StyleEditedInInspectorAndUndone()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            yield return Frames();
            Edit(a, "style.height.value", p => p.floatValue = 90);
            yield return Frames();
            Assert.AreEqual(90, Height(a), 0.01f);
            Assert.AreEqual(90, Top(b), 0.01f);
            Undo.PerformUndo();
            yield return Frames();
            Assert.AreEqual(40, Height(a), 0.01f);
            Assert.AreEqual(40, Top(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator FitHeightFollowsTextAndUndo()
        {
            FlexElement text = Text("Text", "One");
            Edit(_root, "fitHeight", p => p.boolValue = true);
            yield return Frames();
            float one = Height(text);
            Assert.AreEqual(one, Height(_root), 0.01f);
            Edit(text.GetComponent<TMP_Text>(), "m_text", p => p.stringValue = "One\nTwo");
            yield return Frames();
            Assert.Greater(Height(_root), one * 1.5f);
            Undo.PerformUndo();
            yield return Frames();
            Assert.AreEqual(one, Height(_root), 0.01f);
        }

        [UnityTest]
        public IEnumerator HierarchyEditsWithUndo()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50), c = Box("C", 60);
            yield return Frames();
            Undo.DestroyObjectImmediate(a.gameObject);
            yield return Frames();
            Assert.AreEqual(0, Top(b), 0.01f);
            Undo.PerformUndo();
            yield return Frames();
            Assert.AreEqual(40, Top(b), 0.01f);

            c.transform.SetAsFirstSibling();
            yield return Frames();
            Assert.AreEqual(0, Top(c), 0.01f);
            Assert.AreEqual(100, Top(b), 0.01f);

            GameObject copy = Object.Instantiate(c.gameObject, _root.transform);
            yield return Frames();
            Assert.AreEqual(150, Top(copy.GetComponent<FlexElement>()), 0.01f);

            FlexElement inner = Add<FlexElement>("Inner", _root.transform);
            Undo.SetTransformParent(b.transform, inner.transform, "Move");
            yield return Frames();
            Assert.AreEqual(50, Height(inner), 0.01f);
            Assert.AreEqual(0, Top(b), 0.01f);
            Undo.PerformUndo();
            yield return Frames();
            Assert.AreEqual(0, Height(inner), 0.01f);
            Assert.AreSame(_root.transform, b.transform.parent);
            Assert.AreEqual(50, Height(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator DisabledItemLeavesLayout()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            yield return Frames();
            a.gameObject.SetActive(false);
            yield return Frames();
            Assert.AreEqual(0, Top(b), 0.01f);
            a.gameObject.SetActive(true);
            yield return Frames();
            Assert.AreEqual(40, Top(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator TextAddedAndRemovedLater()
        {
            FlexElement e = Add<FlexElement>("Late", _root.transform);
            FlexElement below = Box("Below", 20);
            yield return Frames();
            Assert.AreEqual(0, Height(e), 0.01f);
            var text = Undo.AddComponent<TextMeshProUGUI>(e.gameObject);
            yield return Frames();
            Edit(text, "m_text", p => p.stringValue = "Text");
            yield return Frames();
            Assert.Greater(Height(e), 10);
            Assert.AreEqual(Height(e), Top(below), 0.01f);
            Undo.DestroyObjectImmediate(text);
            yield return Frames();
            Assert.AreEqual(0, Height(e), 0.01f);
        }

        [UnityTest]
        public IEnumerator LayoutElementEditedInInspector()
        {
            FlexElement e = Add<FlexElement>("Leaf", _root.transform);
            var layout = e.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 30;
            yield return Frames();
            Assert.AreEqual(30, Height(e), 0.01f);
            Edit(layout, "m_PreferredHeight", p => p.floatValue = 70);
            yield return Frames();
            Assert.AreEqual(70, Height(e), 0.01f);
        }

        [UnityTest]
        public IEnumerator ForeignSizeChangeIsReverted()
        {
            FlexElement a = Box("A", 40);
            yield return Frames();
            a.RectTransform.sizeDelta = new Vector2(10, 10);
            yield return Frames();
            Assert.AreEqual(new Vector2(400, 40), a.RectTransform.rect.size);
        }

        [UnityTest]
        public IEnumerator SceneReload()
        {
            FlexElement text = Text("Text", "One\nTwo");
            Box("Below", 20);
            yield return Frames();
            float height = Height(text);
            const string path = "Assets/UFlexSceneReloadTest.unity";
            try
            {
                Assert.IsTrue(EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path));
                yield return Frames();
                Assert.AreEqual(height, Height(text), 0.01f);
                EditorSceneManager.OpenScene(path);
                yield return Frames();
                var below = GameObject.Find("Below").GetComponent<FlexElement>();
                Assert.AreEqual(height, Top(below), 0.01f);
                Assert.AreEqual(20, Height(below), 0.01f);
                Assert.IsFalse(EditorSceneManager.GetActiveScene().isDirty);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [UnityTest]
        public IEnumerator DomainReload()
        {
            Text("Text", "One");
            Box("Below", 20);
            yield return Frames();
            EditorUtility.RequestScriptReload();
            yield return new WaitForDomainReload();
            var text = GameObject.Find("Text").GetComponent<FlexElement>();
            var below = GameObject.Find("Below").GetComponent<FlexElement>();
            Edit(text.GetComponent<TMP_Text>(), "m_text", p => p.stringValue = "One\nTwo\nThree");
            yield return Frames();
            Assert.Greater(Height(text), 60);
            Assert.AreEqual(Height(text), Top(below), 0.01f);
        }

        [UnityTest]
        public IEnumerator PrefabInstanceFollowsText()
        {
            FlexElement text = Text("Text", "One");
            FlexElement below = Box("Below", 20);
            const string path = "Assets/UFlexPrefabTest.prefab";
            try
            {
                PrefabUtility.SaveAsPrefabAssetAndConnect(_root.gameObject, path, InteractionMode.AutomatedAction);
                yield return Frames();
                float one = Height(text);
                Edit(text.GetComponent<TMP_Text>(), "m_text", p => p.stringValue = "One\nTwo");
                yield return Frames();
                Assert.Greater(Height(text), one * 1.5f);
                PrefabUtility.RevertPrefabInstance(_root.gameObject, InteractionMode.AutomatedAction);
                yield return Frames();
                Assert.AreEqual(one, Height(text), 0.01f);
                Assert.AreEqual(one, Top(below), 0.01f);
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        [UnityTest]
        public IEnumerator NothingRunsWhenNothingChanges()
        {
            Text("Text", "One\nTwo");
            Box("Box", 20.3f);
            _root.FitHeight = true;
            yield return Frames();
            int before = FlexRoot.LayoutCount;
            int rendered = 0;
            Canvas.WillRenderCanvases count = () => rendered++;
            Canvas.willRenderCanvases += count;
            for (int i = 0; i < 60; i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
            Canvas.willRenderCanvases -= count;
            Assert.Greater(rendered, 30);
            Assert.AreEqual(before, FlexRoot.LayoutCount);
        }

        [UnityTest]
        public IEnumerator SeveralSelectedElementsEditedAtOnce()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50), c = Box("C", 60);
            yield return Frames();
            var serialized = new SerializedObject(new Object[] { a, b });
            serialized.FindProperty("style.height.value").floatValue = 70;
            serialized.ApplyModifiedProperties();
            yield return Frames();
            Assert.AreEqual(70, Height(a), 0.01f);
            Assert.AreEqual(70, Height(b), 0.01f);
            Assert.AreEqual(140, Top(c), 0.01f);
        }

        [UnityTest]
        public IEnumerator RootFieldsEditedAndUndone()
        {
            FlexElement a = Box("A", 40);
            a.Width = 120;
            yield return Frames();
            Edit(_root, "fitWidth", p => p.boolValue = true);
            yield return Frames();
            Assert.AreEqual(120, _root.RectTransform.rect.width, 0.01f);
            Undo.PerformUndo();
            yield return Frames();
            Assert.AreEqual(400, _root.RectTransform.rect.width, 0.01f);
            Edit(_root, "style.rowGap", p =>
            {
                p.FindPropertyRelative("value").floatValue = 15;
                p.FindPropertyRelative("unit").intValue = (int)Unit.Point;
            });
            FlexElement b = Box("B", 50);
            yield return Frames();
            Assert.AreEqual(55, Top(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator FontAndMarginEditedInInspector()
        {
            FlexElement text = Text("Text", "Text");
            yield return Frames();
            float before = Height(text);
            Edit(text.GetComponent<TMP_Text>(), "m_margin", p => p.vector4Value = new Vector4(0, 10, 0, 20));
            yield return Frames();
            Assert.AreEqual(before + 30, Height(text), 1.01f);

            var label = text.GetComponent<TMP_Text>();
            TMP_FontAsset font = Object.Instantiate(label.font);
            try
            {
                var face = font.faceInfo;
                face.lineHeight *= 2;
                face.ascentLine *= 2;
                font.faceInfo = face;
                float withMargin = Height(text);
                Edit(label, "m_fontAsset", p => p.objectReferenceValue = font);
                yield return Frames();
                Assert.Greater(Height(text), withMargin + 5);
            }
            finally
            {
                Undo.PerformUndo();
                font.atlasTextures = null;
                font.material = null;
                Object.DestroyImmediate(font);
            }
        }

        [UnityTest]
        public IEnumerator SpriteEditedInInspector()
        {
            FlexElement e = Add<FlexElement>("Image", _root.transform);
            var image = e.gameObject.AddComponent<Image>();
            yield return Frames();
            Assert.AreEqual(0, Height(e), 0.01f);
            Sprite sprite = Sprite.Create(new Texture2D(32, 48), new Rect(0, 0, 32, 48), Vector2.zero, 100);
            Edit(image, "m_Sprite", p => p.objectReferenceValue = sprite);
            yield return Frames();
            Assert.AreEqual(48, Height(e), 0.01f);
        }

        [UnityTest]
        public IEnumerator FlexElementAddedToExistingObject()
        {
            var plain = new GameObject("Plain", typeof(RectTransform));
            plain.transform.SetParent(_root.transform, false);
            FlexElement below = Box("Below", 20);
            yield return Frames();
            Assert.AreEqual(0, Top(below), 0.01f);
            var added = Undo.AddComponent<FlexElement>(plain);
            Edit(added, "style.height", p =>
            {
                p.FindPropertyRelative("value").floatValue = 35;
                p.FindPropertyRelative("unit").intValue = (int)Unit.Point;
            });
            yield return Frames();
            Assert.AreEqual(35, Top(below), 0.01f);
            Undo.DestroyObjectImmediate(added);
            yield return Frames();
            Assert.AreEqual(0, Top(below), 0.01f);
        }

        [UnityTest]
        public IEnumerator PrefabAssetEditReachesInstance()
        {
            FlexElement text = Text("Text", "One");
            FlexElement below = Box("Below", 20);
            const string path = "Assets/UFlexPrefabAssetTest.prefab";
            try
            {
                PrefabUtility.SaveAsPrefabAssetAndConnect(_root.gameObject, path, InteractionMode.AutomatedAction);
                yield return Frames();
                float one = Height(text);
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                contents.GetComponentInChildren<TMP_Text>().text = "One\nTwo\nThree";
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
                yield return Frames();
                Assert.Greater(Height(text), one * 2.5f);
                Assert.AreEqual(Height(text), Top(below), 0.01f);
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        [UnityTest]
        public IEnumerator DrivenPropertiesAreReapplied()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            yield return Frames();
            b.RectTransform.anchorMin = Vector2.zero;
            b.RectTransform.anchoredPosition = new Vector2(77, 77);
            b.RectTransform.ForceUpdateRectTransforms();
            Edit(b.RectTransform, "m_AnchoredPosition", p => p.vector2Value = new Vector2(5, 5));
            yield return Frames();
            Assert.AreEqual(new Vector2(0, 1), b.RectTransform.anchorMin);
            Assert.AreEqual(40, Top(b), 0.01f);
            Assert.AreEqual(new Vector2(400, 50), b.RectTransform.rect.size);
        }

        [UnityTest]
        public IEnumerator ChangeRequestedDuringLayoutIsNotLost()
        {
            FlexElement a = Box("A", 40), b = Box("B", 50);
            var measure = b.gameObject.AddComponent<TextMeshProUGUI>();
            yield return Frames();
            Canvas.WillRenderCanvases late = null;
            late = () =>
            {
                Canvas.willRenderCanvases -= late;
                b.Height = 80;
                measure.text = "Late";
            };
            Canvas.willRenderCanvases += late;
            Edit(a, "style.height.value", p => p.floatValue = 45);
            yield return Frames();
            Assert.AreEqual(45, Top(b), 0.01f);
            Assert.AreEqual(80, Height(b), 0.01f);
        }

        [UnityTest]
        public IEnumerator RemovedRootsReleaseTheirTrees()
        {
            yield return Frames();
            int before = FlexRoot.TreeCount;
            for (int i = 0; i < 20; i++)
            {
                FlexRoot root = Add<FlexRoot>("Extra", _root.transform.parent);
                Add<FlexElement>("Child", root.transform);
                root.LayoutNow();
                Assert.AreEqual(before + 1, FlexRoot.TreeCount);
                Object.DestroyImmediate(root.gameObject);
                Assert.AreEqual(before, FlexRoot.TreeCount);
            }
        }
    }
}
