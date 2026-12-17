using System;

namespace BlockEscape.Core
{
    /// <summary>
    /// A block or exit color. The core only compares ids; each id comes from a color
    /// asset on the Unity side, which also holds the display color.
    /// </summary>
    public readonly struct ColorId : IEquatable<ColorId>
    {
        public readonly string Value;

        public ColorId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Color id must not be empty.", nameof(value));
            Value = value;
        }

        public bool Equals(ColorId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is ColorId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public static bool operator ==(ColorId a, ColorId b) => a.Equals(b);
        public static bool operator !=(ColorId a, ColorId b) => !a.Equals(b);
        public override string ToString() => Value ?? "";
    }
}
