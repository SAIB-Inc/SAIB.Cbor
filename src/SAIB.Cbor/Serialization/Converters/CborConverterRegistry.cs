using SAIB.Cbor.Serialization.Converters.Providers;
using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Finds and caches the converter for each type, asking the registered converter providers.</summary>
    public class CborConverterRegistry
    {
        private readonly CborOptions _options;
        private readonly ConcurrentDictionary<Type, ICborConverter> _converters = new ConcurrentDictionary<Type, ICborConverter>();
        private readonly ConcurrentStack<ICborConverterProvider> _providers = new ConcurrentStack<ICborConverterProvider>();

        /// <summary>Creates the registry with the default converter providers.</summary>
        /// <param name="options">The options the converters are created for.</param>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public CborConverterRegistry(CborOptions options)
        {
            _options = options;

            // order matters. It's in reverse order of how they'll get consumed
            RegisterConverterProvider(new ObjectConverterProvider());
            RegisterConverterProvider(new TupleConverterProvider());
            RegisterConverterProvider(new CollectionConverterProvider());
            RegisterConverterProvider(new PrimitiveConverterProvider());
            RegisterConverterProvider(new ByAttributeConverterProvider());
        }

        /// <summary>
        /// Gets the converter for the specified <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns>
        /// The converter.
        /// </returns>
        public ICborConverter<T> Lookup<T>()
        {
            return (ICborConverter<T>)Lookup(typeof(T));
        }

        /// <summary>
        /// Gets the converter for the specified <paramref name="type" />.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>
        /// The converter.
        /// </returns>
        public ICborConverter Lookup(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);

            if (type.IsGenericType && type.ContainsGenericParameters)
            {
                throw new ArgumentException(
                    $"Generic type {type.FullName} has unassigned type parameters.",
                    nameof(type));
            }

            return _converters.GetOrAdd(type, CreateConverter);
        }

        /// <summary>
        /// Registers the converter.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="converter">The converter.</param>
        public bool RegisterConverter(Type type, ICborConverter converter)
        {
            return _converters.TryAdd(type, converter);
        }

        /// <summary>
        /// Registers the converter provider. This behaves like a stack, so the 
        /// last provider registered is the first provider consulted.
        /// </summary>
        /// <param name="converterProvider">The converter provider.</param>
        public void RegisterConverterProvider(ICborConverterProvider converterProvider)
        {
            ArgumentNullException.ThrowIfNull(converterProvider);

            _providers.Push(converterProvider);
        }

        /// <summary>Removes every cached converter, so that converters are looked up again.</summary>
        public void Reset()
        {
            _converters.Clear();
        }

        private ICborConverter CreateConverter(Type type)
        {
            ICborConverter? converter = _providers
                .Select(provider => provider.GetConverter(type, _options))
                .FirstOrDefault(provider => provider != null);

            if (converter == null)
            {
                throw new CborException($"No converter found for type {type.FullName}.");
            }

            return converter;
        }
    }
}
