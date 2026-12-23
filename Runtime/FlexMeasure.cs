using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UFlex
{
    public interface IFlexMeasure
    {
        Vector2 Measure(float maxWidth, float maxHeight);
    }

    internal sealed class TextMeasure : IFlexMeasure
    {
        private const float Slack = 0.01f;

        private readonly TMP_Text _text;
        private readonly FlexElement _owner;
        private bool _hasNatural, _hasWrapped;
        private Vector2 _natural;
        private float _wrappedFor, _wrappedHeight;

        public TextMeasure(TMP_Text text, FlexElement owner)
        {
            _text = text;
            _owner = owner;
        }

        public void Invalidate() => _hasNatural = _hasWrapped = false;

        public Vector2 Measure(float maxWidth, float maxHeight)
        {
            if (!_text) return Vector2.zero;
            Vector4 margin = _text.margin;
            float marginX = margin.x + margin.z, marginY = margin.y + margin.w;
            if (!_hasNatural)
            {
                _natural = _text.GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity) - IncludedMargin(margin);
                _natural.x += Slack;
                _hasNatural = true;
            }

            float available = maxWidth - marginX;
            TextWrappingModes mode = _text.textWrappingMode;
            bool wraps = mode == TextWrappingModes.Normal || mode == TextWrappingModes.PreserveWhitespace;
            if (!wraps || available >= _natural.x)
                return new Vector2(ToPixels(_natural.x + marginX), ToPixels(_natural.y + marginY));

            available = Mathf.Max(available, 0);
            if (!_hasWrapped || _wrappedFor != available)
            {
                _wrappedHeight = _text.GetPreferredValues(available, float.PositiveInfinity).y - IncludedMargin(margin).y;
                _wrappedFor = available;
                _hasWrapped = true;
            }
            return new Vector2(maxWidth, ToPixels(_wrappedHeight + marginY));
        }

        private static Vector2 IncludedMargin(Vector4 margin) =>
            new Vector2(Mathf.Max(margin.x, 0) + Mathf.Max(margin.z, 0), Mathf.Max(margin.y, 0) + Mathf.Max(margin.w, 0));

        private float ToPixels(float size)
        {
            float scale = _owner.Root.Scale;
            return scale > 0 ? Mathf.Ceil(size * scale - Slack) / scale : size;
        }
    }

    internal sealed class LayoutElementMeasure : IFlexMeasure
    {
        private readonly RectTransform _rect;

        public LayoutElementMeasure(RectTransform rect) => _rect = rect;

        public Vector2 Measure(float maxWidth, float maxHeight) =>
            new Vector2(LayoutUtility.GetPreferredWidth(_rect), LayoutUtility.GetPreferredHeight(_rect));
    }
}
