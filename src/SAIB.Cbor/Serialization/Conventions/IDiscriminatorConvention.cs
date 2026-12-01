using System;

namespace SAIB.Cbor.Serialization.Conventions
{
    /// <summary>Reads and writes the discriminator that identifies the actual type of an object.</summary>
    public interface IDiscriminatorConvention
    {
        /// <summary>The name of the map member that holds the discriminator.</summary>
        ReadOnlySpan<byte> MemberName { get; }
        /// <summary>Reads a discriminator and finds the type it stands for.</summary>
        /// <param name="reader">The reader positioned at the discriminator.</param>
        /// <returns>The type that the discriminator identifies.</returns>
        Type ReadDiscriminator(ref CborReader reader);
        /// <summary>Writes the discriminator of a type.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="actualType">The type whose discriminator is written.</param>
        void WriteDiscriminator(ref CborWriter writer, Type actualType);
        /// <summary>Registers a type with the convention when the type has a discriminator the convention handles.</summary>
        /// <param name="type">The type to register.</param>
        /// <returns>True when the type was registered.</returns>
        bool TryRegisterType(Type type);
    }
}
