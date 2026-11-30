using SAIB.Cbor.Serialization;
using SAIB.Cbor.Util;
using System;
using System.Buffers;
using System.Text;
using Xunit;

namespace SAIB.Cbor.Tests
{
    public class CountingBufferWriterTests
    {
        [Fact]
        public void CountsManySmallWritesWithoutAccumulatingBytes()
        {
            var counter = new CountingBufferWriter();
            Memory<byte> scratch = counter.GetMemory(9);
            var countingWriter = new CborWriter(counter);
            using var bytes = new ByteBufferWriter();
            var writer = new CborWriter(bytes);
            for (ulong value = 0; value < 4096; value++)
            {
                countingWriter.WriteUInt64(value);
                writer.WriteUInt64(value);
            }
            Assert.Equal((long)bytes.WrittenSpan.Length, counter.WrittenCount);
            Assert.True(scratch.Equals(counter.GetMemory()));
            Assert.True(counter.WrittenCount > scratch.Length);
            counter.Reset();
            for (int index = 0; index < 2049; index++)
            {
                counter.GetSpan(1 << 20);
                counter.Advance(1 << 20);
            }
            Assert.Equal(2049L << 20, counter.WrittenCount);
        }

        [Fact]
        public void GrowsForTheWritersWholeUtf8String()
        {
            var counter = new CountingBufferWriter();
            counter.GetSpan(8);
            string value = new string('é', 4096);
            var countingWriter = new CborWriter(counter);
            countingWriter.WriteString(value);
            using var bytes = new ByteBufferWriter();
            var writer = new CborWriter(bytes);
            writer.WriteString(value);
            Assert.Equal((long)bytes.WrittenSpan.Length, counter.WrittenCount);
            Assert.True(counter.GetSpan().Length >= Encoding.UTF8.GetByteCount(value));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(8192)]
        public void GetMemoryHonorsTheRequestedSize(int sizeHint)
        {
            var counter = new CountingBufferWriter();
            Assert.True(counter.GetMemory().Length > 0);
            Memory<byte> memory = counter.GetMemory(sizeHint);
            Assert.True(memory.Length >= Math.Max(1, sizeHint));
            memory.Span.Slice(0, sizeHint).Fill(42);
            counter.Advance(sizeHint);
            Assert.Equal((long)sizeHint, counter.WrittenCount);
            Assert.True(counter.GetSpan().Length >= memory.Length);
        }

        [Fact]
        public void ResetKeepsGrownCapacityForReuse()
        {
            var counter = new CountingBufferWriter();
            Memory<byte> scratch = counter.GetMemory(8192);
            counter.Advance(123);
            counter.Reset();
            Assert.Equal(0L, counter.WrittenCount);
            Assert.True(scratch.Equals(counter.GetMemory()));
            var writer = new CborWriter(counter);
            writer.WriteUInt64(ulong.MaxValue);
            using var bytes = new ByteBufferWriter();
            var realWriter = new CborWriter(bytes);
            realWriter.WriteUInt64(ulong.MaxValue);
            Assert.Equal((long)bytes.WrittenSpan.Length, counter.WrittenCount);
            Assert.True(scratch.Equals(counter.GetMemory()));
        }

        [Fact]
        public void RejectsInvalidRequestsWithoutChangingTheCount()
        {
            var counter = new CountingBufferWriter();
            Assert.Throws<ArgumentOutOfRangeException>(() => { counter.GetSpan(-1); });
            Assert.Throws<ArgumentOutOfRangeException>(() => { counter.GetMemory(-1); });
            Assert.Throws<ArgumentOutOfRangeException>(() => counter.Advance(-1));
            Assert.Throws<InvalidOperationException>(() => counter.Advance(1));
            int capacity = counter.GetMemory(8).Length;
            Assert.Throws<InvalidOperationException>(() => counter.Advance(capacity + 1));
            Assert.Equal(0L, counter.WrittenCount);
            using var bytes = new ByteBufferWriter();
            Assert.Equal("count", Assert.Throws<ArgumentException>(() => bytes.Advance(-1)).ParamName);
            Assert.Equal("sizeHint", Assert.Throws<ArgumentException>(() => bytes.GetSpan(-1)).ParamName);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ByteStringWritesUseBoundedAdvances(bool warmed)
        {
            byte[] input = new byte[16384];
            input.AsSpan().Fill(42);
            var counting = new AdvanceCountingWriter();
            var writer = new CborWriter(counting);
            if (warmed)
                writer.WriteUInt64(ulong.MaxValue);
            long beforeBytes = counting.Counter.WrittenCount;
            int beforeCalls = counting.AdvanceCalls;
            writer.WriteByteString(input);
            using var bytes = new ByteBufferWriter();
            var real = new CborWriter(bytes);
            real.WriteByteString(input);
            Assert.Equal((long)bytes.WrittenSpan.Length, counting.Counter.WrittenCount - beforeBytes);
            Assert.InRange(counting.AdvanceCalls - beforeCalls, 1, 8);
        }

        private sealed class AdvanceCountingWriter : IBufferWriter<byte>
        {
            public CountingBufferWriter Counter { get; } = new CountingBufferWriter();
            public int AdvanceCalls { get; private set; }

            public void Advance(int count)
            {
                Counter.Advance(count);
                AdvanceCalls++;
            }

            public Memory<byte> GetMemory(int sizeHint = 0) => Counter.GetMemory(sizeHint);
            public Span<byte> GetSpan(int sizeHint = 0) => Counter.GetSpan(sizeHint);
        }
    }
}
