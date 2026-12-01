using System;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR null.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborNull : CborValue, IComparable<CborNull>, IEquatable<CborNull>
    {
        /// <inheritdoc />
        public override CborValueType Type { get { return CborValueType.Null; } }

        internal CborNull()
        {
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return "null";
        }

        /// <inheritdoc />
        public override int CompareTo(CborValue? other)
        {
            if (other == null)
            {
                return 1;
            }

            if (other is CborNull otherBoolean)
            {
                return CompareTo(otherBoolean);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborNull? other)
        {
            return other == null ? 1 : 0;
        }

        /// <inheritdoc />
        public bool Equals(CborNull? other)
        {
            return other != null;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj != null && (obj is CborNull);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return Type.GetHashCode();
        }
    }
}
