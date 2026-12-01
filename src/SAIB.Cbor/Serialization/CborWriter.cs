using SAIB.Cbor.Util;
using System;
using System.Buffers;
using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace SAIB.Cbor.Serialization
{
    /// <summary>Supplies the items of a map while it is written.</summary>
    /// <typeparam name="TC">The type of the context passed along.</typeparam>
    public interface ICborMapWriter<TC>
    {
        /// <summary>Gets the number of items of the map.</summary>
        /// <param name="context">The context passed along.</param>
        /// <returns>The number of items, or -1 to write an indefinite-length map.</returns>
        int GetMapSize(ref TC context);
        /// <summary>Writes the next item of the map.</summary>
        /// <param name="writer">The writer to write the item to.</param>
        /// <param name="context">The context passed along.</param>
        /// <returns>True to be called again for the next item; false when the map is complete, which may be right after the last item was written.</returns>
        bool WriteMapItem(ref CborWriter writer, ref TC context);
    }

    /// <summary>Supplies the items of an array while it is written.</summary>
    /// <typeparam name="TC">The type of the context passed along.</typeparam>
    public interface ICborArrayWriter<TC>
    {
        /// <summary>Gets the number of items of the array.</summary>
        /// <param name="context">The context passed along.</param>
        /// <returns>The number of items, or -1 to write an indefinite-length array.</returns>
        int GetArraySize(ref TC context);
        /// <summary>Writes the next item of the array.</summary>
        /// <param name="writer">The writer to write the item to.</param>
        /// <param name="context">The context passed along.</param>
        /// <returns>True to be called again for the next item; false when the array is complete, which may be right after the last item was written.</returns>
        bool WriteArrayItem(ref CborWriter writer, ref TC context);
    }

    /// <summary>Writes CBOR data items to a buffer writer.</summary>
    public ref struct CborWriter
    {
        private const byte INDEFINITE_LENGTH = 31;

        private IBufferWriter<byte> _bufferWriter;

        /// <summary>The buffer writer that receives the data.</summary>
        public IBufferWriter<byte> BufferWriter => _bufferWriter;

        /// <summary>Creates a writer over a buffer writer.</summary>
        /// <param name="bufferWriter">The buffer writer that receives the data.</param>
        public CborWriter(IBufferWriter<byte> bufferWriter)
        {
            _bufferWriter = bufferWriter;
        }

        /// <summary>Writes a semantic tag, which applies to the data item written next.</summary>
        /// <param name="semanticTag">The tag number.</param>
        public void WriteSemanticTag(ulong semanticTag)
        {
            WriteInteger(CborMajorType.SemanticTag, semanticTag);
        }

        /// <summary>Writes a null.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteNull()
        {
            WritePrimitive(CborPrimitive.Null);
        }

        /// <summary>Writes a boolean.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteBoolean(bool value)
        {
            WritePrimitive(value ? CborPrimitive.True : CborPrimitive.False);
        }

        /// <summary>Writes a signed 8-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteSByte(sbyte value)
        {
            WriteSigned(value);
        }

        /// <summary>Writes an unsigned 8-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteByte(byte value)
        {
            WriteUnsigned(value);
        }

        /// <summary>Writes a signed 16-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteInt16(short value)
        {
            WriteSigned(value);
        }

        /// <summary>Writes an unsigned 16-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteUInt16(ushort value)
        {
            WriteUnsigned(value);
        }

        /// <summary>Writes a signed 32-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteInt32(int value)
        {
            WriteSigned(value);
        }

        /// <summary>Writes an unsigned 32-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteUInt32(uint value)
        {
            WriteSigned(value);
        }

        /// <summary>Writes a signed 64-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteInt64(long value)
        {
            WriteSigned(value);
        }

        /// <summary>Writes an unsigned 64-bit integer.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteUInt64(ulong value)
        {
            WriteUnsigned(value);
        }

        /// <summary>Writes a half-precision number.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteHalf(Half value)
        {
            InternalWriteHalf(value);
        }

        /// <summary>Writes a single-precision number, using half precision when the value is held exactly.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteSingle(float value)
        {
            if (float.IsNaN(value))
            {
                InternalWriteHalf(Half.NaN);
                return;
            }
            else if (float.IsNegativeInfinity(value))
            {
                InternalWriteHalf(Half.NegativeInfinity);
                return;
            }
            else if (float.IsPositiveInfinity(value))
            {
                InternalWriteHalf(Half.PositiveInfinity);
                return;
            }

            Half half = (Half)value;
            if ((float)half == value)
            {
                InternalWriteHalf(half);
                return;
            }

            InternalWriteSingle(value);
        }

        /// <summary>Writes a double-precision number, using the smallest of half, single and double precision that holds the value exactly.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteDouble(double value)
        {
            if (double.IsNaN(value))
            {
                InternalWriteHalf(Half.NaN);
                return;
            }
            else if (double.IsNegativeInfinity(value))
            {
                InternalWriteHalf(Half.NegativeInfinity);
                return;
            }
            else if (double.IsPositiveInfinity(value))
            {
                InternalWriteHalf(Half.PositiveInfinity);
                return;
            }

            Half half = (Half)value;
            if ((float)half == value)
            {
                InternalWriteHalf(half);
                return;
            }

            float single = (float)value;
            if (single == value)
            {
                InternalWriteSingle(single);
                return;
            }

            InternalWriteDouble(value);
        }

        /// <summary>Writes a decimal number.</summary>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteDecimal(decimal value)
        {
            InternalWriteDecimal(value);
        }

        /// <summary>Writes a text string; a null value is written as CBOR null.</summary>
        /// <param name="value">The text to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteString(string? value)
        {
            if (value == null)
            {
                WriteNull();
                return;
            }

            int byteCount = Encoding.UTF8.GetByteCount(value);
            WriteInteger(CborMajorType.TextString, (ulong)byteCount);

            if (byteCount == 0)
            {
                return;
            }

            Span<byte> bytes = _bufferWriter.GetSpan(byteCount);
            Encoding.UTF8.GetBytes(value.AsSpan(), bytes);
            _bufferWriter.Advance(byteCount);
        }

        /// <summary>Writes a text string from UTF-8 bytes; an empty span is written as CBOR null.</summary>
        /// <param name="value">The UTF-8 bytes of the text.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteString(ReadOnlySpan<byte> value)
        {
            if (value.IsEmpty)
            {
                WriteNull();
                return;
            }

            WriteInteger(CborMajorType.TextString, (ulong)value.Length);
            _bufferWriter.Write(value);
        }

        /// <summary>Writes a single character as a text string.</summary>
        /// <param name="value">The character to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteChar(char value)
        {
            Span<byte> bytes = stackalloc byte[4];
            int len;
            unsafe
            {
                fixed (byte* rawBytes = bytes)
                {
                    len = Encoding.UTF8.GetBytes(&value, 1, rawBytes, 4);
                    ReadOnlySpan<byte> exactBytes = bytes.Slice(0, len);
                    WriteInteger(CborMajorType.TextString, (ulong)len);
                    _bufferWriter.Write(exactBytes);
                }
            }
        }

        /// <summary>
        /// Write the string header with a given size.
        /// This leaves the writer in an invalid state and must be accompanied with a write to <see cref="BufferWriter"/> with exactly <paramref name="size"/> bytes.
        /// </summary>
        /// <param name="size">The byte string size</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void WriteStringSize(int size)
        {
            WriteSize(CborMajorType.TextString, size);
        }

        /// <summary>Writes a byte string.</summary>
        /// <param name="value">The bytes to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteByteString(ReadOnlySpan<byte> value)
        {
            WriteInteger(CborMajorType.ByteString, (ulong)value.Length);
            _bufferWriter.Write(value);
        }

        /// <summary>Writes a byte string from a sequence.</summary>
        /// <param name="value">The bytes to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteByteString(ReadOnlySequence<byte> value)
        {
            WriteInteger(CborMajorType.ByteString, (ulong)value.Length);
            foreach (var segment in value)
            {
                _bufferWriter.Write(segment.Span);
            }
        }

        /// <summary>
        /// Write the byte string header with a given size.
        /// This leaves the writer in an invalid state and must be accompanied with a write to <see cref="BufferWriter"/> with exactly <paramref name="size"/> bytes.
        /// </summary>
        /// <param name="size">The byte string size</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void WriteByteStringSize(int size)
        {
            WriteSize(CborMajorType.ByteString, size);
        }

        /// <summary>Writes the start of a map.</summary>
        /// <param name="size">The number of items, or -1 for an indefinite-length map.</param>
        public void WriteBeginMap(int size)
        {
            WriteSize(CborMajorType.Map, size);
        }

        /// <summary>Writes the end of a map; a break marker is written only for an indefinite-length map.</summary>
        /// <param name="size">The number of items given to <see cref="WriteBeginMap(int)"/>.</param>
        public void WriteEndMap(int size)
        {
            if (size == -1)
            {
                WritePrimitive(CborPrimitive.Break);
            }
        }

        /// <summary>Writes a whole map, asking a map writer for its size and items.</summary>
        /// <typeparam name="TC">The type of the context passed along.</typeparam>
        /// <param name="mapWriter">The object that supplies the map.</param>
        /// <param name="context">The context passed along.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteMap<TC>(ICborMapWriter<TC> mapWriter, ref TC context)
        {
            int size = mapWriter.GetMapSize(ref context);
            WriteBeginMap(size);
            while (mapWriter.WriteMapItem(ref this, ref context)) ;
            WriteEndMap(size);
        }

        /// <summary>Writes the start of an array.</summary>
        /// <param name="size">The number of items, or -1 for an indefinite-length array.</param>
        public void WriteBeginArray(int size)
        {
            WriteSize(CborMajorType.Array, size);
        }

        /// <summary>Writes the end of an array; a break marker is written only for an indefinite-length array.</summary>
        /// <param name="size">The number of items given to <see cref="WriteBeginArray(int)"/>.</param>
        public void WriteEndArray(int size)
        {
            if (size == -1)
            {
                WritePrimitive(CborPrimitive.Break);
            }
        }

        /// <summary>Writes a whole array, asking an array writer for its size and items.</summary>
        /// <typeparam name="TC">The type of the context passed along.</typeparam>
        /// <param name="arrayWriter">The object that supplies the array.</param>
        /// <param name="context">The context passed along.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteArray<TC>(ICborArrayWriter<TC> arrayWriter, ref TC context)
        {
            int size = arrayWriter.GetArraySize(ref context);
            WriteBeginArray(size);
            while (arrayWriter.WriteArrayItem(ref this, ref context)) ;
            WriteEndArray(size);
        }

        private void WriteSize(CborMajorType majorType, int size)
        {
            if (size >= 0)
            {
                WriteInteger(majorType, (ulong)size);
            }
            else
            {
                WriteHeader(majorType, INDEFINITE_LENGTH);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void WriteSigned(long value)
        {
            if (value >= 0)
            {
                WriteUnsigned((ulong)value);
                return;
            }

            WriteInteger(CborMajorType.NegativeInteger, (ulong)(-1 - value));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void WriteUnsigned(ulong value)
        {
            WriteInteger(CborMajorType.PositiveInteger, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void WriteInteger(CborMajorType majorType, ulong value)
        {
            if (value <= 23)
            {
                WriteHeader(majorType, (byte)value);
            }
            else if (value <= byte.MaxValue)
            {
                WriteHeader(majorType, 24);
                WriteRawByte((byte)value);
            }
            else if (value <= ushort.MaxValue)
            {
                WriteHeader(majorType, 25);
                Span<byte> bytes = _bufferWriter.GetSpan(2);
                BinaryPrimitives.WriteUInt16BigEndian(bytes, (ushort)value);
                _bufferWriter.Advance(2);
            }
            else if (value <= uint.MaxValue)
            {
                WriteHeader(majorType, 26);
                Span<byte> bytes = _bufferWriter.GetSpan(4);
                BinaryPrimitives.WriteUInt32BigEndian(bytes, (uint)value);
                _bufferWriter.Advance(4);
            }
            else
            {
                WriteHeader(majorType, 27);
                Span<byte> bytes = _bufferWriter.GetSpan(8);
                BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
                _bufferWriter.Advance(8);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InternalWriteHalf(Half value)
        {
            if (Half.IsNaN(value))
            {
                value = HalfHelpers.UInt16BitsToHalf(0x7e00);
            }

            WritePrimitive(CborPrimitive.HalfFloat);

            Span<byte> bytes = _bufferWriter.GetSpan(2);
            HalfHelpers.WriteHalf(bytes, value);
            _bufferWriter.Advance(2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InternalWriteSingle(float value)
        {
            WritePrimitive(CborPrimitive.SingleFloat);

            Span<byte> bytes = _bufferWriter.GetSpan(4);

            if (BitConverter.IsLittleEndian)
            {
                uint uintValue;
                unsafe
                {
                    uintValue = *(uint*)(&value);
                }
                BinaryPrimitives.WriteUInt32BigEndian(bytes, uintValue);
            }
            else
            {
                MemoryMarshal.Write(bytes, in value);
            }

            _bufferWriter.Advance(4);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InternalWriteDouble(double value)
        {
            WritePrimitive(CborPrimitive.DoubleFloat);

            Span<byte> bytes = _bufferWriter.GetSpan(8);

            if (BitConverter.IsLittleEndian)
            {
                ulong ulongValue;
                unsafe
                {
                    ulongValue = *(ulong*)(&value);
                }
                BinaryPrimitives.WriteUInt64BigEndian(bytes, ulongValue);
            }
            else
            {
                MemoryMarshal.Write(bytes, in value);
            }

            _bufferWriter.Advance(8);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InternalWriteDecimal(decimal value)
        {
            WritePrimitive(CborPrimitive.DecimalFloat);

            Span<byte> bytes = _bufferWriter.GetSpan(16);
            var span = _bufferWriter.GetSpan(16);

            if (BitConverter.IsLittleEndian)
            {
                int[] bits = decimal.GetBits(value);

                BinaryPrimitives.WriteInt32BigEndian(span.Slice(0, 4), bits[1]);
                BinaryPrimitives.WriteInt32BigEndian(span.Slice(4, 4), bits[0]);
                BinaryPrimitives.WriteInt32BigEndian(span.Slice(8, 4), bits[2]);
                BinaryPrimitives.WriteInt32BigEndian(span.Slice(12, 4), bits[3]);
            }
            else
            {
                MemoryMarshal.Write(span, in value);
            }

            _bufferWriter.Advance(16);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void WritePrimitive(CborPrimitive primitive)
        {
            WriteHeader(CborMajorType.Primitive, (byte)primitive);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void WriteHeader(CborMajorType majorType, byte additionalValue)
        {
            byte header = (byte)(((byte)majorType) << 5 | (additionalValue & 0x1f));
            WriteRawByte(header);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void WriteRawByte(byte b)
        {
            Span<byte> buffer = _bufferWriter.GetSpan(1);
            buffer[0] = b;
            _bufferWriter.Advance(1);
        }
    }
}
