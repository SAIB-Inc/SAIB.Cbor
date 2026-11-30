using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    public interface IObjectMappingConvention
    {
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        void Apply<T>(SerializationRegistry registry, ObjectMapping<T> objectMapping);
    }
}
