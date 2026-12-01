using System;
using System.Collections.Generic;
using System.Text;

namespace SAIB.Cbor.Attributes
{
    /// <summary>Specifies the converter used for the annotated type, property or field.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface | AttributeTargets.Enum | AttributeTargets.Property | AttributeTargets.Field)]
    public class CborConverterAttribute : Attribute
    {
        /// <summary>The type of the converter.</summary>
        public Type ConverterType { get; }

        /// <summary>Creates the attribute with the converter type to use.</summary>
        /// <param name="converterType">The type of the converter.</param>
        public CborConverterAttribute(Type converterType)
        {
            ConverterType = converterType;
        }
    }
}
