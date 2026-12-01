using System.Reflection;

namespace SAIB.Cbor.Serialization.Conventions
{
    /// <summary>Names members in camel case: the first letter is lowercased.</summary>
    public class CamelCaseNamingConvention : INamingConvention
    {
        /// <inheritdoc />
        public string GetPropertyName(MemberInfo member)
        {
            string reflectionName = member.Name;
            if (string.IsNullOrEmpty(reflectionName) || char.IsLower(reflectionName[0]))
            {
                return reflectionName;
            }

            return char.ToLowerInvariant(reflectionName[0]) + reflectionName.Substring(1);
        }
    }
}
