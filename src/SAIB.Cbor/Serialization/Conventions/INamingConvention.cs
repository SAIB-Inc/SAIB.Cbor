using System.Reflection;

namespace SAIB.Cbor.Serialization.Conventions
{
    /// <summary>Decides the name under which a member is serialized.</summary>
    public interface INamingConvention
    {
        /// <summary>Gets the serialized name of a member.</summary>
        /// <param name="member">The member to name.</param>
        /// <returns>The name used in CBOR.</returns>
        string GetPropertyName(MemberInfo member);
    }
}
