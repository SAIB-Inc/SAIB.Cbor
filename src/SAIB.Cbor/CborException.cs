using System;

namespace SAIB.Cbor
{
    public class CborException : Exception
    {
        /// <summary>The reader's byte offset, or -1 when no offset is known.</summary>
        public int Offset { get; }

        public CborException(string message)
            : this(message, -1)
        {
        }

        public CborException(string message, int offset)
            : base(message)
        {
            Offset = offset;
        }
    }
}
