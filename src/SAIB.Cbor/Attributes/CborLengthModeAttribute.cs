using System;

namespace SAIB.Cbor.Attributes
{
    /// <summary>Sets the length mode used to write the annotated class, property or field.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field)]
    public class CborLengthModeAttribute : Attribute
    {
        /// <summary>The length mode to use.</summary>
        public LengthMode LengthMode { get; set; }
    }
}
