using System;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR byte string.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborByteString : CborValue, IComparable<CborByteString>, IEquatable<CborByteString>
    {
        private ReadOnlyMemory<byte> _value;

        /// <inheritdoc />
        public override CborValueType Type => CborValueType.ByteString;

        /// <summary>Creates a byte string holding the given bytes.</summary>
        /// <param name="value">The bytes of the byte string.</param>
        public CborByteString(ReadOnlyMemory<byte> value)
        {
            _value = value;
        }

        /// <inheritdoc />
        public override T Value<T>()
        {
            if (typeof(T) == typeof(ReadOnlyMemory<byte>))
            {
                return (T)(object)_value;
            }

            return base.Value<T>();
        }

        /// <summary>Converts bytes to a CBOR byte string.</summary>
        /// <param name="value">The bytes to convert.</param>
        /// <returns>The new CBOR byte string.</returns>
        public static implicit operator CborByteString(ReadOnlyMemory<byte> value)
        {
            return new CborByteString(value);
        }

        /// <inheritdoc />
        public override int CompareTo(CborValue? other)
        {
            if (other == null)
            {
                return 1;
            }

            if (other is CborByteString otherByteString)
            {
                return CompareTo(otherByteString);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborByteString? other)
        {
            if (other == null)
            {
                return 1;
            }

            return _value.Span.SequenceCompareTo(other._value.Span);
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborByteString value))
            {
                return false;
            }

            return Equals(value);
        }

        /// <inheritdoc />
        public bool Equals(CborByteString? other)
        {
            ArgumentNullException.ThrowIfNull(other);
            return _value.Span.SequenceEqual(other._value.Span);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return $"h'{Convert.ToHexString(_value.Span)}'";
        }
    }
}
