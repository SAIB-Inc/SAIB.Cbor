using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Holds the object mappings, creating the default mapping of a type when none is registered.</summary>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public class ObjectMappingRegistry
    {
        private readonly ConcurrentDictionary<Type, IObjectMapping> _objectMappings
            = new ConcurrentDictionary<Type, IObjectMapping>();
        private readonly SerializationRegistry _registry;
        private readonly CborOptions _options;

        /// <summary>Creates the registry.</summary>
        /// <param name="registry">The serialization registry that owns this registry.</param>
        /// <param name="options">The options in use.</param>
        public ObjectMappingRegistry(SerializationRegistry registry, CborOptions options)
        {
            _registry = registry;
            _options = options;
        }

        /// <summary>Registers an object mapping, replacing the one registered for the same type.</summary>
        /// <param name="objectMapping">The mapping to register.</param>
        public void Register(IObjectMapping objectMapping)
        {
            _objectMappings.AddOrUpdate(objectMapping.ObjectType, objectMapping,
                (type, existingObjectMapping) => objectMapping);

            if (objectMapping.Discriminator != null)
            {
                _registry.DiscriminatorConventionRegistry.RegisterType(objectMapping.ObjectType);
            }
        }

        /// <summary>Registers an empty object mapping for type T.</summary>
        /// <typeparam name="T">The type to map.</typeparam>
        public void Register<T>()
        {
            ObjectMapping<T> objectMapping = new ObjectMapping<T>(_registry, _options);
            Register(objectMapping);
        }

        /// <summary>Registers an object mapping for type T and fills it with an initializer.</summary>
        /// <typeparam name="T">The type to map.</typeparam>
        /// <param name="initializer">The action that fills the mapping.</param>
        public void Register<T>(Action<ObjectMapping<T>> initializer)
        {
            ObjectMapping<T> objectMapping = new ObjectMapping<T>(_registry, _options);
            initializer(objectMapping);
            Register(objectMapping);
        }

        /// <summary>Gets the object mapping of type T.</summary>
        /// <typeparam name="T">The type to map.</typeparam>
        /// <returns>The registered mapping, or a new mapping that is filled automatically.</returns>
        public IObjectMapping Lookup<T>()
        {
            return Lookup(typeof(T));
        }

        /// <summary>Gets the object mapping of a type.</summary>
        /// <param name="type">The type to map.</param>
        /// <returns>The registered mapping, or a new mapping that is filled automatically.</returns>
        public IObjectMapping Lookup(Type type)
        {
            return _objectMappings.GetOrAdd(type, t => CreateDefaultObjectMapping(type));
        }

        private IObjectMapping CreateDefaultObjectMapping(Type type)
        {
            Type objectMappingType = typeof(ObjectMapping<>).MakeGenericType(type);

            IObjectMapping? objectMapping =
                (IObjectMapping?)Activator.CreateInstance(objectMappingType, _registry, _options);

            if (objectMapping == null)
            {
                throw new CborException($"Cannot instantiate {objectMappingType}");
            }

            objectMapping.AutoMap();

            return objectMapping;
        }
    }
}
