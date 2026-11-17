using SAIB.Cbor;
using SAIB.Cbor.Serialization;
using Xunit;
using System;
using System.Globalization;
using System.Buffers;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using SAIB.Cbor.Tests.Extensions;

namespace SAIB.Cbor.Tests
{

    public class CborReaderTests
    {
        [Theory]
        [InlineData("F5", true, null)]
        [InlineData("F4", false, null)]
        public void ReadBoolean(string hexBuffer, bool expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadBoolean), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("187F", sbyte.MaxValue, null)]
        [InlineData("387F", sbyte.MinValue, null)]
        [InlineData("0C", (sbyte)12, null)]
        [InlineData("2B", (sbyte)-12, null)]
        [InlineData("00", (sbyte)0, null)]
        [InlineData("61", (sbyte)0, typeof(CborException))]
        public void ReadSByte(string hexBuffer, sbyte expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadSByte), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("18FF", byte.MaxValue, null)]
        [InlineData("0C", (byte)12, null)]
        [InlineData("2B", (byte)0, typeof(CborException))]
        [InlineData("00", (byte)0, null)]
        [InlineData("61", (byte)0, typeof(CborException))]
        public void ReadByte(string hexBuffer, byte expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadByte), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("197FFF", short.MaxValue, null)]
        [InlineData("397FFF", short.MinValue, null)]
        [InlineData("0C", (short)12, null)]
        [InlineData("2B", (short)-12, null)]
        [InlineData("00", (short)0, null)]
        [InlineData("61", (short)0, typeof(CborException))]
        public void ReadInt16(string hexBuffer, short expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadInt16), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("19FFFF", ushort.MaxValue, null)]
        [InlineData("0C", (ushort)12, null)]
        [InlineData("2B", (ushort)0, typeof(CborException))]
        [InlineData("00", (ushort)0, null)]
        [InlineData("61", (ushort)0, typeof(CborException))]
        public void ReadUInt16(string hexBuffer, ushort expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadUInt16), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("1A7FFFFFFF", int.MaxValue, null)]
        [InlineData("3A7FFFFFFF", int.MinValue, null)]
        [InlineData("0C", 12, null)]
        [InlineData("2B", -12, null)]
        [InlineData("00", 0, null)]
        [InlineData("61", 0, typeof(CborException))]
        public void ReadInt32(string hexBuffer, int expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadInt32), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("1AFFFFFFFF", uint.MaxValue, null)]
        [InlineData("0C", 12u, null)]
        [InlineData("2B", 0u, typeof(CborException))]
        [InlineData("00", 0u, null)]
        [InlineData("61", 0u, typeof(CborException))]
        public void ReadUInt32(string hexBuffer, uint expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadUInt32), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("3B7FFFFFFFFFFFFFFF", long.MinValue, null)]
        [InlineData("3903E7", -1000L, null)]
        [InlineData("3863", -100L, null)]
        [InlineData("3818", -25L, null)]
        [InlineData("37", -24L, null)]
        [InlineData("2B", -12L, null)]
        [InlineData("00", 0L, null)]
        [InlineData("0C", 12L, null)]
        [InlineData("17", 23L, null)]
        [InlineData("1818", 24L, null)]
        [InlineData("1864", 100L, null)]
        [InlineData("1903E8", 1000L, null)]
        [InlineData("1B7FFFFFFFFFFFFFFF", long.MaxValue, null)]
        [InlineData("1BFFFFFFFFFFFFFFFF", 0, typeof(CborException))]
        [InlineData("18", 0, typeof(CborException))]
        [InlineData("19", 0, typeof(CborException))]
        [InlineData("1A", 0, typeof(CborException))]
        [InlineData("1B", 0, typeof(CborException))]
        [InlineData("1C", 0, typeof(CborException))]
        [InlineData("1D", 0, typeof(CborException))]
        [InlineData("1E", 0, typeof(CborException))]
        [InlineData("1F", 0, typeof(CborException))]
        public void ReadInt64(string hexBuffer, long expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadInt64), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("3B7FFFFFFFFFFFFFFF", 0ul, typeof(CborException))]
        [InlineData("3903E7", 0ul, typeof(CborException))]
        [InlineData("3863", 0ul, typeof(CborException))]
        [InlineData("3818", 0ul, typeof(CborException))]
        [InlineData("37", 0ul, typeof(CborException))]
        [InlineData("2B", 0ul, typeof(CborException))]
        [InlineData("00", 0ul, null)]
        [InlineData("0C", 12ul, null)]
        [InlineData("17", 23ul, null)]
        [InlineData("1818", 24ul, null)]
        [InlineData("1864", 100ul, null)]
        [InlineData("1903E8", 1000ul, null)]
        [InlineData("1B7FFFFFFFFFFFFFFF", (ulong)long.MaxValue, null)]
        [InlineData("1BFFFFFFFFFFFFFFFF", ulong.MaxValue, null)]
        [InlineData("18", 0ul, typeof(CborException))]
        [InlineData("19", 0ul, typeof(CborException))]
        [InlineData("1A", 0ul, typeof(CborException))]
        [InlineData("1B", 0ul, typeof(CborException))]
        [InlineData("1C", 0ul, typeof(CborException))]
        [InlineData("1D", 0ul, typeof(CborException))]
        [InlineData("1E", 0ul, typeof(CborException))]
        [InlineData("1F", 0ul, typeof(CborException))]
        public void ReadUInt64(string hexBuffer, ulong expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadUInt64), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("F9E3D0", -1000f, null)]
        [InlineData("F90000", 0f, null)]
        [InlineData("F98000", -0f, null)]
        [InlineData("F93C00", 1f, null)]
        [InlineData("F93E00", 1.5f, null)]
        [InlineData("F97BFF", 65504f, null)]
        [InlineData("F90001", 5.960464477539063e-8f, null)]
        [InlineData("F90400", 0.00006103515625f, null)]
        [InlineData("F9C400", -4f, null)]
        [InlineData("F97C00", float.PositiveInfinity, null)]
        [InlineData("F9FC00", float.NegativeInfinity, null)]
        // string
        [InlineData("663232322E3232", 222.22f, null)]
        [InlineData("74352E393630343634343737353339303633652D38", 5.960464477539063e-8f, null)]
        [InlineData("63312E35", 1.5f, null)]
        public void ReadHalf(string hexBuffer, float expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadHalf), hexBuffer, (Half)expectedValue, expectedExceptionType);
        }

        [Fact]
        public void ReadNaNHalf()
        {
            Half actualValue = Helper.Read<Half>(nameof(CborReader.ReadHalf), "F97E00");
            Assert.True(Half.IsNaN(actualValue));
        }

        [Theory]
        // half
        [InlineData("F9E3D0", -1000f, null)]
        [InlineData("F90000", 0f, null)]
        [InlineData("F98000", -0f, null)]
        [InlineData("F93C00", 1f, null)]
        [InlineData("F93E00", 1.5f, null)]
        [InlineData("F97BFF", 65504f, null)]
        [InlineData("F90001", 5.960464477539063e-8f, null)]
        [InlineData("F90400", 0.00006103515625f, null)]
        [InlineData("F9C400", -4f, null)]
        [InlineData("F97E00", float.NaN, null)]
        [InlineData("F97C00", float.PositiveInfinity, null)]
        [InlineData("F9FC00", float.NegativeInfinity, null)]
        // single
        [InlineData("FA4141EB85", 12.12f, null)]
        [InlineData("FAFFC00000", float.NaN, null)]
        [InlineData("FA7F800000", float.PositiveInfinity, null)]
        [InlineData("FAFF800000", float.NegativeInfinity, null)]
        // string
        [InlineData("663232322E3232", 222.22f, null)]
        [InlineData("74352E393630343634343737353339303633652D38", 5.960464477539063e-8f, null)]
        [InlineData("63312E35", 1.5f, null)]
        public void ReadSingle(string hexBuffer, float expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadSingle), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        // half
        [InlineData("F9E3D0", -1000.0, null)]
        [InlineData("F90000", 0.0, null)]
        [InlineData("F98000", -0.0, null)]
        [InlineData("F93C00", 1.0, null)]
        [InlineData("F93E00", 1.5, null)]
        [InlineData("F97BFF", 65504.0, null)]
        [InlineData("F90001", 5.960464477539063e-8, null)]
        [InlineData("F90400", 0.00006103515625, null)]
        [InlineData("F9C400", -4.0, null)]
        [InlineData("F97E00", double.NaN, null)]
        [InlineData("F97C00", double.PositiveInfinity, null)]
        [InlineData("F9FC00", double.NegativeInfinity, null)]
        // single
        [InlineData("FA4141EB85", 12.119999885559082, null)]
        [InlineData("FAFFC00000", double.NaN, null)]
        [InlineData("FA7F800000", double.PositiveInfinity, null)]
        [InlineData("FAFF800000", double.NegativeInfinity, null)]
        // double
        [InlineData("FB40283D70A3D70A3D", 12.12, null)]
        [InlineData("FBFFF8000000000000", double.NaN, null)]
        [InlineData("FB7FF0000000000000", double.PositiveInfinity, null)]
        [InlineData("FBFFF0000000000000", double.NegativeInfinity, null)]
        // string
        [InlineData("7231323334352E313233343536373839313233", 12345.123456789123d, null)]
        [InlineData("74352E393630343634343737353339303633652D38", 5.960464477539063e-8, null)]
        [InlineData("63312E35", 1.5, null)]
        public void ReadDouble(string hexBuffer, double expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadDouble), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [MemberData(nameof(Helper.DecimalData), MemberType = typeof(Helper))]
        public void ReadDecimal(string hexBuffer, decimal expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadDecimal), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("FC0DED017037E8D1950000000000100000", "100.3459873459458453", null)]
        [InlineData("FCFFFFFFFFFFFFFFFFFFFFFFFF80000000", "-79228162514264337593543950335", null)]
        [InlineData("FCFFFFFFFFFFFFFFFFFFFFFFFF00000000", "79228162514264337593543950335", null)]
        public void ReadDecimal2(string hexBuffer, string expectedValue, Type expectedExceptionType)
        {
            if (!decimal.TryParse(expectedValue, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal decimalValue)) throw new InvalidCastException("Specified string cannot be cast to a decimal value");

            Helper.TestRead(nameof(CborReader.ReadDecimal), hexBuffer, decimalValue, expectedExceptionType);
        }

        [Fact]
        public void ReadDecimalFromString()
        {
            string hexBuffer = "7820332E313431353932363533353839373933323338343632363433333833323739";
            decimal expectedValue = 3.141592653589793238462643383279m;
            Helper.TestRead(nameof(CborReader.ReadDecimal), hexBuffer, expectedValue, null);
        }

        [Theory]
        [InlineData("63666F6F", "foo", null)]
        [InlineData("7F6166616F616FFF", "foo", typeof(CborException))]
        [InlineData("F6", null, null)]
        [InlineData("C6F6", null, null)] // semantig tag 6 + null
        [InlineData("60", "", null)]
        [InlineData("68C3A9C3A0C3AAC3AF", "éàêï", null)]
        public void ReadString(string hexBuffer, string expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadString), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("40", "", null)]
        [InlineData("41FF", "FF", null)]
        [InlineData("5000112233445566778899AABBCCDDEEFF", "00112233445566778899AABBCCDDEEFF", null)]
        // indefinite-length: 5F (start) 44 AABBCCDD (chunk 4B) 43 EEFF99 (chunk 3B) FF (break) => AABBCCDDEEFF99
        [InlineData("5F44AABBCCDD43EEFF99FF", "AABBCCDDEEFF99", null)]
        // indefinite-length: single chunk
        [InlineData("5F43ABCDEFFF", "ABCDEF", null)]
        // indefinite-length: empty (no chunks)
        [InlineData("5FFF", "", null)]
        // indefinite-length: nested indefinite-length is not allowed
        [InlineData("5F5FFFFF", "", typeof(CborException))]
        public void ReadByteString(string hexBuffer, string expectedHex, Type expectedExceptionType)
        {
            var expectedBytes = expectedHex.HexToBytes();
            var buffer = new ArrayBufferWriter<byte>();
            var writer = new CborWriter(buffer);
            writer.WriteByteString(expectedBytes);

            Helper.TestRead(nameof(CborReader.ReadByteStringSequence), hexBuffer, new ReadOnlySequence<byte>(expectedBytes), expectedExceptionType);
        }

        [Theory]
        [InlineData("1A5D2A3DDB", ulong.MaxValue)]
        [InlineData("C01A5D2A3DDB", 0ul)]
        [InlineData("D8641A5D2A3DDB", 100ul)]
        public void ReadSemanticTag(string hexBuffer, ulong expectedTag)
        {
            byte[] buffer = hexBuffer.HexToBytes();
            CborReader reader = new CborReader(buffer.AsSpan());
            AssertSemanticTag(reader);

            reader = new CborReader(new ReadOnlySequence<byte>(buffer));
            AssertSemanticTag(reader);

            reader = new CborReader(Helper.Fragmentize(buffer));
            AssertSemanticTag(reader);

            void AssertSemanticTag(CborReader reader)
            {
                bool hasTag = reader.TryReadSemanticTag(out ulong actualTag);

                Assert.Equal(expectedTag != ulong.MaxValue, hasTag);
                Assert.Equal(expectedTag != ulong.MaxValue ? expectedTag : 0, actualTag);
            }
        }

        [Theory]
        [InlineData("a262696468366534306233336266726573756c74c6f6", "683665343062333362", "c6f6")]
        [InlineData("a262696468366534306233336266726573756c74182a", "683665343062333362", "182a")]
        [InlineData("A262696468376235356365363566726573756C7463657965", "683762353563653635", "63657965")]
        public void ReadDataItem(string hexBuffer, string expectedIdValue, string expectedResultValue)
        {
            var reader = new CborReader(hexBuffer.HexToBytes());

            reader.ReadBeginMap();

            int remainingItemCount = reader.ReadSize();

            reader.MoveNextMapItem(ref remainingItemCount);
            var key1 = reader.ReadString();
            Assert.Equal("id", key1);

            var idValueItem = reader.ReadDataItem();
            Assert.Equal(expectedIdValue, idValueItem.BytesToHex());

            reader.MoveNextMapItem(ref remainingItemCount);
            var key2 = reader.ReadString();
            Assert.Equal("result", key2);

            var resultValueItem = reader.ReadDataItem();
            Assert.Equal(expectedResultValue, resultValueItem.BytesToHex());
        }

        [Theory]
        [InlineData("a262696468366534306233336266726573756c74c6f6", "683665343062333362", "c6f6")]
        [InlineData("a262696468366534306233336266726573756c74182a", "683665343062333362", "182a")]
        [InlineData("A262696468376235356365363566726573756C7463657965", "683762353563653635", "63657965")]
        public void ReadDataItemButWithoutAdvance(string hexBuffer, string expectedIdValue, string expectedResultValue)
        {
            var reader = new CborReader(hexBuffer.HexToBytes());

            reader.ReadBeginMap();

            int remainingItemCount = reader.ReadSize();

            reader.MoveNextMapItem(ref remainingItemCount);
            var key1 = reader.ReadString();
            Assert.Equal("id", key1);

            var idValueItem1 = reader.ReadDataItem(false);
            var idValueItem2 = reader.ReadDataItem();
            Assert.Equal(expectedIdValue, idValueItem1.BytesToHex());
            Assert.Equal(expectedIdValue, idValueItem2.BytesToHex());

            reader.MoveNextMapItem(ref remainingItemCount);
            var key2 = reader.ReadString();
            Assert.Equal("result", key2);

            var resultValueItem1 = reader.ReadDataItem(false);
            var resultValueItem2 = reader.ReadDataItem();
            Assert.Equal(expectedResultValue, resultValueItem1.BytesToHex());
            Assert.Equal(expectedResultValue, resultValueItem2.BytesToHex());
        }

        [Theory]
        [InlineData("a262696468366534306233336266726573756c74c6f6", CborDataItemType.Null, "f6")]
        [InlineData("a262696468366534306233336266726573756c74182a", CborDataItemType.Unsigned, "182a")]
        [InlineData("A262696468376235356365363566726573756C7463657965", CborDataItemType.String, "63657965")]
        public void ReadDataItemWithHeaderCurrentlyRead(string hexBuffer, CborDataItemType expectedResultType, string expectedResultValue)
        {
            var reader = new CborReader(hexBuffer.HexToBytes());

            reader.ReadBeginMap();

            int remainingItemCount = reader.ReadSize();

            reader.MoveNextMapItem(ref remainingItemCount);
            reader.ReadString();
            reader.ReadString();

            reader.MoveNextMapItem(ref remainingItemCount);
            var key2 = reader.ReadString();
            Assert.Equal("result", key2);

            var resultItemType = reader.GetCurrentDataItemType();
            Assert.Equal(expectedResultType, resultItemType);

            var resultValueItem = reader.ReadDataItem();
            Assert.Equal(expectedResultValue, resultValueItem.BytesToHex());
        }

        [Fact]
        public void DataAvailable()
        {
            Helper.TestDataAvailable();
        }

        [Theory]
        [InlineData("F6", true, null)]
        [InlineData("C6F6", true, null)]
        public void ReadNull(string hexBuffer, bool expectedValue, Type expectedExceptionType)
        {
            Helper.TestRead(nameof(CborReader.ReadNull), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Theory]
        [InlineData("62C3A9", 'é', null)] // "à"
        [InlineData("6165", 'e', null)] // "a"
        [InlineData("626162", ' ', typeof(CborException))] // "ab"
        public void ReadChar(string hexBuffer, char expectedValue, Type expectedExceptionType)
        {
             Helper.TestRead(nameof(CborReader.ReadChar), hexBuffer, expectedValue, expectedExceptionType);
        }

        [Fact]
        public void ExceptionOffsetConstructorPreservesMessage()
        {
            var legacy = new CborException("invalid item");
            Assert.Equal(-1, legacy.Offset);
            Assert.Equal("invalid item", legacy.Message);
            var positioned = new CborException("invalid item", 7);
            Assert.Equal(7, positioned.Offset);
            Assert.Equal("invalid item", positioned.Message);
        }

        [Theory]
        [InlineData("0018", 2)]
        [InlineData("001A0000", 2)]
        [InlineData("0061", 2)]
        [InlineData("001BFFFFFFFFFFFFFFFF", 10)]
        public void ReaderFailureCarriesOffset(string hex, int expectedOffset)
        {
            byte[] input = hex.HexToBytes();
            for (int layout = 0; layout < 3; layout++)
            {
                int currentLayout = layout;
                Exception failure = Record.Exception(() =>
                {
                    var reader = CreateReader(input, currentLayout);
                    reader.ReadInt32();
                    reader.ReadInt32();
                });
                var error = Assert.IsType<CborException>(failure);
                Assert.Equal(expectedOffset, error.Offset);
                Assert.StartsWith($"[{expectedOffset}] ", error.Message);
            }
        }

        [Theory]
        [InlineData("00", 0, true)]
        [InlineData("6161", 0, true)]
        [InlineData("F8FF", 0, true)]
        [InlineData("FF", 0, true)]
        [InlineData("FC00000000000000000000000000000000", 0, true)]
        [InlineData("80", 0, false)]
        [InlineData("80", 1, true)]
        [InlineData("818100", 1, false)]
        [InlineData("818100", 2, true)]
        [InlineData("A10000", 0, false)]
        [InlineData("A10000", 1, true)]
        [InlineData("C0C000", 1, false)]
        [InlineData("C0C000", 2, true)]
        [InlineData("5F41004101FF", 0, false)]
        [InlineData("5F41004101FF", 1, true)]
        [InlineData("7F61616162FF", 1, true)]
        [InlineData("BF0000FF", 1, true)]
        [InlineData("9F81C0A10081F6FF", 4, false)]
        [InlineData("9F81C0A10081F6FF", 5, true)]
        public void SkipDataItemHonorsDepthLimit(string hex, int maxDepth, bool accepted)
        {
            byte[] input = (hex + "182A").HexToBytes();
            for (int layout = 0; layout < 3; layout++)
            {
                int currentLayout = layout;
                Exception failure = Record.Exception(() =>
                {
                    var reader = CreateReader(input, currentLayout);
                    reader.SkipDataItem(maxDepth);
                    Assert.Equal(42, reader.ReadInt32());
                    Assert.False(reader.DataAvailable);
                });
                if (accepted)
                    Assert.Null(failure);
                else
                    Assert.IsType<CborException>(failure);
            }
        }

        [Theory]
        [InlineData("00", -1, typeof(ArgumentOutOfRangeException))]
        [InlineData("9F", 256, typeof(CborException))]
        [InlineData("BF0000", 256, typeof(CborException))]
        [InlineData("BF00FF", 256, typeof(CborException))]
        [InlineData("81FF", 256, typeof(CborException))]
        [InlineData("C0", 256, typeof(CborException))]
        [InlineData("5F5FFFFF", 256, typeof(CborException))]
        [InlineData("7F4100FF", 256, typeof(CborException))]
        [InlineData("F8", 256, typeof(CborException))]
        [InlineData("F9", 256, typeof(CborException))]
        [InlineData("FA0000", 256, typeof(CborException))]
        [InlineData("FB00000000", 256, typeof(CborException))]
        [InlineData("1C", 256, typeof(CborException))]
        [InlineData("BA7FFFFFFF", 256, typeof(CborException))]
        public void SkipDataItemRejectsMalformedInput(string hex, int maxDepth, Type expectedException)
        {
            byte[] input = hex.HexToBytes();
            for (int layout = 0; layout < 3; layout++)
            {
                int currentLayout = layout;
                Exception failure = Record.Exception(() =>
                {
                    var reader = CreateReader(input, currentLayout);
                    reader.SkipDataItem(maxDepth);
                });
                Assert.IsType(expectedException, failure);
            }
        }

        [Fact]
        public void SkipDataItemDefaultsAllowDeepInput()
        {
            byte[] input = NestedArrays(32768);
            AssertDefaultReadAndSkip(input, input.Length - 2);
            Assert.Throws<CborException>(() =>
            {
                var reader = CreateReader(input, 0);
                reader.SkipDataItem(8);
            });
        }

        [Fact]
        public void DefaultsReadAndSkipDeepPreviewTransaction()
        {
            string fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
            byte[] input = File.ReadAllBytes(Path.Combine(fixtures, "preview-deep.cbor"));
            using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures, "preview-deep.provenance.json")));
            Assert.Equal(manifest.RootElement.GetProperty("bytes").GetInt32(), input.Length);
            Assert.Equal(manifest.RootElement.GetProperty("sha256").GetString(), Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant());
            AssertDefaultReadAndSkip(input, input.Length);
            Assert.Throws<CborException>(() =>
            {
                var reader = CreateReader(input, 0);
                reader.SkipDataItem(32);
            });
        }

        [Theory]
        [InlineData(40)]
        [InlineData(100)]
        [InlineData(16384)]
        public void SkipDataItemPreservesPendingSiblingsDuringGrowth(int depth)
        {
            byte[] input = NestedArrays(depth);
            for (int layout = 0; layout < 3; layout++)
            {
                var reader = CreateReader(input, layout);
                reader.SkipDataItem(depth);
                Assert.Equal(input.Length - 2, reader.GetBookmark().currentPos);
                Assert.Equal(42, reader.ReadInt32());
                Assert.False(reader.DataAvailable);
            }
        }

        private static void AssertDefaultReadAndSkip(byte[] input, int itemLength)
        {
            for (int layout = 0; layout < 3; layout++)
            {
                var reader = CreateReader(input, layout);
                reader.SkipDataItem();
                Assert.Equal(itemLength, reader.GetBookmark().currentPos);
                reader = CreateReader(input, layout);
                reader.GetCurrentDataItemType();
                reader.SkipDataItem();
                Assert.Equal(itemLength, reader.GetBookmark().currentPos);
                if (itemLength == input.Length)
                    Assert.False(reader.DataAvailable);
                else
                    Assert.Equal(42, reader.ReadInt32());
            }
            var raw = CreateReader(input, 0);
            Assert.True(raw.ReadDataItem(false).SequenceEqual(input.AsSpan(0, itemLength)));
            Assert.Equal(0, raw.GetBookmark().currentPos);
            Assert.True(raw.ReadDataItem().SequenceEqual(input.AsSpan(0, itemLength)));
            Assert.Equal(itemLength, raw.GetBookmark().currentPos);
            raw = CreateReader(input, 0);
            raw.GetCurrentDataItemType();
            Assert.True(raw.ReadDataItem().SequenceEqual(input.AsSpan(0, itemLength)));
        }

        private static CborReader CreateReader(byte[] input, int layout)
        {
            return layout == 0 ? new CborReader(input.AsSpan())
                : new CborReader(layout == 1 ? new ReadOnlySequence<byte>(input) : Helper.Fragmentize(input));
        }

        private static byte[] NestedArrays(int depth)
        {
            byte[] input = new byte[2 * depth + 3];
            input.AsSpan(0, depth).Fill(0x82);
            input[^2] = 0x18;
            input[^1] = 42;
            return input;
        }
    }
}
