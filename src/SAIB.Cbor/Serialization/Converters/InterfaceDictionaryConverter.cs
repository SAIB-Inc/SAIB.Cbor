using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a dictionary interface to and from a CBOR map, creating a <see cref="Dictionary{TKey,TValue}"/> to hold the pairs.</summary>
    /// <typeparam name="TK">The type of the keys.</typeparam>
    /// <typeparam name="TV">The type of the values.</typeparam>
    public class InterfaceDictionaryConverter<TK, TV> :
        AbstractDictionaryConverter<IDictionary<TK, TV>, TK, TV>
        where TK : notnull
    {
        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public InterfaceDictionaryConverter(CborOptions options)
            : base(options)
        {
        }

        /// <inheritdoc />
        protected override IDictionary<TK, TV> InstantiateCollection(IDictionary<TK, TV> tempCollection)
        {
            return tempCollection;
        }

        /// <inheritdoc />
        protected override IDictionary<TK, TV> InstantiateTempCollection()
        {
            return new Dictionary<TK, TV>();
        }
    }
}
