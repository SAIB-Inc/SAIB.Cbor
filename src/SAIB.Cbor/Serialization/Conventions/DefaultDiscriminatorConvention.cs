using SAIB.Cbor.Serialization.Converters;
using SAIB.Cbor.Serialization.Converters.Mappings;
using SAIB.Cbor.Util;
using System;
using System.Collections.Concurrent;

namespace SAIB.Cbor.Serialization.Conventions
{
    /// <summary>Writes discriminators of type T in a map member and reads them back, using the discriminators set on the object mappings.</summary>
    /// <typeparam name="T">The type of the discriminator values.</typeparam>
    public class DefaultDiscriminatorConvention<T> : IDiscriminatorConvention
        where T : notnull
    {
        private readonly SerializationRegistry _serializationRegistry;
        private readonly ReadOnlyMemory<byte> _memberName;
        private readonly ConcurrentDictionary<T, Type> _typesByDiscriminator = new();
        private readonly ConcurrentDictionary<Type, T> _discriminatorsByType = new();
        private readonly ICborConverter<T> _converter;

        /// <inheritdoc />
        public ReadOnlySpan<byte> MemberName => _memberName.Span;

        /// <summary>Creates the convention with the default member name <c>_t</c>.</summary>
        /// <param name="serializationRegistry">The serialization registry that holds the converters and mappings.</param>
        public DefaultDiscriminatorConvention(SerializationRegistry serializationRegistry)
            : this(serializationRegistry, "_t")
        {
        }

        /// <summary>Creates the convention with a member name.</summary>
        /// <param name="serializationRegistry">The serialization registry that holds the converters and mappings.</param>
        /// <param name="memberName">The name of the map member that holds the discriminator.</param>
        public DefaultDiscriminatorConvention(SerializationRegistry serializationRegistry, string memberName)
        {
            _serializationRegistry = serializationRegistry;
            _memberName = memberName.AsBinaryMemory();
            _converter = serializationRegistry.ConverterRegistry.Lookup<T>();
        }


        /// <inheritdoc />
        public bool TryRegisterType(Type type)
        {
            IObjectMapping objectMapping = _serializationRegistry.ObjectMappingRegistry.Lookup(type);

            if (objectMapping.Discriminator == null || objectMapping.Discriminator is not T discriminator)
            {
                return false;
            }

            _discriminatorsByType.TryAdd(type, discriminator);
            _typesByDiscriminator.TryAdd(discriminator, type);
            return true;
        }

        /// <inheritdoc />
        public Type ReadDiscriminator(ref CborReader reader)
        {
            T discriminator = _converter.Read(ref reader);

            if (discriminator == null)
            {
                throw new CborException("Null discriminator");
            }

            if (!_typesByDiscriminator.TryGetValue(discriminator, out Type? type))
            {
                throw new CborException($"Unknown type discriminator: {discriminator}");
            }

            return type;
        }

        /// <inheritdoc />
        public void WriteDiscriminator(ref CborWriter writer, Type actualType)
        {
            if (!_discriminatorsByType.TryGetValue(actualType, out T? discriminator))
            {
                throw new CborException($"Unknown discriminator for type: {actualType}");
            }

            _converter.Write(ref writer, discriminator);
        }
    }
}
