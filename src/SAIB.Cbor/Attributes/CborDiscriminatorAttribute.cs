using System;

namespace SAIB.Cbor.Attributes
{
    /// <summary>
    /// Specify the discriminators serialization policy
    /// </summary>
    public enum CborDiscriminatorPolicy
    {
        /// <summary>Not set here: the discriminator policy of the options applies, and <see cref="CborDiscriminatorPolicy.Auto"/> when that is not set either.</summary>
        Default = 0,

        /// <summary>
        /// Discriminator will never be written
        /// </summary>
        Never,

        /// <summary>
        /// Discriminator will always be written
        /// </summary>
        Always,

        /// <summary>
        /// Discriminator will be written only if the declaring type and the actual type of the object being written differ.
        /// </summary>
        Auto
    }

    /// <summary>Specifies the discriminator that identifies the annotated class in serialized data.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class CborDiscriminatorAttribute : Attribute
    {
        /// <summary>Creates the attribute with the discriminator of the class.</summary>
        /// <param name="discriminator">The discriminator value.</param>
        public CborDiscriminatorAttribute(string discriminator)
        {
            Discriminator = discriminator;
        }

        /// <summary>The discriminator value.</summary>
        public string Discriminator { get; set; }

        /// <summary>The policy that decides when the discriminator is written.</summary>
        public CborDiscriminatorPolicy Policy { get; set; }
    }
}
