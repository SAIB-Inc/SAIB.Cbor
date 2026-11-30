using SAIB.Cbor.Attributes;
using Xunit;
using System;
using System.Globalization;
using SAIB.Cbor.Serialization.Conventions;

namespace SAIB.Cbor.Tests
{
    public class CreatorMappingTests
    {
        private sealed class ObjectWithConstructor
        {
            private int id;
            private string name;

            public int Id => id;
            public string Name => name;
            public int Age { get; set; }

            public ObjectWithConstructor(int id, string name)
            {
                this.id = id;
                this.name = name;
            }
        }

        [Theory]
        [InlineData("A26249640C644E616D6563666F6F", 12, "foo", 0)]
        [InlineData("A16249640C", 12, null, 0)]
        [InlineData("A36249640C644E616D6563666F6F634167650D", 12, "foo", 13)]
        public void ConstructorByApi(string hexBuffer, int expectedId, string expectedName, int expectedAge)
        {
            CborOptions options = new CborOptions();
            options.Registry.ObjectMappingRegistry.Register<ObjectWithConstructor>(objectMapping =>
                objectMapping
                    .AutoMap()
                    .MapCreator(o => new ObjectWithConstructor(o.Id, o.Name))
            );

            ObjectWithConstructor obj = Helper.Read<ObjectWithConstructor>(hexBuffer, options);

            Assert.NotNull(obj);
            Assert.Equal(expectedId, obj.Id);
            Assert.Equal(expectedName, obj.Name);
            Assert.Equal(expectedAge, obj.Age);
        }

        private sealed class ObjectWithReadOnlyId
        {
            public int Id { get; }

            [CborConstructor]
            public ObjectWithReadOnlyId(int id)
            {
                Id = id;
            }
        }

        [Fact]
        public void ConstructorBindsIgnoringCurrentCulture()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                Assert.Equal(12, Helper.Read<ObjectWithReadOnlyId>("A16249640C").Id);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        private sealed class ObjectWithConstructor2
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public int Age { get; set; }

            [CborConstructor]
            public ObjectWithConstructor2(int id, string name)
            {
                Id = id;
                Name = name;
            }
        }

        [Theory]
        [InlineData("A26249640C644E616D6563666F6F", 12, "foo", 0)]
        [InlineData("A16249640C", 12, null, 0)]
        [InlineData("A36249640C644E616D6563666F6F634167650D", 12, "foo", 13)]
        public void ConstructorByAttribute(string hexBuffer, int expectedId, string expectedName, int expectedAge)
        {
            ObjectWithConstructor2 obj = Helper.Read<ObjectWithConstructor2>(hexBuffer);

            Assert.NotNull(obj);
            Assert.Equal(expectedId, obj.Id);
            Assert.Equal(expectedName, obj.Name);
            Assert.Equal(expectedAge, obj.Age);
        }

        private sealed class Factory
        {
            public static ObjectWithConstructor NewObjectWithConstructor(int id, string name)
            {
                return new ObjectWithConstructor(id, name);
            }
        }

        [Theory]
        [InlineData("A26249640C644E616D6563666F6F", 12, "foo", 0)]
        [InlineData("A16249640C", 12, null, 0)]
        [InlineData("A36249640C644E616D6563666F6F634167650D", 12, "foo", 13)]
        public void FactoryByApi(string hexBuffer, int expectedId, string expectedName, int expectedAge)
        {
            Func<int, string, ObjectWithConstructor> creatorFunc = (int id, string name) => Factory.NewObjectWithConstructor(id, name);

            CborOptions options = new CborOptions();
            options.Registry.ObjectMappingRegistry.Register<ObjectWithConstructor>(objectMapping =>
                objectMapping
                    .AutoMap()
                    .MapCreator(creatorFunc)
            );

            ObjectWithConstructor obj = Helper.Read<ObjectWithConstructor>(hexBuffer, options);

            Assert.NotNull(obj);
            Assert.Equal(expectedId, obj.Id);
            Assert.Equal(expectedName, obj.Name);
            Assert.Equal(expectedAge, obj.Age);
        }

