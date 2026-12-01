using System;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR boolean.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborBoolean : CborValue, IComparable<CborBoolean>, IEquatable<CborBoolean>
    {
        private readonly static CborBoolean _false = new CborBoolean(false);
        private readonly static CborBoolean _true = new CborBoolean(true);

        private bool _value;

        /// <inheritdoc />
        public override CborValueType Type { get { return CborValueType.Boolean; } }

        private CborBoolean(bool value)
        {
            _value = value;
        }

        /// <inheritdoc />
        public override T Value<T>()
        {
            return Primitive<bool, T>.Converter(_value);
        }

        /// <summary>Sets the value from a value of type T.</summary>
        /// <typeparam name="T">The type of the new value.</typeparam>
        /// <param name="value">The new value.</param>
        public void SetValue<T>(T value)
        {
            _value = Primitive<T, bool>.Converter(value);
        }

        /// <summary>Converts a boolean to a CBOR boolean.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The shared CBOR boolean for the value.</returns>
        public static implicit operator CborBoolean(bool value)
        {
            return value ? _true : _false;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return _value ? "true" : "false";
        }

        /// <inheritdoc />
        public override int CompareTo(CborValue? other)
        {
            if (other == null)
            {
                return 1;
            }

            if (other is CborBoolean otherBoolean)
            {
                return CompareTo(otherBoolean);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborBoolean? other)
        {
            if (other == null)
            {
                return 1;
            }

            return (_value ? 1 : 0).CompareTo(other._value ? 1 : 0);
        }

        /// <inheritdoc />
        public bool Equals(CborBoolean? other)
        {
            return other != null && _value == other._value;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborBoolean value))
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
