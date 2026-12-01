using System.Reflection;

namespace SAIB.Cbor.Serialization.Conventions;

/// <summary>Names members in lowercase snake case, such as <c>my_member</c>.</summary>
public class SnakeCaseNamingConvention : INamingConvention
{
    /// <inheritdoc />
    public string GetPropertyName(MemberInfo member)
    {
        return NamingConventionExtensions.GetPropertyName(member.Name, (byte)'_');
    }
}
