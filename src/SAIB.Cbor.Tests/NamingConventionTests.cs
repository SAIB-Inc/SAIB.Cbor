using System.Globalization;
using System.Linq;
using SAIB.Cbor.Serialization.Conventions;
using Xunit;

namespace SAIB.Cbor.Tests;

public class NamingConventionTests
{
    private sealed class TestObject
    {
        public string FooBar { get; set; }
        public string fooBar { get; set; }
        public string FooBAR { get; set; }
        public string FooBARFoo { get; set; }
        public string Foo { get; set; }
        public string foo { get; set; }
        public string Id { get; set; }
        public string id { get; set; }
    }

    [Theory]
    [InlineData("FooBar", "fooBar")]
    [InlineData("fooBar", "fooBar")]
    [InlineData("Foo", "foo")]
    [InlineData("foo", "foo")]
    public void CamelCase(string srcName, string expectedName)
    {
        var memberInfo = typeof(TestObject).GetMember(srcName).Single();
        string actualName = new CamelCaseNamingConvention().GetPropertyName(memberInfo);
        Assert.Equal(expectedName, actualName);
    }

    [Theory]
    [InlineData("FooBar", "foo_bar")]
    [InlineData("fooBar", "foo_bar")]
    [InlineData("FooBAR", "foo_bar")]
    [InlineData("FooBARFoo", "foo_bar_foo")]
    [InlineData("Foo", "foo")]
    [InlineData("foo", "foo")]
    public void SnakeCase(string srcName, string expectedName)
    {
        var memberInfo = typeof(TestObject).GetMember(srcName).Single();
        string actualName = new SnakeCaseNamingConvention().GetPropertyName(memberInfo);
        Assert.Equal(expectedName, actualName);
    }

    [Theory]
    [InlineData("FooBar", "FOO_BAR")]
    [InlineData("fooBar", "FOO_BAR")]
    [InlineData("FooBAR", "FOO_BAR")]
    [InlineData("FooBARFoo", "FOO_BAR_FOO")]
    [InlineData("Foo", "FOO")]
    [InlineData("foo", "FOO")]
    public void UpperSnakeCase(string srcName, string expectedName)
    {
        var memberInfo = typeof(TestObject).GetMember(srcName).Single();
        string actualName = new UpperSnakeCaseNamingConvention().GetPropertyName(memberInfo);
        Assert.Equal(expectedName, actualName);
    }

    [Theory]
    [InlineData("FooBar", "foo-bar")]
    [InlineData("fooBar", "foo-bar")]
    [InlineData("FooBAR", "foo-bar")]
    [InlineData("FooBARFoo", "foo-bar-foo")]
    [InlineData("Foo", "foo")]
    [InlineData("foo", "foo")]
    public void KebabCase(string srcName, string expectedName)
    {
        var memberInfo = typeof(TestObject).GetMember(srcName).Single();
        string actualName = new KebabCaseNamingConvention().GetPropertyName(memberInfo);
        Assert.Equal(expectedName, actualName);
    }

    [Theory]
    [InlineData("FooBar", "FOO-BAR")]
    [InlineData("fooBar", "FOO-BAR")]
    [InlineData("FooBAR", "FOO-BAR")]
    [InlineData("FooBARFoo", "FOO-BAR-FOO")]
    [InlineData("Foo", "FOO")]
    [InlineData("foo", "FOO")]
    public void UpperKebabCase(string srcName, string expectedName)
    {
        var memberInfo = typeof(TestObject).GetMember(srcName).Single();
        string actualName = new UpperKebabCaseNamingConvention().GetPropertyName(memberInfo);
        Assert.Equal(expectedName, actualName);
    }

    [Theory]
    [InlineData("FooBar", "foobar")]
    [InlineData("fooBar", "foobar")]
    [InlineData("FooBAR", "foobar")]
    [InlineData("FooBARFoo", "foobarfoo")]
    [InlineData("Foo", "foo")]
    [InlineData("foo", "foo")]
    public void LowerCase(string srcName, string expectedName)
    {
        var memberInfo = typeof(TestObject).GetMember(srcName).Single();
        string actualName = new LowerCaseNamingConvention().GetPropertyName(memberInfo);
        Assert.Equal(expectedName, actualName);
    }

    [Theory]
    [InlineData("FooBar", "FOOBAR")]
    [InlineData("fooBar", "FOOBAR")]
    [InlineData("FooBAR", "FOOBAR")]
    [InlineData("FooBARFoo", "FOOBARFOO")]
    [InlineData("Foo", "FOO")]
    [InlineData("foo", "FOO")]
    public void UpperCase(string srcName, string expectedName)
    {
        var memberInfo = typeof(TestObject).GetMember(srcName).Single();
        string actualName = new UpperCaseNamingConvention().GetPropertyName(memberInfo);
        Assert.Equal(expectedName, actualName);
    }

    [Fact]
    public void LowerAndUpperCaseIgnoreCurrentCulture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            Assert.Equal("id", new LowerCaseNamingConvention().GetPropertyName(typeof(TestObject).GetMember("Id").Single()));
            Assert.Equal("ID", new UpperCaseNamingConvention().GetPropertyName(typeof(TestObject).GetMember("id").Single()));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
