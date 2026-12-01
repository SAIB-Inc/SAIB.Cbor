using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR text string.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborString : CborValue, IComparable<CborString>, IEquatable<CborString>
    {
        private readonly static CborString _empty = new CborString(string.Empty);

        private string _value;

        /// <inheritdoc />
        public override CborValueType Type { get { return CborValueType.String; } }

        private CborString(string value)
        {
            _value = value ?? throw new ArgumentOutOfRangeException(nameof(value));
        }

        /// <inheritdoc />
        public override T Value<T>()
        {
            return Primitive<string, T>.Converter(_value);
        }

        /// <summary>Sets the value from a value of type T.</summary>
        /// <typeparam name="T">The type of the new value.</typeparam>
        /// <param name="value">The new value.</param>
        public void SetValue<T>(T value)
        {
            _value = Primitive<T, string>.Converter(value);
        }

        /// <summary>Converts a string to a CBOR text string.</summary>
        /// <param name="value">The text to convert.</param>
        /// <returns>The CBOR text string for the value.</returns>
        public static implicit operator CborString(string value)
        {
            if (value == string.Empty)
            {
                return _empty;
            }

            return new CborString(value);
        }

        /// <summary>Converts a character to a CBOR text string.</summary>
        /// <param name="value">The character to convert.</param>
        /// <returns>The new CBOR text string.</returns>
        public static implicit operator CborString(char value)
        {
            return new CborString(new string(value, 1));
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "\"{0}\"", _value);
        }

        /// <inheritdoc />
        public override int CompareTo(CborValue? other)
        {
            if (other == null)
            {
                return 1;
            }

            if (other is CborString otherString)
            {
                return CompareTo(otherString);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborString? other)
        {
            if (other == null)
            {
                return 1;
            }

            return CultureInfo.CurrentCulture.CompareInfo.Compare(_value, other._value, CompareOptions.None);
        }

        /// <inheritdoc />
        public bool Equals(CborString? other)
        {
            return other != null && _value == other._value;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborString value))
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
