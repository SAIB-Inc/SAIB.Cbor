using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a collection interface to and from a CBOR array, creating a collection of a concrete type to hold the items.</summary>
    /// <typeparam name="TCollection">The concrete collection type that is created.</typeparam>
    /// <typeparam name="TInterface">The interface type that is read and written.</typeparam>
    /// <typeparam name="TItem">The type of the items.</typeparam>
    public class InterfaceCollectionConverter<TCollection, TInterface, TItem> :
        AbstractCollectionConverter<TInterface, TItem>
        where TInterface : IEnumerable<TItem>
        where TCollection : class, ICollection<TItem>, new()
    {
        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public InterfaceCollectionConverter(CborOptions options)
            : base(options)
        {
        }

        /// <inheritdoc />
        protected override TInterface InstantiateCollection(ICollection<TItem> tempCollection)
        {
            return (TInterface)tempCollection;
        }

        /// <inheritdoc />
        protected override ICollection<TItem> InstantiateTempCollection()
        {
            return new TCollection();
        }
    }
}