        [Theory]
        [InlineData("A26249640C644E616D6563666F6F", 12, "foo", 0)]
        [InlineData("A16249640C", 12, null, 0)]
        [InlineData("A36249640C644E616D6563666F6F634167650D", 12, "foo", 13)]
        public void FactoryMethodByApi(string hexBuffer, int expectedId, string expectedName, int expectedAge)
        {
            CborOptions options = new CborOptions();
            options.Registry.ObjectMappingRegistry.Register<ObjectWithConstructor>(objectMapping =>
                objectMapping
                    .AutoMap()
                    .MapCreator(p => NewObjectWithConstructor(p.Id, p.Name))
            );

            ObjectWithConstructor obj = Helper.Read<ObjectWithConstructor>(hexBuffer, options);

            Assert.NotNull(obj);
            Assert.Equal(expectedId, obj.Id);
            Assert.Equal(expectedName, obj.Name);
            Assert.Equal(expectedAge, obj.Age);
        }

        private static ObjectWithConstructor NewObjectWithConstructor(int id, string name)
        {
            return new ObjectWithConstructor(id, name);
        }

        private interface IFoo
        {
            int Id { get; set; }
        }

        private sealed class Foo : IFoo
        {
            public int Id { get; set; }
        }

        private sealed class ObjectWithInterface
        {
            public IFoo Foo { get; set; }
        }

        [Fact]
        public void Interface()
        {
            CborOptions options = new CborOptions();
            options.Registry.ObjectMappingRegistry.Register<IFoo>(objectMapping =>
                objectMapping
                    .AutoMap()
                    .MapCreator(o => new Foo())
            );

            const string hexBuffer = "A163466F6FA16249640C";
            ObjectWithInterface obj = Helper.Read<ObjectWithInterface>(hexBuffer, options);

            Assert.NotNull(obj);
            Assert.NotNull(obj.Foo);
            Assert.IsType<Foo>(obj.Foo);
            Assert.Equal(12, obj.Foo.Id);

            Helper.TestWrite(obj, hexBuffer, null, options);
        }

        public abstract class AbstractBar
        {
            public int Id { get; set; }
        }

        public class Bar : AbstractBar
        {
        }

        public class ObjectWithAbstractClass
        {
            public AbstractBar Bar { get; set; }
        }

        [Fact]
        public void AbstractClass()
        {
            CborOptions options = new CborOptions();
            options.Registry.ObjectMappingRegistry.Register<AbstractBar>(objectMapping =>
                objectMapping
                    .AutoMap()
                    .MapCreator(o => new Bar())
            );

            const string hexBuffer = "A163426172A16249640C";
            ObjectWithAbstractClass obj = Helper.Read<ObjectWithAbstractClass>(hexBuffer, options);

            Assert.NotNull(obj);
            Assert.NotNull(obj.Bar);
            Assert.IsType<Bar>(obj.Bar);
            Assert.Equal(12, obj.Bar.Id);

            Helper.TestRead(hexBuffer, (ObjectWithAbstractClass)null, typeof(CborException));

            Helper.TestWrite(obj, hexBuffer, null, options);
        }

        public abstract class AbstractPerson
        {
            public int Id { get; set; }
        }

        [CborDiscriminator("Person")]
        public class Person : AbstractPerson
        {
            public string Name { get; set; }

            public Person(int id, string name)
            {
                Id = id;
                Name = name;
            }
        }

        [Fact]
        public void InheritedClassWithConstructor()
        {
            CborOptions options = new CborOptions();
            options.Registry.DiscriminatorConventionRegistry.RegisterType<Person>();

            const string hexBuffer = "A3625F7466506572736F6E6249640C644E616D6563466F6F";
            AbstractPerson obj = Helper.Read<AbstractPerson>(hexBuffer, options);

            Assert.NotNull(obj);
            Person person = Assert.IsType<Person>(obj);
            Assert.Equal(12, person.Id);
            Assert.Equal("Foo", person.Name);
        }
    }
}
