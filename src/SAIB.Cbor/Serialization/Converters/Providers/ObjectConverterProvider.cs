using SAIB.Cbor.Util;
using System;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor.Serialization.Converters.Providers
{
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public class ObjectConverterProvider : CborConverterProviderBase
    {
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
