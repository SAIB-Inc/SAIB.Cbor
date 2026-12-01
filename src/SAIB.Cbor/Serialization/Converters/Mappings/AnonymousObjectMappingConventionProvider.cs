using SAIB.Cbor.Util;
using System;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Provides the anonymous type convention for anonymous types.</summary>
    public class AnonymousObjectMappingConventionProvider : IObjectMappingConventionProvider
    {
        private static readonly AnonymousObjectMappingConvention _anonymousObjectMappingConvention
            = new AnonymousObjectMappingConvention();

        /// <inheritdoc />
        public IObjectMappingConvention? GetConvention(Type type)
        {
            if (type.IsAnonymous())
            {
                return _anonymousObjectMappingConvention;
            }

            return null;
        }
    }
}
