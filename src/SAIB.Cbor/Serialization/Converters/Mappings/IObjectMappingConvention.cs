using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Fills an object mapping with its members and settings.</summary>
    public interface IObjectMappingConvention
    {
        /// <summary>Maps the members and settings of a type into an object mapping.</summary>
        /// <typeparam name="T">The type being mapped.</typeparam>
        /// <param name="registry">The registry in use.</param>
        /// <param name="objectMapping">The object mapping to fill.</param>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        void Apply<T>(SerializationRegistry registry, ObjectMapping<T> objectMapping);
    }
}
