using System;

namespace SAIB.Cbor
{
    public class CborException : Exception
    {
        /// <summary>The reader's byte offset, or -1 when no offset is known.</summary>
        public int Offset { get; }

        // The pipe reader must not retry an error that more input cannot fix.
        internal bool IsDefinitive { get; }

        public CborException(string message)
            : this(message, -1)
        {
        }

        public CborException(string message, int offset)
            : this(message, offset, isDefinitive: false)
        {
        }

        internal CborException(string message, int offset, bool isDefinitive)
            : base(message)
        {
            Offset = offset;
            IsDefinitive = isDefinitive;
        }
    }
}
