using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>The base class of converters that write a dictionary as a CBOR map.</summary>
    /// <typeparam name="TC">The type of the dictionary.</typeparam>
    /// <typeparam name="TK">The type of the keys.</typeparam>
    /// <typeparam name="TV">The type of the values.</typeparam>
    public abstract class AbstractDictionaryConverter<TC, TK, TV> :
        CborConverterBase<TC>,
        ICborMapReader<AbstractDictionaryConverter<TC, TK, TV>.ReaderContext>,
        ICborMapWriter<AbstractDictionaryConverter<TC, TK, TV>.WriterContext>
        where TC : notnull, IDictionary<TK, TV>
        where TK : notnull
    {
        /// <summary>The state kept while a map is read.</summary>
        public struct ReaderContext
        {
            /// <summary>The dictionary that receives the pairs read.</summary>
            public IDictionary<TK, TV> dict;
        }

        /// <summary>The state kept while a map is written.</summary>
        public struct WriterContext
        {
            /// <summary>The number of pairs to write.</summary>
            public int count;
            /// <summary>The enumerator over the pairs to write.</summary>
            public IEnumerator<KeyValuePair<TK, TV>> enumerator;
            /// <summary>The length mode used to write the map.</summary>
            public LengthMode lengthMode;
        }

        private readonly CborOptions _options;
        private readonly ICborConverter<TK> _keyConverter;
        private readonly ICborConverter<TV> _valueConverter;

        /// <summary>Creates the empty dictionary that receives the pairs while the map is read.</summary>
        /// <returns>The new dictionary.</returns>
        protected abstract IDictionary<TK, TV> InstantiateTempCollection();
        /// <summary>Creates the final dictionary from the pairs read.</summary>
        /// <param name="tempCollection">The pairs read.</param>
        /// <returns>The dictionary to return.</returns>
        protected abstract TC InstantiateCollection(IDictionary<TK, TV> tempCollection);

        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public AbstractDictionaryConverter(CborOptions options)
        {
            _options = options;
            _keyConverter = options.Registry.ConverterRegistry.Lookup<TK>();
            _valueConverter = options.Registry.ConverterRegistry.Lookup<TV>();
        }

        /// <inheritdoc />
        public override TC Read(ref CborReader reader)
        {
            if (reader.ReadNull())
            {
                return default!;
            }

            ReaderContext context = new ReaderContext();
            reader.ReadMap(this, ref context);
            return InstantiateCollection(context.dict);
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, TC value, LengthMode lengthMode)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            WriterContext context = new WriterContext
            {
                count = value.Count,
                enumerator = value.GetEnumerator(),
                lengthMode = lengthMode != LengthMode.Default
                    ? lengthMode : _options.MapLengthMode
            };

            writer.WriteMap(this, ref context);
        }

        /// <inheritdoc />
        public void ReadBeginMap(int size, ref ReaderContext context)
        {
            context.dict = InstantiateTempCollection();
        }

        /// <inheritdoc />
        public void ReadMapItem(ref CborReader reader, ref ReaderContext context)
        {
            TK key = _keyConverter.Read(ref reader);
            TV value = _valueConverter.Read(ref reader);

            context.dict.Add(key, value);
        }

        /// <inheritdoc />
        public int GetMapSize(ref WriterContext context)
        {
            return context.lengthMode == LengthMode.IndefiniteLength ? -1 : context.count;
        }

        /// <inheritdoc />
        public bool WriteMapItem(ref CborWriter writer, ref WriterContext context)
        {
            if (context.enumerator.MoveNext())
            {
                _keyConverter.Write(ref writer, context.enumerator.Current.Key);
                _valueConverter.Write(ref writer, context.enumerator.Current.Value);
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
