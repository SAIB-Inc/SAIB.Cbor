using SAIB.Cbor.Serialization;
using SAIB.Cbor.Util;
using System;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Xunit;

namespace SAIB.Cbor.Tests
{
    // Low-level contracts used by Chrysalis's generated codecs and raw-value preservation.
    public class ChrysalisCompatibilityTests
    {
        [Theory]
        [InlineData(false, false, "D9010282A121430001FF821BFFFFFFFFFFFFFFFF3B7FFFFFFFFFFFFFFF")]
        [InlineData(false, true, "D9010282BF21430001FFFF821BFFFFFFFFFFFFFFFF3B7FFFFFFFFFFFFFFF")]
        [InlineData(true, false, "D901029FA121430001FF9F1BFFFFFFFFFFFFFFFF3B7FFFFFFFFFFFFFFFFFFF")]
        [InlineData(true, true, "D901029FBF21430001FFFF9F1BFFFFFFFFFFFFFFFF3B7FFFFFFFFFFFFFFFFFFF")]
        public void ContainerFramingRoundTripsExactBytes(bool indefiniteArray, bool indefiniteMap, string expectedHex)
        {
            int arraySize = indefiniteArray ? -1 : 2;
            int mapSize = indefiniteMap ? -1 : 1;
            ArrayBufferWriter<byte> output = new ArrayBufferWriter<byte>();
            CborWriter writer = new CborWriter(output);
            writer.WriteSemanticTag(258);
            writer.WriteBeginArray(arraySize);
            writer.WriteBeginMap(mapSize);
            writer.WriteInt32(-2);
            writer.WriteByteString(new byte[] { 0, 1, 255 }.AsSpan());
            writer.WriteEndMap(mapSize);
            writer.WriteBeginArray(arraySize);
            writer.WriteUInt64(ulong.MaxValue);
            writer.WriteInt64(long.MinValue);
            writer.WriteEndArray(arraySize);
            writer.WriteEndArray(arraySize);

            Assert.Equal(expectedHex, Convert.ToHexString(output.WrittenSpan));
            CborReader reader = new CborReader(output.WrittenSpan);
            Assert.True(reader.TryReadSemanticTag(out ulong tag));
            Assert.Equal(258ul, tag);
            reader.ReadBeginArray();
            Assert.Equal(arraySize, reader.ReadSize());
            reader.ReadBeginMap();
            Assert.Equal(mapSize, reader.ReadSize());
            Assert.Equal(-2, reader.ReadInt32());
            Assert.Equal(new byte[] { 0, 1, 255 }, reader.ReadByteStringToArray());
            if (indefiniteMap)
            {
                ReadBreak(ref reader);
            }
            reader.ReadBeginArray();
            Assert.Equal(arraySize, reader.ReadSize());
            Assert.Equal(ulong.MaxValue, reader.ReadUInt64());
            Assert.Equal(long.MinValue, reader.ReadInt64());
            if (indefiniteArray)
            {
                ReadBreak(ref reader);
                ReadBreak(ref reader);
            }
            Assert.Empty(reader.Buffer.ToArray());
        }

        [Theory]
        [InlineData(0, "80A0")]
        [InlineData(-1, "9FFFBFFF")]
        public void EmptyContainersRoundTripExactBytes(int size, string expectedHex)
        {
            ArrayBufferWriter<byte> output = new ArrayBufferWriter<byte>();
            CborWriter writer = new CborWriter(output);
            writer.WriteBeginArray(size);
            writer.WriteEndArray(size);
            writer.WriteBeginMap(size);
            writer.WriteEndMap(size);
            Assert.Equal(expectedHex, Convert.ToHexString(output.WrittenSpan));

            CborReader reader = new CborReader(output.WrittenSpan);
            reader.ReadBeginArray();
            Assert.Equal(size, reader.ReadSize());
            if (size == -1)
            {
                ReadBreak(ref reader);
            }
            reader.ReadBeginMap();
            Assert.Equal(size, reader.ReadSize());
            if (size == -1)
            {
                ReadBreak(ref reader);
            }
            Assert.Empty(reader.Buffer.ToArray());
        }

        [Theory]
        [InlineData("40", "", "40")]
        [InlineData("430001FF", "0001FF", "430001FF")]
        [InlineData("5FFF", "", "40")]
        [InlineData("5F4042000141FFFF", "0001FF", "430001FF")]
        [InlineData("D8185F4042000141FFFF", "0001FF", "430001FF")]
        public void ByteStringToArrayConsumesChunksAndRoundTripsPayload(string encodedHex, string payloadHex, string canonicalHex)
        {
            byte[] encoded = Convert.FromHexString(encodedHex + "182A");
            CborReader reader = new CborReader(encoded);
            byte[] payload = reader.ReadByteStringToArray();
            Assert.Equal(payloadHex, Convert.ToHexString(payload));
            Assert.Equal("182A", Convert.ToHexString(reader.Buffer));
            Assert.Equal(42, reader.ReadInt32());
            Assert.Empty(reader.Buffer.ToArray());

            ArrayBufferWriter<byte> output = new ArrayBufferWriter<byte>();
            CborWriter writer = new CborWriter(output);
            writer.WriteByteString(payload.AsSpan());
            Assert.Equal(canonicalHex, Convert.ToHexString(output.WrittenSpan));
            CborReader roundTripReader = new CborReader(output.WrittenSpan);
            Assert.Equal(payload, roundTripReader.ReadByteStringToArray());
            Assert.Empty(roundTripReader.Buffer.ToArray());
        }

