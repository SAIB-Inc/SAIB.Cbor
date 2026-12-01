using System.Reflection;

namespace SAIB.Cbor.Serialization.Conventions;

/// <summary>Names members in uppercase snake case, such as <c>MY_MEMBER</c>.</summary>
public class UpperSnakeCaseNamingConvention : INamingConvention
{
    /// <inheritdoc />
    public string GetPropertyName(MemberInfo member)
    {
        return NamingConventionExtensions.GetPropertyName(member.Name, (byte)'_', true);
    }
}
