using SAIB.Cbor.Util;
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    public class AnonymousObjectMappingConvention : IObjectMappingConvention
    {
        private static DefaultObjectMappingConvention _defaultObjectMappingConvention = new DefaultObjectMappingConvention();

        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public void Apply<T>(SerializationRegistry registry, ObjectMapping<T> objectMapping)
        {
            Debug.Assert(typeof(T).IsAnonymous());

            // anonymous types have a single non default constructor
            ConstructorInfo constructorInfo = typeof(T).GetConstructors()[0];

            _defaultObjectMappingConvention.Apply(registry, objectMapping);
            objectMapping.MapCreator(constructorInfo);
        }
    }
}
