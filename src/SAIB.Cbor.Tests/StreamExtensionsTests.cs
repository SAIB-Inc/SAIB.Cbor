using System;
using System.Buffers;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace SAIB.Cbor.Tests
{
    public class StreamExtensionsTests
    {
        private static readonly int[] ZeroAndKilobyte = { 0, 1024 };

        public class NoSeekStream : Stream
        {
            private ReadOnlyMemory<byte> _memory;

            public NoSeekStream(ReadOnlyMemory<byte> memory)
            {
                _memory = memory;
            }

            public override bool CanSeek => false;
            public override bool CanRead => true;

            public override int Read(byte[] buffer, int offset, int count)
            {
                Span<byte> bufferSpan = buffer.AsSpan().Slice(offset);
                int length = Math.Min(count, _memory.Length);
                _memory.Span.Slice(0, length).CopyTo(bufferSpan);
                _memory = _memory.Slice(length);
                return length;
            }

            public override bool CanWrite => throw new NotImplementedException();
            public override long Length => throw new NotImplementedException();
            public override long Position { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
            public override void Flush() => throw new NotImplementedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotImplementedException();
            public override void SetLength(long value) => throw new NotImplementedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotImplementedException();
        }

        private sealed class ShortReadMemoryStream : MemoryStream
        {
            public ShortReadMemoryStream(byte[] buffer) : base(buffer)
            {
            }

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                return base.ReadAsync(buffer.Slice(0, Math.Min(3, buffer.Length)), cancellationToken);
            }
        }

        private sealed class PrematureEofMemoryStream : MemoryStream
        {
            public PrematureEofMemoryStream(byte[] buffer) : base(buffer)
            {
            }

            public override long Length => base.Length + 1;
        }

        private sealed class CancelAfterFirstReadMemoryStream : MemoryStream
        {
            private readonly CancellationTokenSource _cancellation;

            public CancelAfterFirstReadMemoryStream(byte[] buffer, CancellationTokenSource cancellation) : base(buffer)
            {
                _cancellation = cancellation;
            }

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                ValueTask<int> result = base.ReadAsync(buffer.Slice(0, Math.Min(1, buffer.Length)), cancellationToken);
                _cancellation.Cancel();
                return result;
            }
        }

        private sealed class ThrowingMemoryStream : MemoryStream
        {
            private readonly IOException _exception;
            private readonly int _successfulReadsBeforeThrow;
            private int _readCount;

            public ThrowingMemoryStream(byte[] buffer, IOException exception, bool throwAfterPartialRead) : base(buffer)
            {
                _exception = exception;
                _successfulReadsBeforeThrow = throwAfterPartialRead ? 1 : 0;
            }

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                if (_readCount++ >= _successfulReadsBeforeThrow)
                {
                    return ValueTask.FromException<int>(_exception);
                }

                return base.ReadAsync(buffer.Slice(0, Math.Min(1, buffer.Length)), cancellationToken);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        [InlineData(33)]
        [InlineData(40)]
        public async Task ReadAsyncSeekableStreamReadsAllRemainingBytesAsync(int initialPosition)
        {
            byte[] bytes = Enumerable.Range(0, 33).Select(i => (byte)i).ToArray();
            using ShortReadMemoryStream stream = new ShortReadMemoryStream(bytes);
            stream.Position = initialPosition;

            using IMemoryOwner<byte> memory = await stream.ReadAsync(1, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(Math.Max(stream.Length, initialPosition), stream.Position);
            int remainingLength = Math.Max(0, bytes.Length - initialPosition);
            Assert.Equal(bytes.Skip(initialPosition).ToArray(), memory.Memory.Span.Slice(0, remainingLength).ToArray());
        }

        [Fact]
        public async Task ReadAsyncSeekableStreamThrowsOnPrematureEofAsync()
        {
            using PrematureEofMemoryStream stream = new PrematureEofMemoryStream(new byte[] { 1, 2, 3 });

            await Assert.ThrowsAsync<EndOfStreamException>(() => ReadAndDisposeAsync(stream, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(3L, stream.Position);
            Assert.Equal(4L, stream.Length);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReadAsyncSeekableStreamPropagatesCancellationAsync(bool initiallyCanceled)
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            using CancelAfterFirstReadMemoryStream stream = new CancelAfterFirstReadMemoryStream(new byte[] { 1, 2, 3 }, cancellation);
            if (initiallyCanceled)
            {
                cancellation.Cancel();
            }

            OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => ReadAndDisposeAsync(stream, cancellation.Token));

            Assert.Equal(cancellation.Token, exception.CancellationToken);
            Assert.Equal(initiallyCanceled ? 0L : 1L, stream.Position);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReadAsyncSeekableStreamPropagatesReadExceptionAsync(bool throwAfterPartialRead)
        {
            IOException expected = new IOException("The seekable stream read failed.");
            using ThrowingMemoryStream stream = new ThrowingMemoryStream(new byte[] { 1, 2, 3 }, expected, throwAfterPartialRead);

            IOException actual = await Assert.ThrowsAsync<IOException>(() => ReadAndDisposeAsync(stream, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Same(expected, actual);
            Assert.Equal(throwAfterPartialRead ? 1L : 0L, stream.Position);
        }

        private static async Task ReadAndDisposeAsync(Stream stream, CancellationToken cancellationToken = default)
        {
            using IMemoryOwner<byte> memory = await stream.ReadAsync(1, cancellationToken);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        [InlineData(33)]
        [InlineData(40)]
        public async Task ReadWithPreciseLengthAsyncSeekableStreamReadsAllRemainingBytesAsync(int initialPosition)
        {
            byte[] bytes = Enumerable.Range(0, 33).Select(i => (byte)i).ToArray();
            using ShortReadMemoryStream stream = new ShortReadMemoryStream(bytes);
            stream.Position = initialPosition;

            AsyncReadResult result = await stream.ReadAndGivePreciseLengthAsync(1, cancellationToken: TestContext.Current.CancellationToken);
            using IMemoryOwner<byte> memory = result.MemoryOwner;

            Assert.NotNull(memory);
            int remainingLength = Math.Max(0, bytes.Length - initialPosition);
            Assert.Equal(remainingLength, result.DataRead);
            Assert.Equal(bytes.Skip(initialPosition).ToArray(), memory.Memory.Span.Slice(0, result.DataRead).ToArray());
            Assert.Equal(Math.Max(stream.Length, initialPosition), stream.Position);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DeserializeMultipleAsyncSeekableStreamHandlesShortReadsAsync(bool runtimeType)
        {
            using ShortReadMemoryStream stream = new ShortReadMemoryStream(Convert.FromHexString("00190400"));
            // Ensure the MemoryStream buffer shortcut cannot bypass the stream helper.
            Assert.False(stream.TryGetBuffer(out _));

            if (runtimeType)
            {
                object[] actual = await Cbor.DeserializeMultipleAsync(typeof(int), stream, token: TestContext.Current.CancellationToken);
                Assert.Equal(new object[] { 0, 1024 }, actual);
            }
            else
            {
                int[] actual = await Cbor.DeserializeMultipleAsync<int>(stream, token: TestContext.Current.CancellationToken);
                Assert.Equal(ZeroAndKilobyte, actual);
            }

            Assert.Equal(stream.Length, stream.Position);
        }

        [Fact]
        public async Task ReadWithPreciseLengthAsyncSeekableStreamThrowsOnPrematureEofAsync()
        {
            using PrematureEofMemoryStream stream = new PrematureEofMemoryStream(new byte[] { 1, 2, 3 });

            await Assert.ThrowsAsync<EndOfStreamException>(() => ReadPreciseAndDisposeAsync(stream, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(3L, stream.Position);
            Assert.Equal(4L, stream.Length);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReadWithPreciseLengthAsyncSeekableStreamPropagatesCancellationAsync(bool initiallyCanceled)
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            using CancelAfterFirstReadMemoryStream stream = new CancelAfterFirstReadMemoryStream(new byte[] { 1, 2, 3 }, cancellation);
            if (initiallyCanceled)
            {
                cancellation.Cancel();
            }

            OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => ReadPreciseAndDisposeAsync(stream, cancellation.Token));

            Assert.Equal(cancellation.Token, exception.CancellationToken);
            Assert.Equal(initiallyCanceled ? 0L : 1L, stream.Position);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReadWithPreciseLengthAsyncSeekableStreamPropagatesReadExceptionAsync(bool throwAfterPartialRead)
        {
            IOException expected = new IOException("The seekable precise-length stream read failed.");
            using ThrowingMemoryStream stream = new ThrowingMemoryStream(new byte[] { 1, 2, 3 }, expected, throwAfterPartialRead);

            IOException actual = await Assert.ThrowsAsync<IOException>(() => ReadPreciseAndDisposeAsync(stream, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Same(expected, actual);
            Assert.Equal(throwAfterPartialRead ? 1L : 0L, stream.Position);
        }

        private static async Task ReadPreciseAndDisposeAsync(Stream stream, CancellationToken cancellationToken = default)
        {
            AsyncReadResult result = await stream.ReadAndGivePreciseLengthAsync(1, cancellationToken);
            using IMemoryOwner<byte> memory = result.MemoryOwner;
        }

        [Theory]
        [InlineData(20, 16)]
        [InlineData(16, 16)]
        [InlineData(10, 16)]
        public async Task ReadAsyncNoSyncAsync(int bufferLength, int hintSize)
        {
            byte[] buffer = Enumerable.Range(0, bufferLength).Select(i => (byte)i).ToArray();
            NoSeekStream stream = new NoSeekStream(buffer.AsMemory());
            IMemoryOwner<byte> memory = await stream.ReadAsync(hintSize, cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(memory.Memory.Length > bufferLength);
            Assert.Equal(memory.Memory.Span.Slice(0, bufferLength).ToArray(), buffer);

            memory.Dispose();
        }

        [Theory]
        [InlineData(20, 16)]
        [InlineData(16, 16)]
        [InlineData(10, 16)]
        public async Task ReadWwithPreciseLengthAsyncNoSyncAsync(int bufferLength, int hintSize)
        {
            byte[] buffer = Enumerable.Range(0, bufferLength).Select(i => (byte)i).ToArray();
            NoSeekStream stream = new NoSeekStream(buffer.AsMemory());
            AsyncReadResult result = await stream.ReadAndGivePreciseLengthAsync(hintSize, cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(result.MemoryOwner.Memory.Length > bufferLength);
            Assert.Equal(result.MemoryOwner.Memory.Span.Slice(0, bufferLength).ToArray(), buffer);
            Assert.Equal(result.DataRead, bufferLength);

            result.MemoryOwner.Dispose();
        }
    }
}
