using System;

namespace SAIB.Cbor.Attributes
{
    /// <summary>Skips the annotated property or field when it holds its default value.</summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class CborIgnoreIfDefaultAttribute : Attribute
    {
    }
}
