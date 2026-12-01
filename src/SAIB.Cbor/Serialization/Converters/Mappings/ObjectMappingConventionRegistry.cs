using System;
using System.Collections.Concurrent;
using System.Linq;
namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Finds the object mapping convention of a type, asking the registered providers.</summary>
    public class ObjectMappingConventionRegistry
    {
        private readonly ConcurrentDictionary<Type, IObjectMappingConvention> _conventions = new ConcurrentDictionary<Type, IObjectMappingConvention>();
        private readonly ConcurrentStack<IObjectMappingConventionProvider> _providers = new ConcurrentStack<IObjectMappingConventionProvider>();

        /// <summary>Creates the registry with the default providers.</summary>
        public ObjectMappingConventionRegistry()
        {
            // order matters. It's in reverse order of how they'll get consumed
            RegisterProvider(new DefaultObjectMappingConventionProvider());
            RegisterProvider(new AnonymousObjectMappingConventionProvider());
        }

        /// <summary>
        /// Gets the object mapping convention for the specified <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns>
        /// The object mapping convention.
        /// </returns>
        public IObjectMappingConvention Lookup<T>()
        {
            return Lookup(typeof(T));
        }

        /// <summary>
        /// Gets the object mapping convention for the specified <paramref name="type" />.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>
        /// The convention.
        /// </returns>
        public IObjectMappingConvention Lookup(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);

            if (type.IsGenericType && type.ContainsGenericParameters)
            {
                throw new ArgumentException(
                    $"Generic type {type.FullName} has unassigned type parameters.",
                    nameof(type));
            }

            return _conventions.GetOrAdd(type, CreateConvention);
        }

        /// <summary>
        /// Registers the convention
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="convention">The convention.</param>
        public bool RegisterConvention(Type type, IObjectMappingConvention convention)
        {
            return _conventions.TryAdd(type, convention);
        }

        /// <summary>
        /// Registers the object mapping convention provider. This behaves like a stack, so the 
        /// last convention registered is the first convention consulted.
        /// </summary>
        /// <param name="provider">The object mapping convention provider.</param>
        public void RegisterProvider(IObjectMappingConventionProvider provider)
        {
            ArgumentNullException.ThrowIfNull(provider);

            _providers.Push(provider);
        }

        private IObjectMappingConvention CreateConvention(Type type)
        {
            IObjectMappingConvention? convention = _providers
                .Select(provider => provider.GetConvention(type))
                .FirstOrDefault(provider => provider != null);

            if (convention == null)
            {
                throw new CborException($"No convention found for type {type.FullName}.");
            }

            return convention;
        }
    }
}
