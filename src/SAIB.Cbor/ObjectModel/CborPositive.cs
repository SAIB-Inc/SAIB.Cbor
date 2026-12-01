using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR positive integer.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborPositive : CborValue, IComparable<CborPositive>, IEquatable<CborPositive>
    {
        private const int MinPreCreatedValue = 0;
        private const int MaxPreCreatedValue = 100;

        private static readonly CborPositive[] _preCreatedValues
            = Enumerable
                .Range(MinPreCreatedValue, MaxPreCreatedValue - MinPreCreatedValue + 1)
                .Select(i => new CborPositive((ulong)i))
                .ToArray();

        private ulong _value;

        /// <inheritdoc />
        public override CborValueType Type { get { return CborValueType.Positive; } }

        private CborPositive(ulong value)
        {
            _value = value;
        }

        /// <inheritdoc />
        public override T Value<T>()
        {
            return Primitive<ulong, T>.Converter(_value);
        }

        /// <summary>Sets the value from a value of type T.</summary>
        /// <typeparam name="T">The type of the new value.</typeparam>
        /// <param name="value">The new value.</param>
        public void SetValue<T>(T value)
        {
            _value = Primitive<T, ulong>.Converter(value);
        }

        /// <summary>Converts an unsigned integer to a CBOR positive integer.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR positive integer for the value.</returns>
        public static implicit operator CborPositive(ulong value)
        {
            if (value >= MinPreCreatedValue && value <= MaxPreCreatedValue)
            {
                return _preCreatedValues[value - MinPreCreatedValue];
            }

            return new CborPositive(value);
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

            if (other is CborPositive otherUnsigned)
            {
                return CompareTo(otherUnsigned);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborPositive? other)
        {
            if (other == null)
            {
                return 1;
            }

            return _value.CompareTo(other._value);
        }

        /// <inheritdoc />
        public bool Equals(CborPositive? other)
        {
            return other != null && _value == other._value;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborPositive value))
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
