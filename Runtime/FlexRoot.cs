using System;
using System.Collections.Generic;
using AOT;
using UnityEngine;
using UnityEngine.UI;

namespace UFlex
{
    [ExecuteAlways, AddComponentMenu("Layout/Flex Root")]
    public sealed unsafe class FlexRoot : FlexElement, ICanvasElement
    {
        [Tooltip("Takes the width from the content instead of the RectTransform.")]
        [SerializeField] private bool fitWidth;
        [Tooltip("Takes the height from the content instead of the RectTransform. Use it for the content of a ScrollRect.")]
        [SerializeField] private bool fitHeight;
        [Tooltip("Uses the behaviour of older Yoga versions instead of the CSS specification.")]
        [SerializeField] private bool classicErrata;

        private static readonly List<FlexRoot> Trees = new List<FlexRoot>();
        private static readonly MeasureCallback MeasureDelegate = OnMeasure;

        [NonSerialized] private IntPtr _tree;
        [NonSerialized] private int _treeId;
        [NonSerialized] private float _scale;
        [NonSerialized] private bool _errata, _late, _syncing;
        [NonSerialized] private DrivenTransformProperties _driven;
        [NonSerialized] private Vector2 _content;
        [NonSerialized] private int _nodeCount;
        [NonSerialized] private readonly List<FlexElement> _elements = new List<FlexElement>();
        [NonSerialized] private readonly List<FlexElement> _styles = new List<FlexElement>();
        [NonSerialized] private readonly List<FlexElement> _contents = new List<FlexElement>();
        [NonSerialized] private readonly List<FlexElement> _structure = new List<FlexElement>();
        [NonSerialized] private readonly List<FlexElement> _applyAgain = new List<FlexElement>();
        [NonSerialized] private int[] _ids = new int[16];
        [NonSerialized] private FlexStyle[] _styleBuffer = new FlexStyle[16];
        [NonSerialized] private FlexRect[] _rects = new FlexRect[16];

        internal static int LayoutCount { get; private set; }
        internal static int TreeCount => Trees.Count - Trees.FindAll(root => root is null).Count;
        internal float Scale => _scale;
        internal bool IsApplying { get; private set; }

        public bool FitWidth { get => fitWidth; set { fitWidth = value; Schedule(); } }
        public bool FitHeight { get => fitHeight; set { fitHeight = value; Schedule(); } }
        public bool ClassicErrata { get => classicErrata; set { classicErrata = value; Schedule(); } }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (sizeof(FlexStyle) != FlexNative.flx_style_size())
            {
                Debug.LogError("UFlex: the native library does not match the C# code.", this);
                return;
            }
            _treeId = Trees.IndexOf(null);
            if (_treeId < 0)
            {
                _treeId = Trees.Count;
                Trees.Add(this);
            }
            else Trees[_treeId] = this;
            _tree = FlexNative.flx_tree_create(_treeId, MeasureDelegate);
            _scale = -1;
            CreateNode(this);
            Attach(this, null);
        }

        internal override void Detach()
        {
            if (_tree == IntPtr.Zero) return;
            Release(false);
            _elements.Clear();
            _styles.Clear();
            _contents.Clear();
            _structure.Clear();
            _applyAgain.Clear();
            _nodeCount = 0;
            FlexNative.flx_tree_destroy(_tree);
            _tree = IntPtr.Zero;
            _driven = DrivenTransformProperties.None;
            Trees[_treeId] = null;
        }

        protected override void OnTransformParentChanged() => Schedule();

        protected override void OnRectTransformDimensionsChange()
        {
            if (!IsApplying) Schedule();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            Schedule();
        }

        internal void QueueStyle(FlexElement e)
        {
            e.StyleQueued = true;
            _styles.Add(e);
            Schedule();
        }

        internal void QueueContent(FlexElement e)
        {
            e.ContentQueued = true;
            _contents.Add(e);
            Schedule();
        }

        internal void QueueChildren(FlexElement e)
        {
            e.ChildrenQueued = true;
            _structure.Add(e);
            Schedule();
        }

        internal void QueueApply(FlexElement e)
        {
            e.ApplyQueued = true;
            _applyAgain.Add(e);
            Schedule();
        }

