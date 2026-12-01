using System;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Chooses the object mapping convention that applies to a type.</summary>
    public interface IObjectMappingConventionProvider
    {
        /// <summary>Gets the convention for a type.</summary>
        /// <param name="type">The type to map.</param>
        /// <returns>The convention, or null when the provider does not handle the type.</returns>
        IObjectMappingConvention? GetConvention(Type type);
    }
}
