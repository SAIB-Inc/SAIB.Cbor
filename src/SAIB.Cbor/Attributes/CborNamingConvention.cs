using System;

namespace SAIB.Cbor.Attributes
{
    /// <summary>Specifies the naming convention applied to the member names of the annotated class.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class CborNamingConventionAttribute : Attribute
    {
        /// <summary>Creates the attribute with the naming convention type to use.</summary>
        /// <param name="namingConventionType">The type of the naming convention.</param>
        public CborNamingConventionAttribute(Type namingConventionType)
        {
            NamingConventionType = namingConventionType;
        }

        /// <summary>The type of the naming convention.</summary>
        public Type NamingConventionType { get; set; }
    }
}
