using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a collection with a parameterless constructor to and from a CBOR array.</summary>
    /// <typeparam name="TC">The type of the collection.</typeparam>
    /// <typeparam name="TI">The type of the items.</typeparam>
    public class CollectionConverter<TC, TI> :
        AbstractCollectionConverter<TC, TI>
        where TC : class, ICollection<TI>, new()
    {
        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public CollectionConverter(CborOptions options)
            : base(options)
        {
        }

        /// <inheritdoc />
        protected override TC InstantiateCollection(ICollection<TI> tempCollection)
        {
            return (TC)tempCollection;
        }

        /// <inheritdoc />
        protected override ICollection<TI> InstantiateTempCollection()
        {
            return new TC();
        }
    }
}
