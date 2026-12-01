using System.Collections.Generic;
using System.Linq;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>The base class of converters that write a collection as a CBOR array.</summary>
    /// <typeparam name="TC">The type of the collection.</typeparam>
    /// <typeparam name="TI">The type of the items.</typeparam>
    public abstract class AbstractCollectionConverter<TC, TI> :
        CborConverterBase<TC>,
        ICborArrayReader<AbstractCollectionConverter<TC, TI>.ReaderContext>,
        ICborArrayWriter<AbstractCollectionConverter<TC, TI>.WriterContext>
        where TC : IEnumerable<TI>
    {
        /// <summary>The state kept while an array is read.</summary>
        public struct ReaderContext
        {
            /// <summary>The collection that receives the items read.</summary>
            public ICollection<TI> collection;
        }

        /// <summary>The state kept while an array is written.</summary>
        public struct WriterContext
        {
            /// <summary>The number of items to write.</summary>
            public int count;
            /// <summary>The enumerator over the items to write.</summary>
            public IEnumerator<TI> enumerator;
            /// <summary>The length mode used to write the array.</summary>
            public LengthMode lengthMode;
        }

        private readonly CborOptions _options;
        private readonly ICborConverter<TI> _itemConverter;

        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public AbstractCollectionConverter(CborOptions options)
        {
            _options = options;
            _itemConverter = options.Registry.ConverterRegistry.Lookup<TI>();
        }

        /// <summary>Creates the empty collection that receives the items while the array is read.</summary>
        /// <returns>The new collection.</returns>
        protected abstract ICollection<TI> InstantiateTempCollection();
        /// <summary>Creates the final collection from the items read.</summary>
        /// <param name="tempCollection">The items read.</param>
        /// <returns>The collection to return.</returns>
        protected abstract TC InstantiateCollection(ICollection<TI> tempCollection);

        /// <inheritdoc />
        public override TC Read(ref CborReader reader)
        {
            if (reader.ReadNull())
            {
                return default!;
            }

            ReaderContext context = new ReaderContext();
            reader.ReadArray(this, ref context);

            return InstantiateCollection(context.collection);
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
                count = value.Count(),
                enumerator = value.GetEnumerator(),
                lengthMode = lengthMode != LengthMode.Default
                    ? lengthMode : _options.ArrayLengthMode
            };

            writer.WriteArray(this, ref context);
        }

        /// <inheritdoc />
        public void ReadBeginArray(int size, ref ReaderContext context)
        {
            context.collection = InstantiateTempCollection();

            if (size != -1 && context.collection is List<TI> list)
            {
                list.Capacity = size;
            }
        }

        /// <inheritdoc />
        public void ReadArrayItem(ref CborReader reader, ref ReaderContext context)
        {
            TI item = _itemConverter.Read(ref reader);
            context.collection.Add(item);
        }

        /// <inheritdoc />
        public int GetArraySize(ref WriterContext context)
        {
            return context.lengthMode == LengthMode.IndefiniteLength ? -1 : context.count;
        }

        /// <inheritdoc />
        public bool WriteArrayItem(ref CborWriter writer, ref WriterContext context)
        {
            if (context.enumerator.MoveNext())
            {
                _itemConverter.Write(ref writer, context.enumerator.Current);
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
