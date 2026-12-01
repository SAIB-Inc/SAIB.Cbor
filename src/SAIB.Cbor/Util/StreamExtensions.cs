using System.Buffers;
using System.Threading;
using System.Threading.Tasks;

namespace System.IO
{
    /// <summary>The result of reading a stream into a pooled buffer.</summary>
    public class AsyncReadResult
    {
        /// <summary>The pooled buffer holding the data read.</summary>
        public IMemoryOwner<byte>? MemoryOwner { get; set; }

        /// <summary>The number of bytes read into the buffer.</summary>
        public int DataRead { get; set; }
    }

    /// <summary>Extension methods for <see cref="Stream"/>.</summary>
    public static class StreamExtensions
    {
        /// <summary>Reads the rest of a stream into a pooled buffer.</summary>
        /// <param name="stream">The stream to read.</param>
        /// <param name="sizeHint">The initial buffer size used when the stream cannot seek.</param>
        /// <param name="cancellationToken">The token to cancel the read.</param>
        /// <returns>The buffer and the number of bytes read.</returns>
        public static async ValueTask<AsyncReadResult> ReadAndGivePreciseLengthAsync(this Stream stream, int sizeHint, CancellationToken cancellationToken = default)
        {
            AsyncReadResult result = new AsyncReadResult();

            if (stream.CanSeek)
            {
                int remainingLength = checked((int)Math.Max(0, stream.Length - stream.Position));
                IMemoryOwner<byte> memory = MemoryPool<byte>.Shared.Rent(remainingLength);
                try
                {
                    await stream.ReadExactlyAsync(memory.Memory.Slice(0, remainingLength), cancellationToken);
                    result.MemoryOwner = memory;
                    result.DataRead = remainingLength;
                    return result;
                }
                catch
                {
                    memory.Dispose();
                    throw;
                }
            }

            int totalSize = 0;
            int read;
            result.MemoryOwner = MemoryPool<byte>.Shared.Rent(sizeHint);

            while ((read = await stream.ReadAsync(result.MemoryOwner.Memory.Slice(totalSize), cancellationToken)) > 0)
            {
                if (totalSize + read == result.MemoryOwner.Memory.Length)
                {
                    using IMemoryOwner<byte> oldBuffer = result.MemoryOwner;
                    result.MemoryOwner = MemoryPool<byte>.Shared.Rent(oldBuffer.Memory.Length * 2);
                    oldBuffer.Memory.CopyTo(result.MemoryOwner.Memory);
                }

                totalSize += read;
            }

            result.DataRead = totalSize;
            return result;
        }

        /// <summary>Reads the rest of a stream into a pooled buffer, which can be longer than the data read.</summary>
        /// <param name="stream">The stream to read.</param>
        /// <param name="sizeHint">The initial buffer size used when the stream cannot seek.</param>
        /// <param name="cancellationToken">The token to cancel the read.</param>
        /// <returns>The pooled buffer holding the data.</returns>
        public static async ValueTask<IMemoryOwner<byte>> ReadAsync(this Stream stream, int sizeHint, CancellationToken cancellationToken = default)
        {
            IMemoryOwner<byte> buffer;

            if (stream.CanSeek)
            {
                int remainingLength = checked((int)Math.Max(0, stream.Length - stream.Position));
                buffer = MemoryPool<byte>.Shared.Rent(remainingLength);
                try
                {
                    await stream.ReadExactlyAsync(buffer.Memory.Slice(0, remainingLength), cancellationToken);
                    return buffer;
                }
                catch
                {
                    buffer.Dispose();
                    throw;
                }
            }

            int totalSize = 0;
            int read;
            buffer = MemoryPool<byte>.Shared.Rent(sizeHint);

            while ((read = await stream.ReadAsync(buffer.Memory.Slice(totalSize), cancellationToken)) > 0)
            {
                if (totalSize + read == buffer.Memory.Length)
                {
                    using IMemoryOwner<byte> oldBuffer = buffer;
                    buffer = MemoryPool<byte>.Shared.Rent(oldBuffer.Memory.Length * 2);
                    oldBuffer.Memory.CopyTo(buffer.Memory);
                }

                totalSize += read;
            }

            return buffer;
        }
    }
}
