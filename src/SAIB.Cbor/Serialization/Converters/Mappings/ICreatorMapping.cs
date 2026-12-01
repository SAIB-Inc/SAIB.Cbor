using SAIB.Cbor.Util;
using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Describes how an object is created from the values read, for example with a constructor that takes parameters.</summary>
    public interface ICreatorMapping
    {
        /// <summary>The names of the members whose values are passed to the creator, in parameter order, or null.</summary>
        IReadOnlyCollection<RawString>? MemberNames { get; }
        /// <summary>The indexes of the members whose values are passed to the creator, in parameter order, or null.</summary>
        IReadOnlyCollection<int>? MemberIndexes { get; }
        /// <summary>Creates an object from values found by member name.</summary>
        /// <param name="values">The values read, by member name.</param>
        /// <returns>The new object.</returns>
        object CreateInstance(Dictionary<RawString, object> values);
        /// <summary>Creates an object from values found by member index.</summary>
        /// <param name="values">The values read, by member index.</param>
        /// <returns>The new object.</returns>
        object CreateInstance(Dictionary<int, object> values);
    }
}
