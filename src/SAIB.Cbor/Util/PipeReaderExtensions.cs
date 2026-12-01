using System.Buffers;
using System.Threading;
using System.Threading.Tasks;

namespace System.IO.Pipelines
{
    /// <summary>Extension methods for <see cref="PipeReader"/>.</summary>
    public static class PipeReaderExtensions
    {
        /// <summary>Reads from a pipe reader until it is completed, and returns everything read.</summary>
        /// <param name="reader">The pipe reader to read from.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The data read from the pipe, which is not consumed.</returns>
        public static ValueTask<ReadOnlySequence<byte>> FullReadAsync(this PipeReader reader, CancellationToken token = default)
        {
            // Attempts to synchronously read data first
            if (reader.TryRead(out ReadResult result) && result.IsCompleted)
            {
                return new ValueTask<ReadOnlySequence<byte>>(result.Buffer);
            }

            reader.AdvanceTo(result.Buffer.Start);

            // Otherwise read asynchronously
            return FinishReadAsync();

            async ValueTask<ReadOnlySequence<byte>> FinishReadAsync()
            {
                while (true)
                {
                    result = await reader.ReadAsync(token);
                    if (result.IsCompleted)
                    {
                        return result.Buffer;
                    }

                    reader.AdvanceTo(result.Buffer.Start, result.Buffer.End);
                }
            }
        }
    }
}
