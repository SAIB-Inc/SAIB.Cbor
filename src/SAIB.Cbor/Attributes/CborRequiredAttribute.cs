using System;

namespace SAIB.Cbor.Attributes
{
    /// <summary>
    /// Indicate whether a property/field is required.
    /// </summary>
    public enum RequirementPolicy
    {
        /// <summary>
        /// The property/field is not required. The default state.
        /// </summary>
        Never = 0,
        /// <summary>
        /// The property/field must be defined in JSON and cannot be a null value.
        /// </summary>
        Always = 1,
        /// <summary>
        /// The property/field must be defined in JSON but can be a null value.
        /// </summary>
        AllowNull = 2,
        /// <summary>
        /// The property/field is not required but it cannot be a null value.
        /// </summary>
        DisallowNull = 3
    }

    /// <summary>
    /// Indicate whether the underlying property or field is required.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class CborRequiredAttribute : Attribute
    {
        /// <summary>The requirement policy of the member.</summary>
        public RequirementPolicy Policy { get; set; }

        /// <summary>Creates the attribute with a requirement policy.</summary>
        /// <param name="policy">The requirement policy; the default is <see cref="RequirementPolicy.Always"/>.</param>
        public CborRequiredAttribute(RequirementPolicy policy = RequirementPolicy.Always)
        {
            Policy = policy;
        }
    }
}
