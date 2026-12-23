using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UFlex
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Layout/Flex Element")]
    public class FlexElement : UIBehaviour
    {
        [SerializeField] private FlexStyle style = FlexStyle.Default;

        [NonSerialized] internal FlexRoot Root;
        [NonSerialized] internal FlexElement Parent;
        [NonSerialized] internal int Node = -1;
        [NonSerialized] internal bool StyleQueued, ContentQueued, ChildrenQueued, ApplyQueued;
        [NonSerialized] internal IFlexMeasure Measure;
        [NonSerialized] internal readonly List<FlexElement> Children = new List<FlexElement>();

        [NonSerialized] private RectTransform _rect;
        [NonSerialized] private Graphic _graphic;
        [NonSerialized] private bool _hasLayout;
        [NonSerialized] private FlexRect _layout;
        private protected DrivenRectTransformTracker Tracker;

        static FlexElement()
        {
            RectTransform.reapplyDrivenProperties += rect =>
            {
                if (rect && rect.TryGetComponent(out FlexElement element)) element.QueueApply();
            };
        }

        public RectTransform RectTransform => _rect ? _rect : _rect = (RectTransform)transform;

        public FlexStyle Style
        {
            get => style;
            set
            {
                style = value;
                MarkStyleDirty();
            }
        }

        internal ref FlexStyle StyleRef => ref style;

        public Display Display { get => style.display; set { if (style.display != value) { style.display = value; MarkStyleDirty(); } } }
        public PositionType PositionType { get => style.positionType; set { if (style.positionType != value) { style.positionType = value; MarkStyleDirty(); } } }
        public Direction Direction { get => style.direction; set { if (style.direction != value) { style.direction = value; MarkStyleDirty(); } } }
        public FlexDirection FlexDirection { get => style.flexDirection; set { if (style.flexDirection != value) { style.flexDirection = value; MarkStyleDirty(); } } }
        public Wrap FlexWrap { get => style.flexWrap; set { if (style.flexWrap != value) { style.flexWrap = value; MarkStyleDirty(); } } }
        public Overflow Overflow { get => style.overflow; set { if (style.overflow != value) { style.overflow = value; MarkStyleDirty(); } } }
        public BoxSizing BoxSizing { get => style.boxSizing; set { if (style.boxSizing != value) { style.boxSizing = value; MarkStyleDirty(); } } }
        public Justify JustifyContent { get => style.justifyContent; set { if (style.justifyContent != value) { style.justifyContent = value; MarkStyleDirty(); } } }
        public Align AlignItems { get => style.alignItems; set { if (style.alignItems != value) { style.alignItems = value; MarkStyleDirty(); } } }
        public Align AlignSelf { get => style.alignSelf; set { if (style.alignSelf != value) { style.alignSelf = value; MarkStyleDirty(); } } }
        public Align AlignContent { get => style.alignContent; set { if (style.alignContent != value) { style.alignContent = value; MarkStyleDirty(); } } }
        public int Order { get => style.order; set { if (style.order != value) { style.order = value; MarkStyleDirty(); } } }
        public float FlexGrow { get => style.flexGrow; set { if (style.flexGrow != value) { style.flexGrow = value; MarkStyleDirty(); } } }
        public float FlexShrink { get => style.flexShrink; set { if (style.flexShrink != value) { style.flexShrink = value; MarkStyleDirty(); } } }
        public float AspectRatio { get => style.aspectRatio; set { if (style.aspectRatio != value) { style.aspectRatio = value; MarkStyleDirty(); } } }
        public Length FlexBasis { get => style.flexBasis; set { if (style.flexBasis != value) { style.flexBasis = value; MarkStyleDirty(); } } }
        public Length Width { get => style.width; set { if (style.width != value) { style.width = value; MarkStyleDirty(); } } }
        public Length Height { get => style.height; set { if (style.height != value) { style.height = value; MarkStyleDirty(); } } }
        public Length MinWidth { get => style.minWidth; set { if (style.minWidth != value) { style.minWidth = value; MarkStyleDirty(); } } }
        public Length MinHeight { get => style.minHeight; set { if (style.minHeight != value) { style.minHeight = value; MarkStyleDirty(); } } }
        public Length MaxWidth { get => style.maxWidth; set { if (style.maxWidth != value) { style.maxWidth = value; MarkStyleDirty(); } } }
        public Length MaxHeight { get => style.maxHeight; set { if (style.maxHeight != value) { style.maxHeight = value; MarkStyleDirty(); } } }
        public Edges Margin { get => style.margin; set { style.margin = value; MarkStyleDirty(); } }
        public Edges Padding { get => style.padding; set { style.padding = value; MarkStyleDirty(); } }
        public Edges Inset { get => style.inset; set { style.inset = value; MarkStyleDirty(); } }
        public BorderWidths Border { get => style.border; set { style.border = value; MarkStyleDirty(); } }
        public Length ColumnGap { get => style.columnGap; set { if (style.columnGap != value) { style.columnGap = value; MarkStyleDirty(); } } }
        public Length RowGap { get => style.rowGap; set { if (style.rowGap != value) { style.rowGap = value; MarkStyleDirty(); } } }

        public void MarkStyleDirty()
        {
            if (Root && !StyleQueued) Root.QueueStyle(this);
        }

        public void MarkContentDirty()
        {
            if (!Root || Root.IsApplying || Measure == null) return;
            (Measure as TextMeasure)?.Invalidate();
            if (!ContentQueued) Root.QueueContent(this);
        }

        public void RefreshContent()
        {
            if (!Root) return;
            ListenToGraphic(true);
            Measure = null;
            MarkChildrenDirty();
            MarkStyleDirty();
        }

        internal void MarkChildrenDirty()
        {
            if (Root && !ChildrenQueued) Root.QueueChildren(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            NotifyParent();
        }

        protected override void OnDisable()
        {
            Detach();
            Tracker.Clear();
            base.OnDisable();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            if (!isActiveAndEnabled) return;
            Detach();
            NotifyParent();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (_hasLayout && Root && !Root.IsApplying && !CanvasUpdateRegistry.IsRebuildingLayout() && RectTransform.rect.size != new Vector2(_layout.width, _layout.height))
                QueueApply();
        }

        private void QueueApply()
        {
            if (Root && _hasLayout && !ApplyQueued) Root.QueueApply(this);
        }

        protected override void OnDidApplyAnimationProperties()
        {
            base.OnDidApplyAnimationProperties();
            MarkStyleDirty();
        }

        protected virtual void OnTransformChildrenChanged() => MarkChildrenDirty();

        private void NotifyParent()
        {
            Transform parent = transform.parent;
            if (parent && parent.TryGetComponent(out FlexElement element)) element.MarkChildrenDirty();
        }

        internal virtual void Detach()
        {
            if (!Root) return;
            FlexElement parent = Parent;
            if (parent)
            {
                parent.Children.Remove(this);
                parent.MarkChildrenDirty();
            }
            Release(true);
        }

        internal void Attach(FlexRoot root, FlexElement parent)
        {
            Root = root;
            Parent = parent;
            root.QueueStyle(this);
            root.QueueChildren(this);
            ListenToGraphic(true);
        }

        private void ListenToGraphic(bool listen)
        {
            if (_graphic) _graphic.UnregisterDirtyLayoutCallback(MarkContentDirty);
            _graphic = null;
            if (listen && TryGetComponent(out _graphic)) _graphic.RegisterDirtyLayoutCallback(MarkContentDirty);
        }

        internal void Release(bool destroyNode)
        {
            for (int i = 0; i < Children.Count; i++) Children[i].Release(destroyNode);
            Children.Clear();
            ListenToGraphic(false);
            Tracker.Clear();
            if (destroyNode) Root.DestroyNode(this);
            Root = null;
            Parent = null;
            Node = -1;
            Measure = null;
            StyleQueued = ContentQueued = ChildrenQueued = ApplyQueued = _hasLayout = false;
        }

        internal IFlexMeasure FindMeasure()
        {
            if (TryGetComponent(out IFlexMeasure custom)) return custom;
            if (_graphic is TMP_Text text) return Measure as TextMeasure ?? new TextMeasure(text, this);
            if (TryGetComponent(out ILayoutElement _)) return Measure as LayoutElementMeasure ?? new LayoutElementMeasure(RectTransform);
            return null;
        }

        internal void Apply(in FlexRect r)
        {
            RectTransform rect = RectTransform;
            _layout = r;
            if (!_hasLayout)
            {
                _hasLayout = true;
                Tracker.Clear();
                Tracker.Add(this, rect, DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta);
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            }
            Vector2 pivot = rect.pivot;
            rect.sizeDelta = new Vector2(r.width, r.height);
            rect.anchoredPosition = new Vector2(r.x + pivot.x * r.width, -r.y - (1 - pivot.y) * r.height);
        }

        internal void ApplyAgain()
        {
            ApplyQueued = false;
            if (!_hasLayout) return;
            RectTransform.anchorMin = RectTransform.anchorMax = new Vector2(0, 1);
            Apply(_layout);
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            MarkStyleDirty();
        }

        protected override void Reset()
        {
            base.Reset();
            Style = FlexStyle.Default;
        }
#endif
    }
}
