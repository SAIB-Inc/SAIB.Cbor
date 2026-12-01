using System;
using System.Diagnostics;
using System.Text;

namespace SAIB.Cbor.Util
{
    /// <summary>A string kept as its raw bytes.</summary>
    public struct RawString : IEquatable<RawString>, IComparable<RawString>
    {
        private readonly ReadOnlyMemory<byte> _buffer;
        /// <summary>The bytes of the string.</summary>
        public ReadOnlyMemory<byte> Buffer => _buffer;

        /// <summary>The empty string.</summary>
        public static readonly RawString Empty = new RawString(new ReadOnlyMemory<byte>());

        /// <summary>Creates a string from text.</summary>
        /// <param name="str">The text to convert.</param>
        /// <param name="encoding">The encoding used to get the bytes; the default is UTF-8.</param>
        public RawString(string str, Encoding? encoding = null)
        {
            _buffer = (encoding ?? Encoding.UTF8).GetBytes(str);
        }

        /// <summary>Creates a string from bytes.</summary>
        /// <param name="buffer">The bytes of the string.</param>
        public RawString(ReadOnlyMemory<byte> buffer)
        {
            _buffer = buffer;
        }

        /// <summary>Creates a string from a copy of bytes.</summary>
        /// <param name="buffer">The bytes of the string, which are copied.</param>
        public RawString(ReadOnlySpan<byte> buffer)
        {
            _buffer = new ReadOnlyMemory<byte>(buffer.ToArray());
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is RawString rawString))
            {
                return false;
            }
            return Equals(rawString);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            int hash = 17;
            foreach (byte b in _buffer.Span)
            {
                hash = 37 * hash + b.GetHashCode();
            }
            return hash;
        }

        /// <inheritdoc />
        public bool Equals(RawString other)
        {
            return _buffer.Span.SequenceEqual(other._buffer.Span);
        }

        /// <inheritdoc />
        public int CompareTo(RawString other)
        {
            return _buffer.Span.SequenceCompareTo(other._buffer.Span);
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return Encoding.UTF8.GetString(_buffer.Span);
        }

        /// <summary>Tells whether two strings hold the same bytes.</summary>
        /// <param name="left">The first string.</param>
        /// <param name="right">The second string.</param>
        /// <returns>True when the bytes are equal.</returns>
        public static bool operator ==(RawString left, RawString right) => left.Equals(right);

        /// <summary>Tells whether two strings hold different bytes.</summary>
        /// <param name="left">The first string.</param>
        /// <param name="right">The second string.</param>
        /// <returns>True when the bytes are different.</returns>
        public static bool operator !=(RawString left, RawString right) => !left.Equals(right);
    }
}
