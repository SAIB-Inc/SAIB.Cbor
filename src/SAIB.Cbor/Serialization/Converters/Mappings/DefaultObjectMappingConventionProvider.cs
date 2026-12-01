using System;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Provides the default object mapping convention for every type.</summary>
    public class DefaultObjectMappingConventionProvider : IObjectMappingConventionProvider
    {
        private readonly DefaultObjectMappingConvention _defaultObjectMappingConvention = new DefaultObjectMappingConvention();

        /// <inheritdoc />
        public IObjectMappingConvention? GetConvention(Type type)
        {
            return _defaultObjectMappingConvention;
        }
    }
}