        [Theory]
        [InlineData("43DEAD")]
        [InlineData("5F4100")]
        [InlineData("5F6100FF")]
        [InlineData("5F5FFFFF")]
        public void ByteStringToArrayRejectsMalformedChunks(string encodedHex)
        {
            Assert.Throws<CborException>(() => ReadByteStringPayload(encodedHex));
        }

        [Theory]
        [InlineData("D8799F01BF21420001FFFF")]
        [InlineData("D901029F1BFFFFFFFFFFFFFFFF3B7FFFFFFFFFFFFFFFFF")]
        [InlineData("9F5F42000141FFFFBF006178FFFF")]
        [InlineData("A1018202A10304")]
        public void RawDataItemPeekAndReplayPreserveExactBytes(string itemHex)
        {
            byte[] encoded = Convert.FromHexString(itemHex + "182A");
            CborReader reader = new CborReader(encoded);
            Assert.Equal(itemHex, Convert.ToHexString(reader.ReadDataItem(false)));
            Assert.Equal(encoded, reader.Buffer.ToArray());
            byte[] raw = reader.ReadDataItem().ToArray();
            Assert.Equal(itemHex, Convert.ToHexString(raw));
            Assert.Equal("182A", Convert.ToHexString(reader.Buffer));
            Assert.Equal(42, reader.ReadInt32());
            Assert.Empty(reader.Buffer.ToArray());

            ArrayBufferWriter<byte> output = new ArrayBufferWriter<byte>();
            CborWriter writer = new CborWriter(output);
            writer.BufferWriter.Write(raw);
            writer.WriteInt32(42);
            Assert.Equal(encoded, output.WrittenSpan.ToArray());
        }

        [Theory]
        [InlineData("D8799F01BF21420001FFFF")]
        [InlineData("D901029F1BFFFFFFFFFFFFFFFF3B7FFFFFFFFFFFFFFFFF")]
        [InlineData("9F5F42000141FFFFBF006178FFFF")]
        [InlineData("A1018202A10304")]
        [InlineData("BF009F01FFFF")]
        [InlineData("1BFFFFFFFFFFFFFFFF")]
        [InlineData("3BFFFFFFFFFFFFFFFF")]
        [InlineData("5F4042000141FFFF")]
        [InlineData("D818430001FF")]
        [InlineData("F6")]
        [InlineData("FB3FF8000000000000")]
        public void SkipDataItemLeavesNextValue(string itemHex)
        {
            CborReader reader = new CborReader(Convert.FromHexString(itemHex + "182A"));
            reader.SkipDataItem();
            Assert.Equal("182A", Convert.ToHexString(reader.Buffer));
            Assert.Equal(42, reader.ReadInt32());
            Assert.Empty(reader.Buffer.ToArray());
        }

        [Fact]
        public void BufferTracksHeadersAndConsumedValues()
        {
            byte[] encoded = Convert.FromHexString("9F182A42DEADFF00");
            CborReader reader = new CborReader(encoded);
            Assert.Equal(encoded, reader.Buffer.ToArray());
            reader.ReadBeginArray();
            Assert.Equal(-1, reader.ReadSize());
            Assert.Equal("182A42DEADFF00", Convert.ToHexString(reader.Buffer));
            Assert.Equal(CborDataItemType.Unsigned, reader.GetCurrentDataItemType());
            Assert.Equal("2A42DEADFF00", Convert.ToHexString(reader.Buffer));
            Assert.Equal(42, reader.ReadInt32());
            Assert.Equal("42DEADFF00", Convert.ToHexString(reader.Buffer));
            Assert.Equal(Convert.FromHexString("DEAD"), reader.ReadByteStringToArray());
            Assert.Equal("FF00", Convert.ToHexString(reader.Buffer));
            ReadBreak(ref reader);
            Assert.Equal("00", Convert.ToHexString(reader.Buffer));
            Assert.Equal(0, reader.ReadInt32());
            Assert.Empty(reader.Buffer.ToArray());
        }

        [Fact]
        public void ReaderAndWriterCarryNoTrimOrAotRequirement()
        {
            // No IsTrimmable or IsAotCompatible stamp, so partial-trim apps keep the assembly whole.
            Assert.DoesNotContain(typeof(Cbor).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>(), a => a.Key is "IsTrimmable" or "IsAotCompatible");
            // The one list of the types that carry no requirement, each with all its members.
            Type[] unmarked = { typeof(CborReader), typeof(CborWriter), typeof(CborReaderBookmark), typeof(CborException), typeof(CountingBufferWriter), typeof(ByteBufferWriter) };
            BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (Type type in unmarked)
            {
                foreach (MemberInfo member in type.GetMembers(all).Prepend(type))
                {
                    Assert.False(member.IsDefined(typeof(RequiresUnreferencedCodeAttribute), false), $"{type.Name}.{member.Name}");
                    Assert.False(member.IsDefined(typeof(RequiresDynamicCodeAttribute), false), $"{type.Name}.{member.Name}");
                }
            }
            foreach (Type entry in new[] { typeof(Cbor), typeof(CborOptions) })
            {
                Assert.True(entry.IsDefined(typeof(RequiresUnreferencedCodeAttribute), false), entry.Name);
                Assert.True(entry.IsDefined(typeof(RequiresDynamicCodeAttribute), false), entry.Name);
            }
        }

        private static byte[] ReadByteStringPayload(string encodedHex)
        {
            CborReader reader = new CborReader(Convert.FromHexString(encodedHex));
            return reader.ReadByteStringToArray();
        }

        private static void ReadBreak(ref CborReader reader)
        {
            Assert.Equal(CborDataItemType.Break, reader.GetCurrentDataItemType());
            reader.SkipDataItem();
        }
    }
}
