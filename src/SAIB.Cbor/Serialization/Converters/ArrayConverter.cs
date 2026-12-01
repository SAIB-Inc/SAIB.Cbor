using System.Collections.Generic;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an array to and from a CBOR array.</summary>
    /// <typeparam name="TI">The type of the items.</typeparam>
    public class ArrayConverter<TI> :
        CborConverterBase<TI[]?>,
        ICborArrayReader<ArrayConverter<TI>.ReaderContext>,
        ICborArrayWriter<ArrayConverter<TI>.WriterContext>
    {
        /// <summary>The state kept while an array is read.</summary>
        public struct ReaderContext
        {
            /// <summary>The array that receives the items when the length is known.</summary>
            public TI[] array;
            /// <summary>The list that receives the items when the length is indefinite.</summary>
            public List<TI> list;
            /// <summary>The index of the next item to read.</summary>
            public int index;
        }

        /// <summary>The state kept while an array is written.</summary>
        public struct WriterContext
        {
            /// <summary>The array to write.</summary>
            public TI[] array;
            /// <summary>The index of the next item to write.</summary>
            public int index;
            /// <summary>The length mode used to write the array.</summary>
            public LengthMode lengthMode;
        }

        private readonly CborOptions _options;
        private readonly ICborConverter<TI> _itemConverter;

        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public ArrayConverter(CborOptions options)
        {
            _options = options;
            _itemConverter = options.Registry.ConverterRegistry.Lookup<TI>();
        }

        /// <inheritdoc />
        public override TI[]? Read(ref CborReader reader)
        {
            if (reader.ReadNull())
            {
                return null;
            }

            ReaderContext context = new ReaderContext();
            reader.ReadArray(this, ref context);

            if (context.array != null)
            {
                return context.array;
            }
            else
            {
                return context.list.ToArray();
            }
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, TI[]? value, LengthMode lengthMode)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            WriterContext context = new WriterContext
            {
                array = value,
                lengthMode = lengthMode != LengthMode.Default
                    ? lengthMode : _options.ArrayLengthMode
            };

            writer.WriteArray(this, ref context);
        }

        /// <inheritdoc />
        public void ReadBeginArray(int size, ref ReaderContext context)
        {
            if (size != -1)
            {
                context.array = new TI[size];
            }
            else
            {
                context.list = new List<TI>();
            }
        }

        /// <inheritdoc />
        public void ReadArrayItem(ref CborReader reader, ref ReaderContext context)
        {
            TI item = _itemConverter.Read(ref reader);

            if (context.array != null)
            {
                context.array[context.index++] = item;
            }
            else
            {
                context.list.Add(item);
            }
        }

        /// <inheritdoc />
        public int GetArraySize(ref WriterContext context)
        {
            return context.lengthMode == LengthMode.IndefiniteLength ? -1 : context.array.Length;
        }

        /// <inheritdoc />
        public bool WriteArrayItem(ref CborWriter writer, ref WriterContext context)
        {
            if (context.array.Length == 0)
            {
                return false;
            }

            _itemConverter.Write(ref writer, context.array[context.index++]);
            return context.index < context.array.Length;
        }
    }
}
