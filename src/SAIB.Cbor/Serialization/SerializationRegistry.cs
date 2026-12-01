using SAIB.Cbor.Serialization.Conventions;
using SAIB.Cbor.Serialization.Converters;
using SAIB.Cbor.Serialization.Converters.Mappings;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace SAIB.Cbor.Serialization
{
    /// <summary>Holds the converters, mappings and conventions used by one set of options.</summary>
    public class SerializationRegistry
    {
        /// <summary>The options that own the registry.</summary>
        public CborOptions Options { get; }
        /// <summary>The registry of converters.</summary>
        public CborConverterRegistry ConverterRegistry { get; }
        /// <summary>The registry of object mappings.</summary>
        public ObjectMappingRegistry ObjectMappingRegistry { get; }
        /// <summary>The registry of object mapping conventions.</summary>
        public ObjectMappingConventionRegistry ObjectMappingConventionRegistry { get; }
        /// <summary>The registry of discriminator conventions.</summary>
        public DiscriminatorConventionRegistry DiscriminatorConventionRegistry { get; }

        /// <summary>Creates the registry and its sub-registries for the given options.</summary>
        /// <param name="options">The options that own the registry.</param>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public SerializationRegistry(CborOptions options)
        {
            Options = options;
            ConverterRegistry = new CborConverterRegistry(options);
            ObjectMappingRegistry = new ObjectMappingRegistry(this, options);
            ObjectMappingConventionRegistry = new ObjectMappingConventionRegistry();
            DiscriminatorConventionRegistry = new DiscriminatorConventionRegistry(this);
        }
    }
}
