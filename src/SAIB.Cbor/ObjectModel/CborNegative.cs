using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR negative integer.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborNegative : CborValue, IComparable<CborNegative>, IEquatable<CborNegative>
    {
        private const int MinPreCreatedValue = -100;
        private const int MaxPreCreatedValue = -1;

        private static readonly CborNegative[] _preCreatedValues
            = Enumerable
                .Range(MinPreCreatedValue, MaxPreCreatedValue - MinPreCreatedValue + 1)
                .Select(i => new CborNegative(i))
                .ToArray();

        private long _value;

        /// <inheritdoc />
        public override CborValueType Type => CborValueType.Negative;

        private CborNegative(long value)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value, 0);

            _value = value;
        }

        /// <inheritdoc />
        public override T Value<T>()
        {
            return Primitive<long, T>.Converter(_value);
        }

        /// <summary>Sets the value from a value of type T.</summary>
        /// <typeparam name="T">The type of the new value.</typeparam>
        /// <param name="value">The new value.</param>
        public void SetValue<T>(T value)
        {
            _value = Primitive<T, long>.Converter(value);
        }

        /// <summary>Converts a negative integer to a CBOR negative integer.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR negative integer for the value.</returns>
        public static implicit operator CborNegative(long value)
        {
            if (value >= MinPreCreatedValue && value <= MaxPreCreatedValue)
            {
                return _preCreatedValues[value - MinPreCreatedValue];
            }

            return new CborNegative(value);
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return _value.ToString(CultureInfo.InvariantCulture);
        }

        /// <inheritdoc />
        public override int CompareTo(CborValue? other)
        {
            if (other == null)
            {
                return 1;
            }

            if (other is CborNegative otherSigned)
            {
                return CompareTo(otherSigned);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborNegative? other)
        {
            if (other == null)
            {
                return 1;
            }

            return _value.CompareTo(other._value);
        }

        /// <inheritdoc />
        public bool Equals(CborNegative? other)
        {
            return other != null && _value == other._value;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborNegative value))
            {
                return false;
            }

            return _value == value._value;
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            int hash = 17;
            hash = 37 * hash + Type.GetHashCode();
            hash = 37 * hash + _value.GetHashCode();
            return hash;
        }
    }
}
