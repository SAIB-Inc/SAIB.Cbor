using SAIB.Cbor;
using SAIB.Cbor.Serialization;
using Xunit;
using System;
using System.Globalization;
using System.Buffers;
using System.IO;
using System.IO.Pipelines;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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
        [InlineData("7F6166616F616FFF", "foo", null)]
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

        [Theory]
        [InlineData("4161", CborDataItemType.ByteString, 0)]
        [InlineData("5F4161FF", CborDataItemType.ByteString, 0)]
        [InlineData("6161", CborDataItemType.String, 0)]
        [InlineData("7F6161FF", CborDataItemType.String, 0)]
        [InlineData("820102", CborDataItemType.Array, 0)]
        [InlineData("D8189F0102FF", CborDataItemType.Array, 2)]
        [InlineData("A10102", CborDataItemType.Map, 0)]
        public void ItemTypeSurvivesRawLookahead(string hex, CborDataItemType type, int tagLength)
        {
            byte[] wire = hex.HexToBytes();
            var reader = new CborReader((hex + "182A").HexToBytes());
            Assert.Equal(type, reader.GetCurrentDataItemType());
            // The type peek consumes the tag, but caches the enclosed item's header.
            ReadOnlySpan<byte> item = wire.AsSpan(tagLength);
            Assert.True(reader.ReadDataItem(advance: false).SequenceEqual(item));
            Assert.Equal(tagLength + 1, reader.GetBookmark().currentPos);
            Assert.Equal(type, reader.GetCurrentDataItemType());
            if (type == CborDataItemType.String)
                Assert.Equal("a", reader.ReadString());
            else if (type == CborDataItemType.ByteString)
                Assert.True(reader.ReadByteString().SequenceEqual("a"u8));
            else
                Assert.True(reader.ReadDataItem().SequenceEqual(item));
            AssertStringEnd(ref reader, wire.Length);
        }

        public static TheoryData<string, string, string, bool> DefiniteText()
        {
            using var fixture = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "definite-text.json")));
            var rows = new TheoryData<string, string, string, bool>();
            foreach (var row in fixture.RootElement.GetProperty("vectors").EnumerateArray())
            {
                string id = row.GetProperty("id").GetString()!;
                string hex = CheckStringHash(row);
                string value = row.GetProperty("value").GetString();
                rows.Add(id, hex, value, false);
                rows.Add(id, hex, value, true);
            }
            return rows;
        }

        [Theory]
        [MemberData(nameof(DefiniteText))]
        public void ReadDefiniteText(string id, string hex, string value, bool raw)
        {
            // A preceding item and a two-byte tag separate header and payload offsets.
            byte[] input = ("00D801" + hex + "182A").HexToBytes();
            for (int layout = 0; layout < 3; layout++)
            {
                int currentLayout = layout;
                void Read()
                {
                    var reader = CreateReader(input, currentLayout);
                    Assert.Equal(0, reader.ReadInt32());
                    if (raw)
                    {
                        ReadOnlySpan<byte> bytes = reader.ReadRawString();
                        if (value != null)
                            Assert.True(bytes.SequenceEqual(System.Text.Encoding.UTF8.GetBytes(value)), id);
                    }
                    else
                    {
                        string text = reader.ReadString();
                        if (value != null)
                            Assert.Equal(value, text);
                    }
                    AssertStringEnd(ref reader, input.Length - 2);
                }

                if (value is null)
                {
                    var error = Assert.Throws<CborException>(Read);
                    Assert.Equal(3, error.Offset);
                    Assert.Contains("Invalid UTF-8", error.Message);
                }
                else
                {
                    Read();
                }
            }
        }

        [Theory]
        [InlineData("char", "780180")]
        [InlineData("half", "623180")]
        [InlineData("single", "623180")]
        [InlineData("double", "623180")]
        [InlineData("decimal", "623180")]
        public void ReadDefiniteTextAsScalarRejectsMalformed(string path, string hex)
        {
            byte[] input = ("00" + hex).HexToBytes();
            for (int layout = 0; layout < 3; layout++)
            {
                int currentLayout = layout;
                var error = Assert.Throws<CborException>(() =>
                {
                    var reader = CreateReader(input, currentLayout);
                    Assert.Equal(0, reader.ReadInt32());
                    switch (path)
                    {
                        case "char": _ = reader.ReadChar(); break;
                        case "half": _ = reader.ReadHalf(); break;
                        case "single": _ = reader.ReadSingle(); break;
                        case "double": _ = reader.ReadDouble(); break;
                        case "decimal": _ = reader.ReadDecimal(); break;
                        default: throw new ArgumentOutOfRangeException(nameof(path));
                    }
                });
                Assert.Equal(1, error.Offset);
                Assert.Contains("Invalid UTF-8", error.Message);
            }
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public async Task ReadDefiniteTextThroughPipeRejectsMalformed(bool completed, bool fragmented)
        {
            var pipe = new Pipe();
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            try
            {
                byte[] input = "780180".HexToBytes();
                int initialLength = fragmented ? input.Length - 1 : input.Length;
                await pipe.Writer.WriteAsync(input.AsMemory(0, initialLength), deadline.Token);
                if (completed)
                    await pipe.Writer.CompleteAsync();

                // Bound the wait if the reader wrongly retries after receiving the invalid byte.
                deadline.CancelAfter(TimeSpan.FromSeconds(2));
                var read = Cbor.ReadNextItemAsync<string>(pipe.Reader, cancellationToken: deadline.Token);
                if (fragmented)
                {
                    Assert.False(read.IsCompleted);
                    await pipe.Writer.WriteAsync(input.AsMemory(initialLength), deadline.Token);
                }

                var error = await Assert.ThrowsAsync<CborException>(async () => await read);
                Assert.Equal(0, error.Offset);
                Assert.Contains("Invalid UTF-8 in definite-length text string", error.Message);

                if (!completed)
                {
                    Assert.True(pipe.Reader.TryRead(out ReadResult retry), "The rejected item should still be readable with the writer open.");
                    byte[] unread = retry.Buffer.ToArray();
                    pipe.Reader.AdvanceTo(retry.Buffer.End);
                    Assert.Equal(input, unread);
                }
            }
            finally
            {
                await pipe.Writer.CompleteAsync();
                await pipe.Reader.CompleteAsync();
            }
        }

        [Fact]
        public async Task ReadDefiniteTextThroughPipeWaitsForShortPayload()
        {
            var pipe = new Pipe();
            var token = TestContext.Current.CancellationToken;
            try
            {
                // Flush a four-byte scalar missing its last byte before starting the read.
                await pipe.Writer.WriteAsync("64F09F98".HexToBytes(), token);
                var read = Cbor.ReadNextItemAsync<string>(pipe.Reader, cancellationToken: token);
                bool pending = !read.IsCompleted;
                await pipe.Writer.WriteAsync("80".HexToBytes(), token);
                await pipe.Writer.CompleteAsync();

                Assert.Equal("😀", await read);
                Assert.True(pending);
            }
            finally
            {
                await pipe.Writer.CompleteAsync();
                await pipe.Reader.CompleteAsync();
            }
        }

        [Theory]
        [InlineData("780180")]
        [InlineData("64F09F9880")]
        [InlineData("60")]
        public void DefiniteTextStructuralPathsDoNotValidateThePayload(string hex)
        {
            byte[] input = (hex + "182A").HexToBytes();
            int itemLength = input.Length - 2;
            AssertDefaultReadAndSkip(input, itemLength);
            for (int layout = 0; layout < 3; layout++)
            {
                var reader = CreateReader(input, layout);
                Assert.Equal(CborDataItemType.String, reader.GetCurrentDataItemType());
                reader.SkipDataItem(maxDepth: 1);
                AssertStringEnd(ref reader, itemLength);
            }
        }

        [Fact]
        public void DefiniteTextDeferredReadValidatesAfterLookahead()
        {
            byte[] input = "A100780180182A".HexToBytes();
            var parent = CreateReader(input, 0);
            parent.ReadBeginMap();
            Assert.Equal(1, parent.ReadSize());
            Assert.Equal(0, parent.ReadInt32());
            Assert.Equal(CborDataItemType.String, parent.GetCurrentDataItemType());
            byte[] slice = parent.ReadDataItem(advance: false).ToArray();
            Assert.Equal(CborDataItemType.String, parent.GetCurrentDataItemType());
            Assert.True(parent.ReadDataItem().SequenceEqual(slice));
            AssertStringEnd(ref parent, input.Length - 2);

            var error = Assert.Throws<CborException>(() =>
            {
                var deferred = CreateReader(slice, 0);
                Assert.Equal(CborDataItemType.String, deferred.GetCurrentDataItemType());
                _ = deferred.ReadString();
            });
            Assert.Equal(0, error.Offset);
            Assert.Contains("Invalid UTF-8", error.Message);
        }

        [Fact]
        public void DefiniteByteStringDoesNotValidateOpaqueBytesAsText()
        {
            byte[] input = "42C080182A".HexToBytes();
            for (int layout = 0; layout < 3; layout++)
            {
                var reader = CreateReader(input, layout);
                Assert.True(reader.ReadByteString().SequenceEqual(input.AsSpan(1, 2)));
                AssertStringEnd(ref reader, 3);
            }
        }

        public static TheoryData<string, string, bool, string, int, int> ValidIndefiniteStrings()
        {
            var rows = new TheoryData<string, string, bool, string, int, int>();
            using var fixture = LoadIndefiniteStrings();
            foreach (JsonElement row in fixture.RootElement.GetProperty("vectors").EnumerateArray())
            {
                if (!row.TryGetProperty("value", out JsonElement value))
                    continue;
                rows.Add(row.GetProperty("id").GetString()!, CheckStringHash(row), row.GetProperty("text").GetBoolean(),
                    value.GetString()!, row.GetProperty("wireLength").GetInt32(), row.GetProperty("definiteLength").GetInt32());
            }
            return rows;
        }

        public static TheoryData<string, string, bool, int, string> InvalidIndefiniteStrings()
        {
            var rows = new TheoryData<string, string, bool, int, string>();
            using var fixture = LoadIndefiniteStrings();
            foreach (JsonElement row in fixture.RootElement.GetProperty("vectors").EnumerateArray())
            {
                if (!row.TryGetProperty("offset", out JsonElement offset))
                    continue;
                string id = row.GetProperty("id").GetString()!;
                string hex = CheckStringHash(row);
                bool text = row.GetProperty("text").GetBoolean();
                foreach (string path in new[] { "span", "value", "skip", "limited-skip", "raw", "raw-peek", "type-peek" })
                    rows.Add(id, hex, text, offset.GetInt32(), path);
                if (!text)
                    rows.Add(id, hex, false, offset.GetInt32(), "byte-sequence");
            }
            return rows;
        }

        [Theory]
        [MemberData(nameof(ValidIndefiniteStrings))]
        public void IndefiniteStringReadAndCount(string id, string hex, bool text, string value, int wireLength, int definiteLength)
        {
            byte[] input = (hex + "182A").HexToBytes();
            byte[] expected = text ? System.Text.Encoding.UTF8.GetBytes(value) : value.HexToBytes();
            var counter = new Util.CountingBufferWriter();
            for (int layout = 0; layout < 3; layout++)
            {
                var reader = CreateReader(input, layout);
                Assert.True((text ? reader.ReadRawString() : reader.ReadByteString()).SequenceEqual(expected), id);
                AssertStringEnd(ref reader, wireLength);

                reader = CreateReader(input, layout);
                counter.Reset();
                var writer = new CborWriter(counter);
                if (text)
                {
                    string decoded = reader.ReadString()!;
                    Assert.Equal(value, decoded);
                    writer.WriteString(decoded);
                }
                else
                {
                    byte[] decoded = reader.ReadByteStringToArray();
                    Assert.Equal(expected, decoded);
                    writer.WriteByteString(decoded);
                }
                Assert.Equal(definiteLength, counter.WrittenCount);
                AssertStringEnd(ref reader, wireLength);

                if (!text)
                {
                    reader = CreateReader(input, layout);
                    Assert.Equal(expected, reader.ReadByteStringSequence().ToArray());
                    AssertStringEnd(ref reader, wireLength);
                }
            }
        }

        [Theory]
        [MemberData(nameof(ValidIndefiniteStrings))]
        public void IndefiniteStringSkipSliceAndPeek(string id, string hex, bool text, string value, int wireLength, int definiteLength)
        {
            byte[] input = (hex + "182A").HexToBytes();
            AssertDefaultReadAndSkip(input, wireLength);
            for (int layout = 0; layout < 3; layout++)
            {
                var reader = CreateReader(input, layout);
                reader.SkipDataItem(maxDepth: 1);
                AssertStringEnd(ref reader, wireLength);
                reader = CreateReader(input, layout);
                Assert.Equal(text ? CborDataItemType.String : CborDataItemType.ByteString, reader.GetCurrentDataItemType());
                Assert.Equal(1, reader.GetBookmark().currentPos);
                if (text)
                    Assert.Equal(value, reader.ReadString());
                else
                    Assert.True(reader.ReadByteString().SequenceEqual(value.HexToBytes()), id);
                AssertStringEnd(ref reader, wireLength);
            }

            // Slice one wire item lazily from a parent, then decode the detached slice.
            byte[] nested = ("82" + hex + "182A").HexToBytes();
            var parent = new CborReader(nested);
            parent.ReadBeginArray();
            Assert.Equal(2, parent.ReadSize());
            ReadOnlySpan<byte> slice = parent.ReadDataItem(advance: false);
            Assert.True(slice.SequenceEqual(input.AsSpan(0, wireLength)), id);
            Assert.Equal(1, parent.GetBookmark().currentPos);
            Assert.True(parent.ReadDataItem().SequenceEqual(slice), id);
            AssertStringEnd(ref parent, 1 + wireLength);
            var lazy = new CborReader(slice);
            var counter = new Util.CountingBufferWriter();
            var writer = new CborWriter(counter);
            if (text)
                writer.WriteString(lazy.ReadString());
            else
                writer.WriteByteString(lazy.ReadByteString());
            Assert.Equal(definiteLength, counter.WrittenCount);
            Assert.False(lazy.DataAvailable);
        }

        [Theory]
        [MemberData(nameof(InvalidIndefiniteStrings))]
        public void IndefiniteStringRejectsBadChunks(string id, string hex, bool text, int offset, string path)
        {
            byte[] input = hex.HexToBytes();
            for (int layout = 0; layout < (path is "raw" or "raw-peek" ? 1 : 3); layout++)
            {
                int currentLayout = layout;
                var error = Assert.Throws<CborException>(() =>
                {
                    var reader = CreateReader(input, currentLayout);
                    switch (path)
                    {
                        case "span": _ = text ? reader.ReadRawString() : reader.ReadByteString(); break;
                        case "value":
                            if (text) _ = reader.ReadString();
                            else _ = reader.ReadByteStringToArray();
                            break;
                        case "skip": reader.SkipDataItem(); break;
                        case "limited-skip": reader.SkipDataItem(maxDepth: 1); break;
                        case "raw": _ = reader.ReadDataItem(); break;
                        case "raw-peek": _ = reader.ReadDataItem(advance: false); break;
                        case "type-peek": _ = reader.GetCurrentDataItemType(); break;
                        case "byte-sequence": _ = reader.ReadByteStringSequence(); break;
                        default: throw new ArgumentOutOfRangeException(nameof(path));
                    }
                });
                Assert.True(error.Offset == offset, $"{id}/{path}/{layout}: expected offset {offset}, got {error.Message}");
            }
        }

        [Fact]
        public void IndefiniteStringCanBeReadAsCharOrNumber()
        {
            using var fixture = LoadIndefiniteStrings();
            foreach (JsonElement row in fixture.RootElement.GetProperty("vectors").EnumerateArray())
            {
                string id = row.GetProperty("id").GetString()!;
                if (id is "text-char" or "text-number")
                {
                    string value = row.GetProperty("value").GetString()!;
                    byte[] input = CheckStringHash(row).HexToBytes();
                    if (id == "text-char")
                        Helper.TestRead(nameof(CborReader.ReadChar), Convert.ToHexString(input), value[0], null);
                    else
                    {
                        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
                        string hex = Convert.ToHexString(input);
                        Helper.TestRead(nameof(CborReader.ReadHalf), hex, (Half)(float)number, null);
                        Helper.TestRead(nameof(CborReader.ReadSingle), hex, (float)number, null);
                        Helper.TestRead(nameof(CborReader.ReadDouble), hex, (double)number, null);
                        Helper.TestRead(nameof(CborReader.ReadDecimal), hex, number, null);
                    }
                }
            }
        }

        private static JsonDocument LoadIndefiniteStrings() => JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "indefinite-strings.json")));

        private static string CheckStringHash(JsonElement row)
        {
            string hex = row.GetProperty("hex").GetString()!;
            Assert.Equal(row.GetProperty("sha256").GetString(), Convert.ToHexString(SHA256.HashData(hex.HexToBytes())).ToLowerInvariant());
            return hex;
        }

        private static void AssertStringEnd(ref CborReader reader, int wireLength)
        {
            Assert.Equal(wireLength, reader.GetBookmark().currentPos);
            Assert.Equal(42, reader.ReadInt32());
            Assert.False(reader.DataAvailable);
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
