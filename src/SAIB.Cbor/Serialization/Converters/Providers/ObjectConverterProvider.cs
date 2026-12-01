using SAIB.Cbor.Util;
using System;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor.Serialization.Converters.Providers
{
    /// <summary>Provides converters for nullable values and for classes, interfaces and structs.</summary>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public class ObjectConverterProvider : CborConverterProviderBase
    {
        /// <inheritdoc />
        public override ICborConverter? GetConverter(Type type, CborOptions options)
        {
            Type? nullableUnderlyingType = Nullable.GetUnderlyingType(type);

            if (nullableUnderlyingType != null)
            {
                return CreateGenericConverter(options, typeof(NullableConverter<>), nullableUnderlyingType);
            }

            if (type.IsClass || type.IsInterface || type.IsStruct())
            {
                return CreateGenericConverter(options, typeof(ObjectConverter<>), type);
            }

            return null;
        }
    }
}
