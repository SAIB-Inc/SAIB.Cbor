using System;
using System.Collections.Generic;
using System.Text;

namespace SAIB.Cbor.Attributes
{
    /// <summary>Excludes the annotated property or field from serialization and deserialization.</summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class CborIgnoreAttribute : Attribute
    {
    }
}
