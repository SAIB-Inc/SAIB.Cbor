using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace SAIB.Cbor.Serialization.Conventions
{
    /// <summary>Holds the discriminator conventions and finds the one that handles a type.</summary>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    public class DiscriminatorConventionRegistry
    {
        private readonly SerializationRegistry _serializationRegistry;
        private readonly ConcurrentStack<IDiscriminatorConvention> _conventions = new ConcurrentStack<IDiscriminatorConvention>();
        private readonly ConcurrentDictionary<Type, IDiscriminatorConvention?> _conventionsByType = new ConcurrentDictionary<Type, IDiscriminatorConvention?>();

        /// <summary>Creates the registry with the default convention, which uses string discriminators.</summary>
        /// <param name="serializationRegistry">The serialization registry that holds the converters and mappings.</param>
        public DiscriminatorConventionRegistry(SerializationRegistry serializationRegistry)
        {
            _serializationRegistry = serializationRegistry;

            // order matters. It's in reverse order of how they'll get consumed
            RegisterConvention(new DefaultDiscriminatorConvention<string>(_serializationRegistry));
        }

        /// <summary>Tells whether any convention is registered.</summary>
        /// <returns>True when at least one convention is registered.</returns>
        public bool AnyConvention()
        {
            return !_conventions.IsEmpty;
        }

        /// <summary>
        /// Registers the convention.This behaves like a stack, so the 
        /// last convention registered is the first convention consulted.
        /// </summary>
        /// <param name="convention">The convention.</param>
        public void RegisterConvention(IDiscriminatorConvention convention)
        {
            ArgumentNullException.ThrowIfNull(convention);

            _conventions.Push(convention);
        }

        /// <summary>Removes every convention.</summary>
        public void ClearConventions()
        {
            _conventions.Clear();
        }

        /// <summary>Gets the convention that handles a type, registering the type with it on the first call.</summary>
        /// <param name="type">The type to look up.</param>
        /// <returns>The convention, or null when no convention handles the type.</returns>
        public IDiscriminatorConvention? GetConvention(Type type)
        {
            return _conventionsByType.GetOrAdd(type, t => InternalGetConvention(t));
        }

        /// <summary>Registers a type with the first convention that handles it.</summary>
        /// <param name="type">The type to register.</param>
        public void RegisterType(Type type)
        {
            // First call will force the registration.
            GetConvention(type);
        }

        /// <summary>Registers type T with the first convention that handles it.</summary>
        /// <typeparam name="T">The type to register.</typeparam>
        public void RegisterType<T>() where T : class => RegisterType(typeof(T));

        private IDiscriminatorConvention? InternalGetConvention(Type type)
        {
            IDiscriminatorConvention? convention = _conventions.FirstOrDefault(c => c.TryRegisterType(type));

            if (convention != null)
            {
                // setup discriminator for all base types
                for (Type? currentType = type.BaseType; currentType != null && currentType != typeof(object); currentType = currentType.BaseType)
                {
                    _conventionsByType.TryAdd(currentType, convention);
                }

                // setup discriminator for all interfaces
                foreach (var @interface in type.GetInterfaces())
                {
                    _conventionsByType.TryAdd(@interface, convention);
                }
            }

            return convention;
        }
    }
}
