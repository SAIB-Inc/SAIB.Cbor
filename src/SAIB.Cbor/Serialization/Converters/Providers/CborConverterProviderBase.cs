using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters.Providers
{
    /// <summary>The base class of converter providers, with helpers that create converters.</summary>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public abstract class CborConverterProviderBase : ICborConverterProvider
    {
        /// <inheritdoc />
        public abstract ICborConverter? GetConverter(Type type, CborOptions options);

        /// <summary>Creates a converter from its type, using a constructor that takes the options, or else a parameterless constructor.</summary>
        /// <param name="options">The options passed to the converter.</param>
        /// <param name="converterType">The type of the converter.</param>
        /// <returns>The new converter.</returns>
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

        /// <summary>Creates a converter from a generic type definition and its type arguments.</summary>
        /// <param name="options">The options passed to the converter.</param>
        /// <param name="genericType">The generic type definition of the converter.</param>
        /// <param name="typeArguments">The type arguments to close the type with.</param>
        /// <returns>The new converter.</returns>
        protected static ICborConverter CreateGenericConverter(CborOptions options, Type genericType, params Type[] typeArguments)
        {
            return CreateConverter(options, genericType.MakeGenericType(typeArguments));
        }
    }
}
