using System;
using System.Buffers;

namespace SAIB.Cbor.Util
{
    /// <summary>Counts bytes written without retaining the encoded output.</summary>
    public sealed class CountingBufferWriter : IBufferWriter<byte>
    {
        private byte[] _buffer = Array.Empty<byte>();

        public long WrittenCount { get; private set; }

        /// <summary>Resets the count while retaining the scratch buffer's capacity.</summary>
        public void Reset()
        {
            WrittenCount = 0;
        }

        public void Advance(int count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (count > _buffer.Length)
                throw new InvalidOperationException("Cannot advance beyond the scratch buffer");
            WrittenCount = checked(WrittenCount + count);
        }

        public Memory<byte> GetMemory(int sizeHint = 0)
        {
            EnsureCapacity(sizeHint);
            return _buffer;
        }

        public Span<byte> GetSpan(int sizeHint = 0)
        {
            EnsureCapacity(sizeHint);
            return _buffer;
        }

        private void EnsureCapacity(int sizeHint)
        {
            if (sizeHint < 0)
                throw new ArgumentOutOfRangeException(nameof(sizeHint));
            sizeHint = Math.Max(4096, sizeHint);
            if (sizeHint > _buffer.Length)
                _buffer = new byte[sizeHint];
        }
    }
}
