using SAIB.Cbor.Attributes;
using System;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Describes how one property or field of an object is serialized.</summary>
    public interface IMemberMapping
    {
        /// <summary>The mapped property or field, or null for a mapping that has none.</summary>
        MemberInfo? MemberInfo { get; }
        /// <summary>The type of the member.</summary>
        Type MemberType { get; }
        /// <summary>The name of the member in a map, or null when it is not set.</summary>
        string? MemberName { get; }
        /// <summary>The index of the member in an array or in an integer-key map, or null when it has none.</summary>
        int? MemberIndex { get; }
        /// <summary>The converter of the member's type, or null when it is not set.</summary>
        ICborConverter? Converter { get; }
        /// <summary>Tells whether the member is read when deserializing.</summary>
        bool CanBeDeserialized { get; }
        /// <summary>Tells whether the member is written when serializing.</summary>
        bool CanBeSerialized { get; }
        /// <summary>The default value of the member.</summary>
        object? DefaultValue { get; }
        /// <summary>Tells whether the member is skipped when it holds its default value.</summary>
        bool IgnoreIfDefault { get; }
        /// <summary>The method that decides whether the member is written, or null when there is none.</summary>
        Func<object, bool>? ShouldSerializeMethod { get; }
        /// <summary>The length mode used to write the member.</summary>
        LengthMode LengthMode { get; }
        /// <summary>The policy that says whether the member must be present and whether it may be null.</summary>
        RequirementPolicy RequirementPolicy { get; }
        /// <summary>Creates the converter that reads and writes the member.</summary>
        /// <returns>The new member converter.</returns>
        IMemberConverter GenerateMemberConverter();
        /// <summary>Gets the name of the member, using a converter to resolve it.</summary>
        /// <param name="converter">The converter that asks for the name.</param>
        /// <returns>The name, or null when it is not set.</returns>
        string? GetMemberNameForConverter(ICborConverter converter);
    }
}
