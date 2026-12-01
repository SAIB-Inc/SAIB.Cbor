using System;
using System.Buffers;

namespace SAIB.Cbor.Util
{
    /// <summary>Counts bytes written without retaining the encoded output.</summary>
    public sealed class CountingBufferWriter : IBufferWriter<byte>
    {
        private byte[] _buffer = Array.Empty<byte>();

        /// <summary>The number of bytes written since the last reset.</summary>
        public long WrittenCount { get; private set; }

        /// <summary>Resets the count while retaining the scratch buffer's capacity.</summary>
        public void Reset()
        {
            WrittenCount = 0;
        }

        /// <inheritdoc />
        public void Advance(int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            if (count > _buffer.Length)
                throw new InvalidOperationException("Cannot advance beyond the scratch buffer");
            WrittenCount = checked(WrittenCount + count);
        }

        /// <inheritdoc />
        public Memory<byte> GetMemory(int sizeHint = 0)
        {
            EnsureCapacity(sizeHint);
            return _buffer;
        }

        /// <inheritdoc />
        public Span<byte> GetSpan(int sizeHint = 0)
        {
            EnsureCapacity(sizeHint);
            return _buffer;
        }

        private void EnsureCapacity(int sizeHint)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);
            sizeHint = Math.Max(4096, sizeHint);
            if (sizeHint > _buffer.Length)
                _buffer = new byte[sizeHint];
        }
    }
}
