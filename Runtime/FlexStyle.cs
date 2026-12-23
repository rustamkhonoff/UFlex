using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace UFlex
{
    public enum Display { Flex, None, Contents }
    public enum PositionType { Static, Relative, Absolute }
    public enum Direction { Inherit, LTR, RTL }
    public enum FlexDirection { Column, ColumnReverse, Row, RowReverse }
    public enum Wrap { NoWrap, Wrap, WrapReverse }
    public enum Overflow { Visible, Hidden, Scroll, Clip }
    public enum BoxSizing { BorderBox, ContentBox }
    public enum Justify { Auto, FlexStart, Center, FlexEnd, SpaceBetween, SpaceAround, SpaceEvenly, Stretch, Start, End }
    public enum Align { Auto, FlexStart, Center, FlexEnd, Stretch, Baseline, SpaceBetween, SpaceAround, SpaceEvenly, Start, End }
    public enum Unit { Undefined, Point, Percent, Auto, MaxContent, FitContent, Stretch }

    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct Length : IEquatable<Length>
    {
        public float value;
        public Unit unit;

        public Length(float value, Unit unit)
        {
            this.value = value;
            this.unit = unit;
        }

        public static Length Undefined => default;
        public static Length Auto => new Length(0, Unit.Auto);
        public static Length MaxContent => new Length(0, Unit.MaxContent);
        public static Length FitContent => new Length(0, Unit.FitContent);
        public static Length Stretch => new Length(0, Unit.Stretch);
        public static Length Point(float value) => new Length(value, Unit.Point);
        public static Length Percent(float value) => new Length(value, Unit.Percent);
        public static implicit operator Length(float points) => new Length(points, Unit.Point);

        public bool Equals(Length other) => value.Equals(other.value) && unit == other.unit;
        public override bool Equals(object obj) => obj is Length other && Equals(other);
        public override int GetHashCode() => value.GetHashCode() * 397 ^ (int)unit;
        public static bool operator ==(Length a, Length b) => a.Equals(b);
        public static bool operator !=(Length a, Length b) => !a.Equals(b);
    }

    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct Edges
    {
        public Length left, top, right, bottom;

        public Edges(Length all) => left = top = right = bottom = all;

        public Edges(Length horizontal, Length vertical)
        {
            left = right = horizontal;
            top = bottom = vertical;
        }

        public static implicit operator Edges(float points) => new Edges(points);
    }

    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct BorderWidths
    {
        public float left, top, right, bottom;
    }

    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct FlexStyle
    {
        public Display display;
        public PositionType positionType;
        public Direction direction;
        public FlexDirection flexDirection;
        public Wrap flexWrap;
        public Overflow overflow;
        public BoxSizing boxSizing;
        public Justify justifyContent;
        public Align alignItems;
        public Align alignSelf;
        public Align alignContent;
        public int order;
        [Min(0)] public float flexGrow;
        [Min(0)] public float flexShrink;
        [Tooltip("Width divided by height. 0 leaves it undefined.")]
        [Min(0)] public float aspectRatio;
        public Length flexBasis;
        public Length width, height, minWidth, minHeight, maxWidth, maxHeight;
        public Edges margin;
        public Edges padding;
        [Tooltip("Yoga's position: left, top, right and bottom offsets.")]
        public Edges inset;
        public BorderWidths border;
        public Length columnGap, rowGap;

        public static FlexStyle Default => new FlexStyle
        {
            positionType = PositionType.Relative,
            alignItems = Align.Stretch,
            flexBasis = Length.Auto,
            width = Length.Auto,
            height = Length.Auto,
        };
    }
}
