using System.Reflection;

namespace SAIB.Cbor.Serialization.Conventions;

/// <summary>Names members in uppercase kebab case, such as <c>MY-MEMBER</c>.</summary>
public class UpperKebabCaseNamingConvention : INamingConvention
{
    /// <inheritdoc />
    public string GetPropertyName(MemberInfo member)
    {
        return NamingConventionExtensions.GetPropertyName(member.Name, (byte)'-', true);
    }
}
