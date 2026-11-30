using SAIB.Cbor.Attributes;
using Xunit;

namespace SAIB.Cbor.Tests.Issues
{
    /// <summary>
    /// [bug] deserialization failing if get only property and const/static field are used alongside #14
    /// </summary>
    /// https://github.com/dahomey-technologies/SAIB.Cbor/issues/14

    public class Issue0014
    {
        private sealed class Tree
        {
            [CborProperty("age")]
            public int Age { get; }

            [CborProperty("id")]
            private const string id = "123";

            [CborConstructor]
            public Tree(int age)
            {
                Age = age;
            }
        }

        [Fact]
        public void Read()
        {
            const string hexBuffer = "A2636167650C62696463313233";

            Tree tree = Helper.Read<Tree>(hexBuffer);

            Assert.NotNull(tree);
            Assert.Equal(12, tree.Age);
        }

        [Fact]
        public void Write()
        {
            const string hexBuffer = "A2636167650C62696463313233";

            Helper.TestWrite(new Tree(12), hexBuffer);
        }
    }
}
