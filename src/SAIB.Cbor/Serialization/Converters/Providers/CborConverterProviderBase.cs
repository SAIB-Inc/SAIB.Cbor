using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters.Providers
{
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public abstract class CborConverterProviderBase : ICborConverterProvider
    {
        public abstract ICborConverter? GetConverter(Type type, CborOptions options);

        protected static ICborConverter CreateConverter(CborOptions options, Type converterType)
        {
            ConstructorInfo? constructorInfo = converterType.GetConstructor(new[] { typeof(CborOptions) });
            if (constructorInfo != null)
            {
                ICborConverter? converter = (ICborConverter?)Activator.CreateInstance(converterType, options);

                if (converter == null)
                {
                    throw new CborException($"Cannot instantiate {converterType}");
                }

                return converter;
            }

            constructorInfo = converterType.GetConstructor(Type.EmptyTypes);
            if (constructorInfo != null)
            {
                ICborConverter? converter = (ICborConverter?)Activator.CreateInstance(converterType);

                if (converter == null)
                {
                    throw new CborException($"Cannot instantiate {converterType}");
                }

                return converter;
            }

            throw new MissingMethodException(
                $"No suitable constructor found for converter type: '{converterType.FullName}'.");
        }

        protected static ICborConverter CreateGenericConverter(CborOptions options, Type genericType, params Type[] typeArguments)
        {
            return CreateConverter(options, genericType.MakeGenericType(typeArguments));
        }
    }
}
