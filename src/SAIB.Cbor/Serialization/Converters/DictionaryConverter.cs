using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a dictionary with a parameterless constructor to and from a CBOR map.</summary>
    /// <typeparam name="TC">The type of the dictionary.</typeparam>
    /// <typeparam name="TK">The type of the keys.</typeparam>
    /// <typeparam name="TV">The type of the values.</typeparam>
    public class DictionaryConverter<TC, TK, TV> :
        AbstractDictionaryConverter<TC, TK, TV>
        where TC : class, IDictionary<TK, TV>, new()
        where TK : notnull
    {
        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public DictionaryConverter(CborOptions options)
            : base(options)
        {
        }

        /// <inheritdoc />
        protected override TC InstantiateCollection(IDictionary<TK, TV> tempCollection)
        {
            return (TC)tempCollection;
        }

        /// <inheritdoc />
        protected override IDictionary<TK, TV> InstantiateTempCollection()
        {
            return new TC();
        }
    }
}
