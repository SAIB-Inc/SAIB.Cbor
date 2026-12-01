using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR single-precision number.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborSingle : CborValue, IComparable<CborSingle>, IEquatable<CborSingle>
    {
        private const int MinPreCreatedValue = -100;
        private const int MaxPreCreatedValue = 100;

        private static readonly CborSingle[] _preCreatedValues
            = Enumerable
                .Range(MinPreCreatedValue, MaxPreCreatedValue - MinPreCreatedValue + 1)
                .Select(i => new CborSingle(i))
                .ToArray();

        private float _value;

        /// <inheritdoc />
        public override CborValueType Type { get { return CborValueType.Single; } }

        private CborSingle(float value)
        {
            _value = value;
        }

        /// <inheritdoc />
        public override T Value<T>()
        {
            return Primitive<float, T>.Converter(_value);
        }

        /// <summary>Sets the value from a value of type T.</summary>
        /// <typeparam name="T">The type of the new value.</typeparam>
        /// <param name="value">The new value.</param>
        public void SetValue<T>(T value)
        {
            _value = Primitive<T, float>.Converter(value);
        }

        /// <summary>Converts a single-precision number to a CBOR single-precision number.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR single-precision number for the value.</returns>
        public static implicit operator CborSingle(float value)
        {
            int intValue = (int)value;
            if (intValue == value && intValue >= MinPreCreatedValue && intValue <= MaxPreCreatedValue)
            {
                return _preCreatedValues[intValue - MinPreCreatedValue];
            }

            return new CborSingle(value);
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

            if (other is CborSingle otherSingle)
            {
                return CompareTo(otherSingle);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborSingle? other)
        {
            if (other == null)
            {
                return 1;
            }

            return _value.CompareTo(other._value);
        }

        /// <inheritdoc />
        public bool Equals(CborSingle? other)
        {
            return other != null && _value.Equals(other._value);
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborSingle value))
            {
                return false;
            }

            return _value.Equals(value._value);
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
