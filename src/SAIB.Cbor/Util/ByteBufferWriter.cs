using System;
using System.Buffers;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SAIB.Cbor.Util
{
    /// <summary>A buffer writer over a pooled array that grows as needed; dispose it to return the array to the pool.</summary>
    public class ByteBufferWriter : IBufferWriter<byte>, IDisposable
    {
        private readonly byte[] _emptyBuffer = Array.Empty<byte>();

        private byte[] _buffer;
        private int _size;

        private const int DefaultInitialBufferSize = 256;

        /// <summary>The size of the current buffer, in bytes.</summary>
        public int Capacity => _buffer.Length;
        /// <summary>The number of bytes that can still be written without growing the buffer.</summary>
        public int FreeCapacity => _buffer.Length - _size;
        /// <summary>The bytes written so far.</summary>
        public ReadOnlySpan<byte> WrittenSpan => _buffer.AsSpan(0, _size);

        /// <summary>Creates an empty writer; the buffer is rented on the first write.</summary>
        public ByteBufferWriter()
        {
            _buffer = _emptyBuffer;
            _size = 0;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            GC.SuppressFinalize(this);
            if (!ReferenceEquals(_buffer, _emptyBuffer))
            {
                ArrayPool<byte>.Shared.Return(_buffer);
            }

            _size = 0;
        }

        /// <inheritdoc />
        public void Advance(int count)
        {
            if (count < 0)
                throw new ArgumentException("The count must not be negative.", nameof(count));

            if (_size > _buffer.Length - count)
                throw new InvalidOperationException();

            _size += count;
        }

        /// <inheritdoc />
        public Memory<byte> GetMemory(int sizeHint = 0)
        {
            CheckAndResizeBuffer(sizeHint);
            Debug.Assert(_buffer.Length > _size);
            return _buffer.AsMemory(_size);
        }

        /// <inheritdoc />
        public Span<byte> GetSpan(int sizeHint = 0)
        {
            CheckAndResizeBuffer(sizeHint);
            Debug.Assert(_buffer.Length > _size);
            return _buffer.AsSpan(_size);
        }

        private void CheckAndResizeBuffer(int sizeHint)
        {
            if (sizeHint < 0)
                throw new ArgumentException("The size hint must not be negative.", nameof(sizeHint));

            if (sizeHint == 0)
            {
                sizeHint = 1;
            }

            if (sizeHint > FreeCapacity)
            {
                int growBy = Math.Max(sizeHint, _buffer.Length);

                if (_buffer.Length == 0)
                {
                    growBy = Math.Max(growBy, DefaultInitialBufferSize);
                }

                int newSize = checked(_buffer.Length + growBy);

                byte[] backup = _buffer;
                _buffer = ArrayPool<byte>.Shared.Rent(newSize);

                if (!ReferenceEquals(backup, _emptyBuffer))
                {
                    backup.AsSpan().CopyTo(_buffer);
                    ArrayPool<byte>.Shared.Return(backup);
                }
            }

            Debug.Assert(FreeCapacity > 0 && FreeCapacity >= sizeHint);
        }

        /// <summary>Writes the bytes written so far to a stream.</summary>
        /// <param name="stream">The stream to write to.</param>
        /// <param name="token">The token to cancel the write.</param>
        /// <returns>A task that completes when the bytes have been written.</returns>
        public Task CopyToAsync(Stream stream, CancellationToken token = default)
        {
            return stream.WriteAsync(_buffer, 0, _size, token);
        }
    }
}
