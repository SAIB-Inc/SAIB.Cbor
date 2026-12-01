using SAIB.Cbor.ObjectModel;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts <see cref="CborValue"/> items to and from CBOR; a semantic tag that is read is kept in <see cref="CborValue.SemanticTag"/> but is not written.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborValueConverter :
        CborConverterBase<CborValue>,
        ICborConverter<CborObject?>,
        ICborConverter<CborArray?>,
        ICborMapReader<CborValueConverter.MapReaderContext>,
        ICborMapWriter<CborValueConverter.MapWriterContext>,
        ICborArrayReader<CborValueConverter.ArrayReaderContext>,
        ICborArrayWriter<CborValueConverter.ArrayWriterContext>
    {
        /// <summary>The state kept while a map is read.</summary>
        public struct MapReaderContext
        {
            /// <summary>The map that receives the pairs read.</summary>
            public CborObject obj;
        }

        /// <summary>The state kept while a map is written.</summary>
        public struct MapWriterContext
        {
            /// <summary>The map to write.</summary>
            public CborObject obj;
            /// <summary>The enumerator over the pairs to write.</summary>
            public IEnumerator<KeyValuePair<CborValue, CborValue>> enumerator;
            /// <summary>The length mode used to write the map.</summary>
            public LengthMode lengthMode;
        }

        /// <summary>The state kept while an array is read.</summary>
        public struct ArrayReaderContext
        {
            /// <summary>The array that receives the items read.</summary>
            public CborArray array;
        }

        /// <summary>The state kept while an array is written.</summary>
        public struct ArrayWriterContext
        {
            /// <summary>The array to write.</summary>
            public CborArray array;
            /// <summary>The index of the next item to write.</summary>
            public int index;
            /// <summary>The length mode used to write the array.</summary>
            public LengthMode lengthMode;
        }

        private readonly CborOptions _options;

        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options used to write the data items.</param>
        public CborValueConverter(CborOptions options)
        {
            _options = options;
        }

        /// <summary>Reads a data item of any type, and keeps its semantic tag when it has one.</summary>
        /// <param name="reader">The reader positioned at the data item.</param>
        /// <returns>The data item read.</returns>
        public override CborValue Read(ref CborReader reader)
        {
            bool hasSemanticTag = reader.TryReadSemanticTag(out ulong semanticTag);

            var cborValue = ReadCborValue(ref reader);
            if (hasSemanticTag)
            {
                cborValue.SemanticTag = semanticTag;
            }

            return cborValue;
        }

        private CborValue ReadCborValue(ref CborReader reader)
        {
            switch (reader.GetCurrentDataItemType())
            {
                case CborDataItemType.Boolean:
                    return reader.ReadBoolean();

                case CborDataItemType.Null:
                    reader.ReadNull();
                    return CborValue.Null;

                case CborDataItemType.Signed:
                    return reader.ReadInt64();

                case CborDataItemType.Unsigned:
                    return reader.ReadUInt64();

                case CborDataItemType.Single:
                    return reader.ReadSingle();

                case CborDataItemType.Double:
                    return reader.ReadDouble();

                case CborDataItemType.Decimal:
                    return reader.ReadDecimal();

                case CborDataItemType.String:
                    return reader.ReadString();

                case CborDataItemType.Array:
                    return ((ICborConverter<CborArray>)this).Read(ref reader);

                case CborDataItemType.Map:
                    return ((ICborConverter<CborObject>)this).Read(ref reader);

                case CborDataItemType.ByteString:
                    return reader.ReadByteString();

                default:
                    throw reader.BuildException("Unexpected data item type");
            }
        }

        /// <summary>Writes a data item according to its type.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The data item to write.</param>
        /// <param name="lengthMode">The length mode for arrays and maps.</param>
        public override void Write(ref CborWriter writer, CborValue value, LengthMode lengthMode)
        {
            switch (value.Type)
            {
                case CborValueType.Object:
                    ((ICborConverter<CborObject>)this).Write(ref writer, (CborObject)value, lengthMode);
                    break;

                case CborValueType.Array:
                    ((ICborConverter<CborArray>)this).Write(ref writer, (CborArray)value, lengthMode);
                    break;

                case CborValueType.Positive:
                    writer.WriteUInt64(value.Value<ulong>());
                    break;

                case CborValueType.Negative:
                    writer.WriteInt64(value.Value<long>());
                    break;

                case CborValueType.Single:
                    writer.WriteSingle(value.Value<float>());
                    break;

                case CborValueType.Double:
                    writer.WriteDouble(value.Value<double>());
                    break;

                case CborValueType.Decimal:
                    writer.WriteDecimal(value.Value<decimal>());
                    break;

                case CborValueType.String:
                    writer.WriteString(value.Value<string>());
                    break;

                case CborValueType.Boolean:
                    writer.WriteBoolean(value.Value<bool>());
                    break;

                case CborValueType.Null:
                    writer.WriteNull();
                    break;

                case CborValueType.ByteString:
                    writer.WriteByteString(value.Value<ReadOnlyMemory<byte>>().Span);
                    break;
            }
        }

        void ICborMapReader<MapReaderContext>.ReadBeginMap(int size, ref MapReaderContext context)
        {
            context.obj = new CborObject();
        }

        void ICborMapReader<MapReaderContext>.ReadMapItem(ref CborReader reader, ref MapReaderContext context)
        {
            CborValue key = Read(ref reader);
            CborValue value = Read(ref reader);
            context.obj.Add(key, value);
        }

        int ICborMapWriter<MapWriterContext>.GetMapSize(ref MapWriterContext context)
        {
            return context.lengthMode == LengthMode.IndefiniteLength ? -1 : context.obj.Count;
        }

        bool ICborMapWriter<MapWriterContext>.WriteMapItem(ref CborWriter writer, ref MapWriterContext context)
        {
            if (context.enumerator.MoveNext())
            {
                KeyValuePair<CborValue, CborValue> pair = context.enumerator.Current;
                Write(ref writer, pair.Key);
                Write(ref writer, pair.Value);
                return true;
            }
            else
            {
                return false;
            }
        }

        void ICborArrayReader<ArrayReaderContext>.ReadBeginArray(int size, ref ArrayReaderContext context)
        {
            context.array = new CborArray();

            if (size != -1)
            {
                context.array.Capacity = size;
            }
        }

        void ICborArrayReader<ArrayReaderContext>.ReadArrayItem(ref CborReader reader, ref ArrayReaderContext context)
        {
            context.array.Add(Read(ref reader));
        }

        int ICborArrayWriter<ArrayWriterContext>.GetArraySize(ref ArrayWriterContext context)
        {
            return context.lengthMode == LengthMode.IndefiniteLength ? -1 : context.array.Count;
        }

        bool ICborArrayWriter<ArrayWriterContext>.WriteArrayItem(ref CborWriter writer, ref ArrayWriterContext context)
        {
            if (context.array.Count > 0)
            {
                Write(ref writer, context.array[context.index++]);
                return context.index < context.array.Count;
            }

            return false;
        }

        CborObject? ICborConverter<CborObject?>.Read(ref CborReader reader)
        {
            if (reader.ReadNull())
            {
                return null;
            }

            MapReaderContext mapContext = new MapReaderContext();
            reader.ReadMap(this, ref mapContext);
            return mapContext.obj;
        }

        void ICborConverter<CborObject?>.Write(ref CborWriter writer, CborObject? value)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            Write(ref writer, value, LengthMode.Default);
        }

        void ICborConverter<CborObject?>.Write(ref CborWriter writer, CborObject? value, LengthMode lengthMode)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            MapWriterContext mapWriterContext = new MapWriterContext
            {
                obj = value,
                enumerator = value.GetEnumerator(),
                lengthMode = lengthMode != LengthMode.Default
                    ? lengthMode : _options.MapLengthMode
            };
            writer.WriteMap(this, ref mapWriterContext);
        }

        CborArray? ICborConverter<CborArray?>.Read(ref CborReader reader)
        {
            if (reader.ReadNull())
            {
                return null;
            }

            ArrayReaderContext arrayContext = new ArrayReaderContext();
            reader.ReadArray(this, ref arrayContext);
            return arrayContext.array;
        }

        void ICborConverter<CborArray?>.Write(ref CborWriter writer, CborArray? value)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            Write(ref writer, value, LengthMode.Default);
        }

        void ICborConverter<CborArray?>.Write(ref CborWriter writer, CborArray? value, LengthMode lengthMode)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            ArrayWriterContext arrayWriterContext = new ArrayWriterContext
            {
                array = value,
                lengthMode = lengthMode != LengthMode.Default
                    ? lengthMode : _options.ArrayLengthMode
            };
            writer.WriteArray(this, ref arrayWriterContext);
        }
    }
}
