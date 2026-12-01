using System;

namespace SAIB.Cbor.Attributes
{
    /// <summary>Sets the name or the index under which the annotated property or field is serialized.</summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class CborPropertyAttribute : Attribute
    {
        /// <summary>
        /// Name of the property as it will be serialized/deserialized to/from CBOR
        /// </summary>
        public string? PropertyName { get; private set; }

        /// <summary>
        /// Index of the property used in CBOR serialization/deserialization
        /// </summary>
        /// - If CborArrayAttribute annotates the class, Index is interpreted as an index in a CBOR array
        /// - Otherwise, Index is interpreted as an interger key in a CBOR map
        public int? Index { get; private set; }

        /// <summary>Creates the attribute without a name or index, so the member name comes from the naming convention or the member itself.</summary>
        public CborPropertyAttribute()
        {
        }

        /// <summary>Creates the attribute with the name the member is serialized under.</summary>
        /// <param name="propertyName">The name of the member in CBOR.</param>
        public CborPropertyAttribute(string propertyName)
        {
            PropertyName = propertyName;
        }

        /// <summary>Creates the attribute with the index the member is serialized under.</summary>
        /// <param name="index">The index of the member in CBOR.</param>
        public CborPropertyAttribute(int index)
        {
            Index = index;
        }
    }
}
