using SAIB.Cbor.Util;
using Xunit;

namespace SAIB.Cbor.Tests
{

    public class ByteBufferDictionaryTests
    {
        [Theory]
        [InlineData("short1,short2")]
        [InlineData("longvalue1,longvalue2")]
        [InlineData("longvalue1,short1,longvalue2,short2")]
        public void AddTryGet(string values)
        {
            ByteBufferDictionary<string> binaryTree = new ByteBufferDictionary<string>();
            string[] valuesArray = values.Split(',');

            foreach (string value in valuesArray)
            {
                binaryTree.Add(value.AsBinarySpan(), value);
            }

            foreach (string value in valuesArray)
            {
                bool success = binaryTree.TryGetValue(value.AsBinarySpan(), out string actualValue);
                Assert.True(success);
                Assert.Equal(value, actualValue);
            }
        }

        [Fact]
        public void RawStringEqualityOperatorsMatchEquals()
        {
            RawString abc = new RawString("abc");
            RawString same = new RawString("abc");
            RawString other = new RawString("abd");

            Assert.True(abc == same);
            Assert.False(abc != same);
            Assert.False(abc == other);
            Assert.True(abc != other);
        }
    }
}
