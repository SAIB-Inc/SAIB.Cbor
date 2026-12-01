using System.Reflection;

namespace SAIB.Cbor.Serialization.Conventions;

/// <summary>Names members in lowercase kebab case, such as <c>my-member</c>.</summary>
public class KebabCaseNamingConvention : INamingConvention
{
    /// <inheritdoc />
    public string GetPropertyName(MemberInfo member)
    {
        return NamingConventionExtensions.GetPropertyName(member.Name, (byte)'-');
    }
}