        private void Schedule()
        {
            if (_tree == IntPtr.Zero || _syncing) return;
            if (CanvasUpdateRegistry.IsRebuildingLayout())
            {
                if (!_late) Canvas.preWillRenderCanvases += ScheduleLate;
                _late = true;
            }
            else CanvasUpdateRegistry.TryRegisterCanvasElementForLayoutRebuild(this);
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        private void ScheduleLate()
        {
            Canvas.preWillRenderCanvases -= ScheduleLate;
            _late = false;
            if (this) Schedule();
        }

        public void LayoutNow()
        {
            if (_tree == IntPtr.Zero) return;
            LayoutCount++;
            _syncing = true;
            try
            {
                SyncStructure();
            }
            finally
            {
                _syncing = false;
            }
            SyncConfig();
            SyncStyles();
            SyncContents();
            Calculate();
        }

        void ICanvasElement.Rebuild(CanvasUpdate executing)
        {
            if (executing == CanvasUpdate.Layout) LayoutNow();
        }

        void ICanvasElement.LayoutComplete() { }
        void ICanvasElement.GraphicUpdateComplete() { }

        private void CreateNode(FlexElement e)
        {
            e.Node = FlexNative.flx_node_create(_tree);
            while (_elements.Count <= e.Node) _elements.Add(null);
            _elements[e.Node] = e;
            _nodeCount++;
        }

        internal void DestroyNode(FlexElement e)
        {
            FlexNative.flx_node_destroy(_tree, e.Node);
            _elements[e.Node] = null;
            _nodeCount--;
        }

        private void SyncStructure()
        {
            for (int i = 0; i < _structure.Count; i++)
            {
                FlexElement parent = _structure[i];
                if (parent.Root != this || !parent.ChildrenQueued) continue;
                parent.ChildrenQueued = false;

                List<FlexElement> children = parent.Children;
                children.Clear();
                Transform t = parent.transform;
                int count = t.childCount;
                for (int c = 0; c < count; c++)
                {
                    if (!t.GetChild(c).TryGetComponent(out FlexElement child) || !child.isActiveAndEnabled || child is FlexRoot) continue;
                    if (child.Root != this)
                    {
                        if (child.Root) child.Detach();
                        CreateNode(child);
                        child.Attach(this, parent);
                    }
                    child.Parent = parent;
                    children.Add(child);
                }

                EnsureIds(children.Count);
                for (int c = 0; c < children.Count; c++) _ids[c] = children[c].Node;
                fixed (int* ids = _ids) FlexNative.flx_node_set_children(_tree, parent.Node, ids, children.Count);

                parent.Measure = children.Count == 0 ? parent.FindMeasure() : null;
                if (children.Count != 0) continue;
                int node = parent.Node;
                FlexNative.flx_mark_dirty(_tree, &node, 1);
                FlexNative.flx_node_set_measured(_tree, node, parent.Measure != null ? 1 : 0, parent.Measure is TextMeasure ? 1 : 0);
                FlexNative.flx_mark_dirty(_tree, &node, 1);
            }
            _structure.Clear();
        }

        private void SyncConfig()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas && canvas.rootCanvas.renderMode != RenderMode.WorldSpace ? canvas.rootCanvas.scaleFactor : 0;
            if (_scale == scale && _errata == classicErrata) return;
            _scale = scale;
            _errata = classicErrata;
            FlexNative.flx_tree_config(_tree, scale, classicErrata ? 2147483646 : 0);
        }

        private void SyncStyles()
        {
            int count = 0;
            EnsureIds(_styles.Count);
            if (_styleBuffer.Length < _styles.Count) _styleBuffer = new FlexStyle[Mathf.NextPowerOfTwo(_styles.Count)];
            for (int i = 0; i < _styles.Count; i++)
            {
                FlexElement e = _styles[i];
                if (e.Root != this || !e.StyleQueued) continue;
                e.StyleQueued = false;
                _ids[count] = e.Node;
                _styleBuffer[count++] = e.StyleRef;
            }
            _styles.Clear();
            if (count == 0) return;
            fixed (int* ids = _ids)
            fixed (FlexStyle* styles = _styleBuffer)
                FlexNative.flx_set_styles(_tree, ids, styles, count);
        }

        private void SyncContents()
        {
            int count = 0;
            EnsureIds(_contents.Count);
            for (int i = 0; i < _contents.Count; i++)
            {
                FlexElement e = _contents[i];
                if (e.Root != this || !e.ContentQueued) continue;
                e.ContentQueued = false;
                _ids[count++] = e.Node;
            }
            _contents.Clear();
            if (count == 0) return;
            fixed (int* ids = _ids) FlexNative.flx_mark_dirty(_tree, ids, count);
        }

        private void Calculate()
        {
            if (_rects.Length < _nodeCount) _rects = new FlexRect[Mathf.NextPowerOfTwo(_nodeCount)];
            Rect own = RectTransform.rect;
            int count;
            fixed (FlexRect* rects = _rects)
                count = FlexNative.flx_calculate(_tree, Node, fitWidth ? float.NaN : own.width, fitHeight ? float.NaN : own.height,
                    (int)Direction.LTR, rects, _rects.Length);

            IsApplying = true;
            try
            {
                DriveOwnSize();
                for (int i = 0; i < count; i++)
                {
                    ref FlexRect r = ref _rects[i];
                    FlexElement e = _elements[r.node];
                    if (e == this) _content = new Vector2(r.width, r.height);
                    else e.Apply(r);
                }
                if (fitWidth && own.width != _content.x) RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _content.x);
                if (fitHeight && own.height != _content.y) RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _content.y);
                for (int i = 0; i < _applyAgain.Count; i++)
                    if (_applyAgain[i].Root == this) _applyAgain[i].ApplyAgain();
                _applyAgain.Clear();
            }
            finally
            {
                IsApplying = false;
            }
        }

        private void DriveOwnSize()
        {
            var driven = DrivenTransformProperties.None;
            if (fitWidth) driven |= DrivenTransformProperties.SizeDeltaX;
            if (fitHeight) driven |= DrivenTransformProperties.SizeDeltaY;
            if (driven == _driven) return;
            _driven = driven;
            Tracker.Clear();
            if (driven != DrivenTransformProperties.None) Tracker.Add(this, RectTransform, driven);
        }

        private void EnsureIds(int count)
        {
            if (_ids.Length < count) _ids = new int[Mathf.NextPowerOfTwo(count)];
        }

        [MonoPInvokeCallback(typeof(MeasureCallback))]
        private static void OnMeasure(int tree, int node, float width, int widthMode, float height, int heightMode, float* size)
        {
            try
            {
                const int undefined = 0, exactly = 1;
                Vector2 s = Trees[tree]._elements[node].Measure.Measure(
                    widthMode == undefined ? float.PositiveInfinity : width,
                    heightMode == undefined ? float.PositiveInfinity : height);
                size[0] = widthMode == exactly ? width : widthMode == undefined ? s.x : Mathf.Min(s.x, width);
                size[1] = heightMode == exactly ? height : s.y;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                size[0] = size[1] = 0;
            }
        }
    }
}
