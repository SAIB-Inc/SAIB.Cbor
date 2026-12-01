using SAIB.Cbor.Attributes;
using SAIB.Cbor.Serialization.Conventions;
using System;
using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Describes how an object type is serialized: its members, creator, discriminator, naming and callbacks.</summary>
    public interface IObjectMapping
    {
        /// <summary>The mapped type.</summary>
        Type ObjectType { get; }
        /// <summary>The naming convention that names the members, or null for none.</summary>
        INamingConvention? NamingConvention { get; }
        /// <summary>The mappings of the members of the object.</summary>
        IReadOnlyCollection<IMemberMapping> MemberMappings { get; }
        /// <summary>The mapping that creates the object, or null when the default constructor is used.</summary>
        ICreatorMapping? CreatorMapping { get; }
        /// <summary>The callback called before an object is serialized, or null.</summary>
        Delegate? OnSerializingMethod { get; }
        /// <summary>The callback called after an object is serialized, or null.</summary>
        Delegate? OnSerializedMethod { get; }
        /// <summary>The callback called before an object is deserialized, or null.</summary>
        Delegate? OnDeserializingMethod { get; }
        /// <summary>The callback called after an object is deserialized, or null.</summary>
        Delegate? OnDeserializedMethod { get; }
        /// <summary>The policy that decides when the discriminator is written.</summary>
        CborDiscriminatorPolicy DiscriminatorPolicy { get; }
        /// <summary>The discriminator that identifies the type, or null when it has none.</summary>
        object? Discriminator { get; }
        /// <summary>The length mode used to write the object.</summary>
        LengthMode LengthMode { get; }
        /// <summary>The format used to serialize the object.</summary>
        public CborObjectFormat ObjectFormat { get; }

        /// <summary>Fills the mapping from the type, using the object mapping convention.</summary>
        void AutoMap();
        /// <summary>Tells whether a member is passed to the creator, found by name.</summary>
        /// <param name="memberName">The name of the member, as UTF-8 bytes.</param>
        /// <returns>True when the creator takes the member.</returns>
        bool IsCreatorMember(ReadOnlySpan<byte> memberName);
        /// <summary>Tells whether a member is passed to the creator, found by index.</summary>
        /// <param name="memberIndex">The index of the member.</param>
        /// <returns>True when the creator takes the member.</returns>
        bool IsCreatorMember(int memberIndex);
        /// <summary>Gets the member mappings, which a converter may be asked to initialize.</summary>
        /// <param name="converter">The converter that asks for the mappings.</param>
        /// <returns>The member mappings.</returns>
        IReadOnlyCollection<IMemberMapping> GetMemberMappingsForConverter(ICborConverter converter);
    }
}
