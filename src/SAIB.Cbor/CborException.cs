using System;

namespace SAIB.Cbor
{
    /// <summary>The exception thrown when CBOR data cannot be read or written.</summary>
    public class CborException : Exception
    {
        /// <summary>The reader's byte offset, or -1 when no offset is known.</summary>
        public int Offset { get; }

        // The pipe reader must not retry an error that more input cannot fix.
        internal bool IsDefinitive { get; }

        /// <summary>Creates an exception with a message and no known offset.</summary>
        /// <param name="message">The error message.</param>
        public CborException(string message)
            : this(message, -1)
        {
        }

        /// <summary>Creates an exception with a message and the reader offset of the error.</summary>
        /// <param name="message">The error message.</param>
        /// <param name="offset">The byte offset of the error in the data.</param>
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
