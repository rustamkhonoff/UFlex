using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UFlex.Editor
{
    internal static class CreateMenu
    {
        private const string Menu = "GameObject/UFlex/";

        [MenuItem(Menu + "Flex Root", false, 10)]
        private static void Root(MenuCommand command) => Finish(CreateRoot(command));

        [MenuItem(Menu + "Flex Element", false, 11)]
        private static void Element(MenuCommand command) =>
            Finish(Create<FlexElement>("Flex Element", ParentFor(command)));

        [MenuItem(Menu + "Flex Text (TMP)", false, 12)]
        private static void Text(MenuCommand command) =>
            Finish(CreateText("Flex Text", ParentFor(command), "New text"));

        [MenuItem(Menu + "Example Card", false, 30)]
        private static void Example(MenuCommand command)
        {
            FlexRoot root = CreateRoot(command);
            root.name = "Example Card";
            root.RectTransform.sizeDelta = new Vector2(420, 100);
            root.FitHeight = true;
            root.FlexDirection = FlexDirection.Row;
            root.AlignItems = Align.FlexStart;
            root.ColumnGap = 16;
            root.Padding = 16;
            root.gameObject.AddComponent<Image>().color = new Color(0.13f, 0.15f, 0.19f);

            FlexElement icon = Create<FlexElement>("Icon", root.transform);
            icon.Width = icon.Height = 64;
            icon.gameObject.AddComponent<Image>().color = new Color(0.36f, 0.62f, 1f);

            FlexElement column = Create<FlexElement>("Column", root.transform);
            column.FlexGrow = column.FlexShrink = 1;
            column.RowGap = 8;
            CreateText("Title", column.transform, "UFlex").GetComponent<TMP_Text>().fontSize = 28;
            CreateText("Body", column.transform, "Edit this text in the Inspector. The card grows with it.")
                .GetComponent<TMP_Text>().fontSize = 20;
            Finish(root);
        }

        private static FlexRoot CreateRoot(MenuCommand command)
        {
            Transform parent = ParentFor(command);
            FlexRoot root = Create<FlexRoot>("Flex Root", parent);
            root.RectTransform.sizeDelta = new Vector2(400, 300);
            return root;
        }

        private static FlexElement CreateText(string name, Transform parent, string content)
        {
            FlexElement element = Create<FlexElement>(name, parent);
            var text = element.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 24;
            text.text = content;
            return element;
        }

        private static T Create<T>(string name, Transform parent) where T : FlexElement
        {
            var gameObject = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            gameObject.transform.SetParent(parent, false);
            return gameObject.AddComponent<T>();
        }

        private static void Finish(FlexElement element)
        {
            GameObject gameObject = element.gameObject;
            GameObjectUtility.EnsureUniqueNameForSibling(gameObject);
            Undo.RegisterCreatedObjectUndo(gameObject, "Create " + gameObject.name);
            Selection.activeGameObject = gameObject;
        }

        private static Transform ParentFor(MenuCommand command)
        {
            var context = command.context as GameObject;
            if (context && context.GetComponentInParent<Canvas>(true)) return context.transform;

            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) return context ? context.transform : stage.prefabContentsRoot.transform;

            foreach (Canvas existing in StageUtility.GetCurrentStageHandle().FindComponentsOfType<Canvas>())
                if (existing.isRootCanvas && existing.gameObject.activeInHierarchy) return existing.transform;

            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            {
                layer = LayerMask.NameToLayer("UI")
            };
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            if (context) canvas.transform.SetParent(context.transform, false);
            Undo.RegisterCreatedObjectUndo(canvas, "Create Canvas");
            if (!Object.FindAnyObjectByType<EventSystem>())
                Undo.RegisterCreatedObjectUndo(new GameObject("EventSystem", typeof(EventSystem)), "Create EventSystem");
            return canvas.transform;
        }
    }
}
