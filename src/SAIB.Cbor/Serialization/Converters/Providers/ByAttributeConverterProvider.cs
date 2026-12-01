using SAIB.Cbor.Attributes;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters.Providers
{
    /// <summary>Provides the converter named by a <see cref="CborConverterAttribute"/> on the type.</summary>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public class ByAttributeConverterProvider : CborConverterProviderBase
    {
        /// <inheritdoc />
        public override ICborConverter? GetConverter(Type type, CborOptions options)
        {
            CborConverterAttribute? converterAttribute = type.GetCustomAttribute<CborConverterAttribute>();
            if (converterAttribute != null)
            {
                return CreateConverter(options, converterAttribute.ConverterType);
            }

            return null;
        }
    }
}
