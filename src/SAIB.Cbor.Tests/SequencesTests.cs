using SAIB.Cbor.Serialization;
using Nerdbank.Streams;
using System.Buffers;
using System.IO.Pipelines;
using System.Threading.Tasks;
using Xunit;

namespace SAIB.Cbor.Tests
{
    public class SequencesTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(100)]
        [InlineData(1000)]
        public async Task CanReadAsync(int count)
        {
            using var sequence = new Sequence<byte>();
            WriteItems(sequence, count);


            var pipeReader = PipeReader.Create(sequence.AsReadOnlySequence);

            for (var i = 0; i < count; i++)
            {
                var result = await Cbor.ReadNextItemAsync<int?>(pipeReader, cancellationToken: TestContext.Current.CancellationToken);
                Assert.Equal(i, result);
            }

            var last = await Cbor.ReadNextItemAsync<int?>(pipeReader, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Null(last);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(100)]
        [InlineData(1000)]
        public async Task CanReadFragmentizedAsync(int count)
        {
            using var sequence = new Sequence<byte>();
            WriteItems(sequence, count);
            var framentized = Helper.Fragmentize(sequence.AsReadOnlySequence.ToArray());

            var pipeReader = PipeReader.Create(framentized);

            for (var i = 0; i < count; i++)
            {
                var result = await Cbor.ReadNextItemAsync<int?>(pipeReader, cancellationToken: TestContext.Current.CancellationToken);
                Assert.Equal(i, result);
            }

            var last = await Cbor.ReadNextItemAsync<int?>(pipeReader, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Null(last);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CanReadBufferedNextItemWithOpenWriter(bool throughStream)
        {
            var pipe = new Pipe();
            var reader = throughStream ? PipeReader.Create(pipe.Reader.AsStream(leaveOpen: true)) : pipe.Reader;
            var token = TestContext.Current.CancellationToken;
            try
            {
                byte[] items = [0x01, 0x02];
                await pipe.Writer.WriteAsync(items, token);
                Assert.Equal(1, await Cbor.ReadNextItemAsync<int>(reader, cancellationToken: token));

                var second = Cbor.ReadNextItemAsync<int>(reader, cancellationToken: token);
                bool buffered = second.IsCompleted;
                if (!buffered)
                    await pipe.Writer.CompleteAsync(); // Release a wrongly pending read without a timeout.

                Assert.Equal(2, await second);
                Assert.True(buffered, "The second item was buffered, but the read waited on the writer.");
            }
            finally
            {
                await pipe.Writer.CompleteAsync();
                await reader.CompleteAsync();
                if (throughStream)
                    await pipe.Reader.CompleteAsync();
            }
        }

        private static void WriteItems(IBufferWriter<byte> bufferWriter, int count)
        {
            var writer = new CborWriter(bufferWriter);

            for (var i = 0; i < count; i++)
            {
                writer.WriteInt32(i);
            }
        }
    }
}
