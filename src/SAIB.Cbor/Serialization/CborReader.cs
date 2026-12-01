using SAIB.Cbor.Util;
using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Unicode;

namespace SAIB.Cbor.Serialization
{
    /// <summary>The kind of the data item at the reader's position.</summary>
    public enum CborDataItemType
    {
        /// <summary>A boolean.</summary>
        Boolean,
        /// <summary>A null or an undefined.</summary>
        Null,
        /// <summary>A signed integer.</summary>
        Signed,
        /// <summary>An unsigned integer.</summary>
        Unsigned,
        /// <summary>A single-precision floating-point number.</summary>
        Single,
        /// <summary>A double-precision floating-point number.</summary>
        Double,
        /// <summary>A text string.</summary>
        String,
        /// <summary>A byte string.</summary>
        ByteString,
        /// <summary>An array.</summary>
        Array,
        /// <summary>A map.</summary>
        Map,
        /// <summary>A break marker that ends an indefinite-length array or map.</summary>
        Break,

        /// <summary>A decimal number.</summary>
        Decimal
    }

    /// <summary>Receives the parts of a map while it is read.</summary>
    /// <typeparam name="TC">The type of the context passed along.</typeparam>
    public interface ICborMapReader<TC>
    {
        /// <summary>Called once when the map starts.</summary>
        /// <param name="size">The number of items in the map, or -1 when the length is indefinite.</param>
        /// <param name="context">The context passed along.</param>
        void ReadBeginMap(int size, ref TC context);
        /// <summary>Called for each item of the map; the implementation reads the key and the value.</summary>
        /// <param name="reader">The reader positioned at the item.</param>
        /// <param name="context">The context passed along.</param>
        void ReadMapItem(ref CborReader reader, ref TC context);
    }

    /// <summary>Receives the parts of an array while it is read.</summary>
    /// <typeparam name="TC">The type of the context passed along.</typeparam>
    public interface ICborArrayReader<TC>
    {
        /// <summary>Called once when the array starts.</summary>
        /// <param name="size">The number of items in the array, or -1 when the length is indefinite.</param>
        /// <param name="context">The context passed along.</param>
        void ReadBeginArray(int size, ref TC context);
        /// <summary>Called for each item of the array; the implementation reads the item.</summary>
        /// <param name="reader">The reader positioned at the item.</param>
        /// <param name="context">The context passed along.</param>
        void ReadArrayItem(ref CborReader reader, ref TC context);
    }

    /// <summary>The state of a <see cref="CborReader"/>.</summary>
    public enum CborReaderState
    {
        /// <summary>No data item has been started.</summary>
        Start,
        /// <summary>The header byte of a data item has been read.</summary>
        Header,
        /// <summary>The data of a data item is being read.</summary>
        Data
    }

    /// <summary>The header of a data item: its major type and its additional information.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 2)]
    public struct CborReaderHeader
    {
        /// <summary>The major type of the data item.</summary>
        [FieldOffset(0)]
        public CborMajorType MajorType;

        /// <summary>The additional information of the header, such as a length or a small value.</summary>
        [FieldOffset(1)]
        public byte AdditionalValue;

        /// <summary>The additional information of the header read as a primitive kind; it overlaps <see cref="AdditionalValue"/>.</summary>
        [FieldOffset(1)]
        public CborPrimitive Primitive;
    }

    /// <summary>A saved position of a <see cref="CborReader"/> that it can return to.</summary>
    public ref struct CborReaderBookmark
    {
        /// <summary>The buffer being read, when the reader works on a span.</summary>
        public ReadOnlySpan<byte> buffer;
        /// <summary>The buffer being read, when the reader works on a sequence.</summary>
        public ReadOnlySequence<byte>? sequence;
        /// <summary>The offset of the next byte to read.</summary>
        public int currentPos;
        /// <summary>The length of the buffer.</summary>
        public int length;
        /// <summary>The sequence reader state, when the reader works on a sequence.</summary>
        public SequenceReader<byte> sequenceReader;
        /// <summary>The state of the reader.</summary>
        public CborReaderState state;
        /// <summary>The header of the data item being read.</summary>
        public CborReaderHeader header;
        /// <summary>The number of items left in the current array or map.</summary>
        public int remainingItemCount;
    }

    /// <summary>Reads CBOR data items from a buffer, from a span or from a sequence.</summary>
    public ref struct CborReader
    {
        private const int CHUNK_SIZE = 1024;
        private const byte INDEFINITE_LENGTH = 31;
        private const int DEFAULT_MAX_SKIP_DEPTH = int.MaxValue;
        private const int SCRATCH_BUFFER_SIZE = 16; // This is enough for storing decimal bytes

        private ReadOnlySpan<byte> _buffer;
        private ReadOnlySequence<byte>? _sequence;
        private int _currentPos;
        private int _length;
        private SequenceReader<byte> _sequenceReader;
        private CborReaderState _state;
        private CborReaderHeader _header;
        private int _remainingItemCount;
        private byte[]? _scratchBuffer;

        /// <summary>True when there are bytes left to read.</summary>
        public bool DataAvailable => _currentPos < _length;

        /// <summary>The bytes that are left to read; it is only available when the reader works on a span.</summary>
        public ReadOnlySpan<byte> Buffer => _sequence.HasValue
            ? throw new InvalidOperationException("Buffer is not available when reader is operating on a sequence buffer")
            : _buffer.Slice(_currentPos);

        /// <summary>Creates a reader over a span.</summary>
        /// <param name="buffer">The CBOR data to read.</param>
        public CborReader(ReadOnlySpan<byte> buffer)
        {
            _buffer = buffer;
            _sequence = null;
            _currentPos = 0;
            _length = buffer.Length;
            _sequenceReader = default;
            _state = CborReaderState.Start;
            _header = new CborReaderHeader();
            _remainingItemCount = 0;
            _scratchBuffer = null;
        }

        /// <summary>Creates a reader over a sequence.</summary>
        /// <param name="buffer">The CBOR data to read.</param>
        public CborReader(ReadOnlySequence<byte> buffer)
        {
            _buffer = ReadOnlySpan<byte>.Empty;
            _sequence = buffer;
            _currentPos = 0;
            _length = (int)buffer.Length;
            _sequenceReader = new SequenceReader<byte>(buffer);
            _state = CborReaderState.Start;
            _header = new CborReaderHeader();
            _remainingItemCount = 0;
            _scratchBuffer = null;
        }

        /// <summary>Reads a semantic tag when the next data item has one.</summary>
        /// <param name="semanticTag">The tag number, or 0 when there is none.</param>
        /// <returns>True when a tag was read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryReadSemanticTag(out ulong semanticTag)
        {
            if (Accept(CborMajorType.SemanticTag))
            {
                semanticTag = ReadInteger();
                _state = CborReaderState.Data;
                return true;
            }

            semanticTag = 0;
            return false;
        }

        /// <summary>Gets the kind of the next data item, after any semantic tag, without consuming it.</summary>
        /// <returns>The kind of the data item.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CborDataItemType GetCurrentDataItemType()
        {
            SkipSemanticTag();
            CborReaderHeader header = GetHeader();

            switch (header.MajorType)
            {
                case CborMajorType.PositiveInteger:
                    return CborDataItemType.Unsigned;

                case CborMajorType.NegativeInteger:
                    return CborDataItemType.Signed;

                case CborMajorType.ByteString:
                case CborMajorType.TextString:
                    if (header.AdditionalValue == INDEFINITE_LENGTH)
                        ValidateIndefiniteStringAhead();
                    return header.MajorType == CborMajorType.TextString ? CborDataItemType.String : CborDataItemType.ByteString;

                case CborMajorType.Array:
                    return CborDataItemType.Array;

                case CborMajorType.Map:
                    return CborDataItemType.Map;

                case CborMajorType.SemanticTag:
                    Advance(1);
                    return GetCurrentDataItemType();

                case CborMajorType.Primitive:
                    switch (header.Primitive)
                    {
                        case CborPrimitive.True:
                        case CborPrimitive.False:
                            return CborDataItemType.Boolean;

                        case CborPrimitive.Null:
                        case CborPrimitive.Undefined:
                            return CborDataItemType.Null;

                        case CborPrimitive.HalfFloat:
                        case CborPrimitive.SingleFloat:
                            return CborDataItemType.Single;

                        case CborPrimitive.DoubleFloat:
                            return CborDataItemType.Double;

                        case CborPrimitive.DecimalFloat:
                            return CborDataItemType.Decimal;

                        case CborPrimitive.Break:
                            return CborDataItemType.Break;

                        default:
                            ThrowCbor("Primitive not supported");
                            return default; // Unreachable
                    }

                default:
                    ThrowCbor("Major type not supported");
                    return default; // Unreachable
            }
        }

        // Keep the reader copy out of the caller's frame when the type peek is inlined.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private readonly void ValidateIndefiniteStringAhead()
        {
            CborReader reader = this;
            reader.SkipDataItem(maxDepth: 1);
        }

        /// <summary>Saves the position of the reader.</summary>
        /// <returns>The saved position.</returns>
        public CborReaderBookmark GetBookmark()
        {
            CborReaderBookmark bookmark;

            bookmark.buffer = _buffer;
            bookmark.sequence = _sequence;
            bookmark.currentPos = _currentPos;
            bookmark.length = _length;
            bookmark.sequenceReader = _sequenceReader;
            bookmark.state = _state;
            bookmark.header = _header;
            bookmark.remainingItemCount = _remainingItemCount;

            return bookmark;
        }

        /// <summary>Returns to a position saved with <see cref="GetBookmark"/>.</summary>
        /// <param name="bookmark">The saved position.</param>
        public void ReturnToBookmark(CborReaderBookmark bookmark)
        {
            _buffer = bookmark.buffer;
            _sequence = bookmark.sequence;
            _currentPos = bookmark.currentPos;
            _length = bookmark.length;
            _sequenceReader = bookmark.sequenceReader;
            _state = bookmark.state;
            _header = bookmark.header;
            _remainingItemCount = bookmark.remainingItemCount;
        }

        /// <summary>Reads the start of an array, after any semantic tag.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadBeginArray()
        {
            SkipSemanticTag();
            Expect(CborMajorType.Array);
        }

        /// <summary>Reads the start of a map, after any semantic tag.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadBeginMap()
        {
            SkipSemanticTag();
            Expect(CborMajorType.Map);
        }

        /// <summary>Reads a null, after any semantic tag, when the next data item is one.</summary>
        /// <returns>True when a null was read; false when the next data item is not null.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ReadNull()
        {
            SkipSemanticTag();
            return Accept(CborPrimitive.Null);
        }

        /// <summary>Reads a boolean, after any semantic tag.</summary>
        /// <returns>The boolean value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ReadBoolean()
        {
            SkipSemanticTag();
            if (Accept(CborPrimitive.True))
            {
                return true;
            }

            Expect(CborPrimitive.False);
            return false;
        }

        /// <summary>Reads an unsigned 64-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong ReadUInt64()
        {
            SkipSemanticTag();
            return ReadUnsigned(ulong.MaxValue);
        }

        /// <summary>Reads a signed 64-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long ReadInt64()
        {
            SkipSemanticTag();
            return ReadSigned(long.MaxValue);
        }

        /// <summary>Reads an unsigned 32-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint ReadUInt32()
        {
            SkipSemanticTag();
            return (uint)ReadUnsigned(uint.MaxValue);
        }

        /// <summary>Reads a signed 32-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ReadInt32()
        {
            SkipSemanticTag();
            return (int)ReadSigned(int.MaxValue);
        }

        /// <summary>Reads an unsigned 16-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ushort ReadUInt16()
        {
            SkipSemanticTag();
            return (ushort)ReadUnsigned(ushort.MaxValue);
        }

        /// <summary>Reads a signed 16-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short ReadInt16()
        {
            SkipSemanticTag();
            return (short)ReadSigned(short.MaxValue);
        }

        /// <summary>Reads an unsigned 8-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte ReadByte()
        {
            SkipSemanticTag();
            return (byte)ReadUnsigned(byte.MaxValue);
        }

        /// <summary>Reads a signed 8-bit integer, after any semantic tag.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public sbyte ReadSByte()
        {
            SkipSemanticTag();
            return (sbyte)ReadSigned(sbyte.MaxValue);
        }

        /// <summary>Reads a text string.</summary>
        /// <returns>The decoded text, or null when the next data item is a null.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string? ReadString()
        {
            if (ReadNull())
            {
                return null;
            }

            Expect(CborMajorType.TextString);
            return Encoding.UTF8.GetString(ReadSizeAndBytes(allowScratchBuffer: true));
        }

        /// <summary>Reads a text string that holds a single character.</summary>
        /// <returns>The character read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public char ReadChar()
        {
            ReadOnlySpan<byte> bytes = ReadRawString();
            char result;
            unsafe
            {
                fixed (byte* rawBytes = bytes)
                {
                    try
                    {
                        Encoding.UTF8.GetChars(rawBytes, bytes.Length, &result, 1);
                    }
                    catch (ArgumentException)
                    {
                        throw new CborException("Cannot read single char from buffer");
                    }
                }
            }
            return result;
        }

        /// <summary>Reads a text string as its raw UTF-8 bytes.</summary>
        /// <returns>The bytes of the text, or an empty span when the next data item is a null.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<byte> ReadRawString()
        {
            if (ReadNull())
            {
                return null;
            }

            Expect(CborMajorType.TextString);
            return ReadSizeAndBytes(allowScratchBuffer: false);
        }

        /// <summary>Reads a byte string, after any semantic tag.</summary>
        /// <returns>The bytes of the byte string.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<byte> ReadByteString()
        {
            SkipSemanticTag();
            Expect(CborMajorType.ByteString);
            return ReadSizeAndBytes(allowScratchBuffer: false);
        }

        /// <summary>
        /// Reads a byte string and returns the content as a byte array.
        /// For indefinite-length byte strings, avoids the extra copy that
        /// ReadByteString().ToArray() would incur.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte[] ReadByteStringToArray()
        {
            SkipSemanticTag();
            Expect(CborMajorType.ByteString);
            int size = ReadSize();
            if (size == -1)
            {
                return ReadIndefiniteString(CborMajorType.ByteString);
            }
            return ReadBytes(size, allowScratchBuffer: false).ToArray();
        }

        /// <summary>Reads a byte string, after any semantic tag, as a sequence.</summary>
        /// <returns>The bytes of the byte string.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySequence<byte> ReadByteStringSequence()
        {
            SkipSemanticTag();
            Expect(CborMajorType.ByteString);
            return ReadSizeAndSequence();
        }

        /// <summary>Reads a half-precision number, after any semantic tag; integers and numeric text are converted.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Half ReadHalf()
        {
            SkipSemanticTag();
            CborReaderHeader header = GetHeader();

            switch (header.MajorType)
            {
                case CborMajorType.PositiveInteger:
                    return (Half)ReadInteger();

                case CborMajorType.NegativeInteger:
                    return (Half)(-1L - (long)ReadInteger());

                case CborMajorType.TextString:
                    ReadOnlySpan<byte> buffer = ReadSizeAndBytes(true);
                    if (!Utf8Parser.TryParse(buffer, out double value, out int bytesConsumed))
                    {
                        ThrowCbor($"Cannot parse half from {Encoding.ASCII.GetString(buffer)}");
                    }
                    return (Half)value;

                case CborMajorType.Primitive:
                    {
                        switch (header.Primitive)
                        {
                            case CborPrimitive.HalfFloat:
                                return InternalReadHalf();

                            case CborPrimitive.SingleFloat:
                                return (Half)InternalReadSingle();

                            case CborPrimitive.DoubleFloat:
                                return (Half)InternalReadDouble();

                            default:
                                ThrowCbor($"Invalid primitive {header.Primitive}");
                                return default; // Unreachable
                        }
                    }

                default:
                    ThrowCbor($"Invalid major type {header.MajorType}");
                    return default; // Unreachable
            }
        }

        /// <summary>Reads a single-precision number, after any semantic tag; integers and numeric text are converted.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float ReadSingle()
        {
            SkipSemanticTag();
            CborReaderHeader header = GetHeader();

            switch (header.MajorType)
            {
                case CborMajorType.PositiveInteger:
                    return ReadInteger();

                case CborMajorType.NegativeInteger:
                    return -1L - (long)ReadInteger();

                case CborMajorType.TextString:
                    ReadOnlySpan<byte> buffer = ReadSizeAndBytes(true);
                    if (!Utf8Parser.TryParse(buffer, out float value, out int bytesConsumed))
                    {
                        ThrowCbor($"Cannot parse single from {Encoding.ASCII.GetString(buffer)}");
                    }
                    return value;

                case CborMajorType.Primitive:
                    {
                        switch (header.Primitive)
                        {
                            case CborPrimitive.HalfFloat:
                                return (float)InternalReadHalf();

                            case CborPrimitive.SingleFloat:
                                return InternalReadSingle();

                            case CborPrimitive.DoubleFloat:
                                return (float)InternalReadDouble();

                            default:
                                ThrowCbor($"Invalid primitive {header.Primitive}");
                                return default; // Unreachable
                        }
                    }

                default:
                    ThrowCbor($"Invalid major type {header.MajorType}");
                    return default; // Unreachable
            }
        }

        /// <summary>Reads a double-precision number, after any semantic tag; integers and numeric text are converted.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double ReadDouble()
        {
            SkipSemanticTag();
            CborReaderHeader header = GetHeader();

            switch (header.MajorType)
            {
                case CborMajorType.PositiveInteger:
                    return ReadInteger();

                case CborMajorType.NegativeInteger:
                    return -1L - (long)ReadInteger();

                case CborMajorType.TextString:
                    ReadOnlySpan<byte> buffer = ReadSizeAndBytes(true);
                    if (!Utf8Parser.TryParse(buffer, out double value, out int bytesConsumed))
                    {
                        ThrowCbor($"Cannot parse double from {Encoding.ASCII.GetString(buffer)}");
                    }
                    return value;

                case CborMajorType.Primitive:
                    {
                        switch (header.Primitive)
                        {
                            case CborPrimitive.HalfFloat:
                                return (double)InternalReadHalf();

                            case CborPrimitive.SingleFloat:
                                return InternalReadSingle();

                            case CborPrimitive.DoubleFloat:
                                return InternalReadDouble();

                            default:
                                ThrowCbor($"Invalid primitive {header.Primitive}");
                                return default; // Unreachable
                        }
                    }

                default:
                    ThrowCbor($"Invalid major type {header.MajorType}");
                    return default; // Unreachable
            }
        }

        /// <summary>Reads a decimal number, after any semantic tag; integers, floating-point numbers and numeric text are converted.</summary>
        /// <returns>The value read.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public decimal ReadDecimal()
        {
            SkipSemanticTag();
            CborReaderHeader header = GetHeader();

            switch (header.MajorType)
            {
                case CborMajorType.PositiveInteger:
                    return ReadInteger();

                case CborMajorType.NegativeInteger:
                    return -1L - (long)ReadInteger();

                case CborMajorType.TextString:
                    ReadOnlySpan<byte> buffer = ReadSizeAndBytes(true);
                    if (!Utf8Parser.TryParse(buffer, out decimal value, out int bytesConsumed))
                    {
                        ThrowCbor($"Cannot parse decimal from {Encoding.ASCII.GetString(buffer)}");
                    }
                    return value;

                case CborMajorType.Primitive:
                    {
                        switch (header.Primitive)
                        {
                            case CborPrimitive.HalfFloat:
                                return (decimal)(float)InternalReadHalf();

                            case CborPrimitive.SingleFloat:
                                return Convert.ToDecimal(InternalReadSingle());

                            case CborPrimitive.DoubleFloat:
                                return Convert.ToDecimal(InternalReadDouble());

                            case CborPrimitive.DecimalFloat:
                                return InternalReadDecimal();

                            default:
                                ThrowCbor($"Invalid primitive {header.Primitive}");
                                return default; // Unreachable
                        }
                    }

                default:
                    ThrowCbor($"Invalid major type {header.MajorType}");
                    return default; // Unreachable
            }
        }

        /// <summary>Reads the length of a string, array or map.</summary>
        /// <returns>The length, or -1 when the length is indefinite.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ReadSize()
        {
            if (GetHeader().AdditionalValue == INDEFINITE_LENGTH)
            {
                _state = CborReaderState.Data;
                return -1;
            }

            return (int)ReadInteger(int.MaxValue);
        }

        /// <summary>Reads a whole map and passes its parts to a map reader.</summary>
        /// <typeparam name="TC">The type of the context passed along.</typeparam>
        /// <param name="mapReader">The object that receives the map.</param>
        /// <param name="context">The context passed along.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadMap<TC>(ICborMapReader<TC> mapReader, ref TC context)
        {
            ReadBeginMap();

            int previousRemainingItemCount = _remainingItemCount;
            _remainingItemCount = ReadSize();

            mapReader.ReadBeginMap(_remainingItemCount, ref context);

            while (MoveNextMapItem())
            {
                mapReader.ReadMapItem(ref this, ref context);
            }

            _state = CborReaderState.Start;
            _remainingItemCount = previousRemainingItemCount;
        }

        /// <summary>Tells whether the current map has another item.</summary>
        /// <returns>True when another item can be read.</returns>
        public bool MoveNextMapItem()
        {
            return MoveNextMapItem(ref _remainingItemCount);
        }

        /// <summary>Tells whether a map has another item, counting down the items left.</summary>
        /// <param name="remainingItemCount">The number of items left; it is decreased when an item is available.</param>
        /// <returns>True when another item can be read.</returns>
        public bool MoveNextMapItem(ref int remainingItemCount)
        {
            if (remainingItemCount == 0 || remainingItemCount < 0 && GetCurrentDataItemType() == CborDataItemType.Break)
            {
                return false;
            }

            remainingItemCount--;
            return true;
        }

        /// <summary>Reads a whole array and passes its parts to an array reader.</summary>
        /// <typeparam name="TC">The type of the context passed along.</typeparam>
        /// <param name="arrayReader">The object that receives the array.</param>
        /// <param name="context">The context passed along.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadArray<TC>(ICborArrayReader<TC> arrayReader, ref TC context)
        {
            ReadBeginArray();

            int size = ReadSize();

            arrayReader.ReadBeginArray(size, ref context);

            while (size > 0 || size < 0 && GetCurrentDataItemType() != CborDataItemType.Break)
            {
                arrayReader.ReadArrayItem(ref this, ref context);
                size--;
            }

            _state = CborReaderState.Start;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ulong ReadUnsigned(ulong maxValue)
        {
            CborReaderHeader header = GetHeader();

            switch (header.MajorType)
            {
                case CborMajorType.PositiveInteger:
                    return ReadInteger(maxValue);

                default:
                    ThrowCbor($"Invalid major type {header.MajorType}");
                    return default; // Unreachable
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private long ReadSigned(long maxValue)
        {
            CborReaderHeader header = GetHeader();

            switch (header.MajorType)
            {
                case CborMajorType.PositiveInteger:
                    return (long)ReadInteger((ulong)maxValue);

                case CborMajorType.NegativeInteger:
                    return -1L - (long)ReadInteger((ulong)maxValue);

                default:
                    ThrowCbor($"Invalid major type {header.MajorType}");
                    return default; // Unreachable
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ulong ReadInteger(ulong maxValue = ulong.MaxValue)
        {
            CborReaderHeader header = GetHeader();

            ulong value;

            switch (header.AdditionalValue)
            {
                // 8 bits
                case 24:
                    value = ReadBytes(1)[0];
                    break;

                // 16 bits
                case 25:
                    value = BinaryPrimitives.ReadUInt16BigEndian(ReadBytes(2));
                    break;

                // 32 bits
                case 26:
                    value = BinaryPrimitives.ReadUInt32BigEndian(ReadBytes(4));
                    break;

                // 64 bits
                case 27:
                    value = BinaryPrimitives.ReadUInt64BigEndian(ReadBytes(8));
                    break;

                case 28:
                case 29:
                case 30:
                case 31:
                    ThrowCbor($"Unexpected additional value {header.AdditionalValue}");
                    value = default; // Unreachable
                    break;

                default:
                    value = header.AdditionalValue;
                    _state = CborReaderState.Data;
                    break;
            }

            if (value > maxValue)
            {
                ThrowCbor("Invalid signed integer");
            }

            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Half InternalReadHalf()
        {
            ReadOnlySpan<byte> bytes = ReadBytes(2);
            return HalfHelpers.ReadHalf(bytes);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private float InternalReadSingle()
        {
            ReadOnlySpan<byte> bytes = ReadBytes(4);

            if (BitConverter.IsLittleEndian)
            {
                uint value = BinaryPrimitives.ReadUInt32BigEndian(bytes);
                unsafe
                {
                    return *(float*)(&value);
                }
            }
            else
            {
                return MemoryMarshal.Read<float>(bytes);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private double InternalReadDouble()
        {
            ReadOnlySpan<byte> bytes = ReadBytes(8);

            if (BitConverter.IsLittleEndian)
            {
                ulong value = BinaryPrimitives.ReadUInt64BigEndian(bytes);
                unsafe
                {
                    return *(double*)(&value);
                }
            }
            else
            {
                return MemoryMarshal.Read<double>(bytes);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private decimal InternalReadDecimal()
        {
            ReadOnlySpan<byte> bytes = ReadBytes(16);

            if (BitConverter.IsLittleEndian)
            {
                int i1 = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(0, 4));
                int i0 = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(4, 4));
                int i2 = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(8, 4));
                int i3 = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(12, 4));

                return new decimal(new int[] { i0, i1, i2, i3 });
            }
            else
            {
                return MemoryMarshal.Read<decimal>(bytes);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ReadOnlySpan<byte> ReadSizeAndBytes(bool allowScratchBuffer)
        {
            // Callers have already cached the initial header byte, before the length argument.
            int itemOffset = _currentPos - 1;
            int size = ReadSize();

            if (size == -1)
            {
                return ReadIndefiniteString(_header.MajorType);
            }

            if (_header.MajorType != CborMajorType.TextString)
                return ReadBytes(size, allowScratchBuffer);

            ExpectLength(size);
            ReadOnlySpan<byte> text = GetBytes(size, allowScratchBuffer);
            if (!Utf8.IsValid(text))
                throw BuildException("Invalid UTF-8 in definite-length text string", itemOffset, isDefinitive: true);
            Advance(size);
            return text;
        }

        private byte[] ReadIndefiniteString(CborMajorType majorType)
        {
            byte[]? rented = null;
            int totalLength = 0;

            try
            {
                while (true)
                {
                    CborReaderHeader chunkHeader = GetHeader();
                    if (chunkHeader.MajorType == CborMajorType.Primitive && chunkHeader.Primitive == CborPrimitive.Break)
                        break;

                    ValidateStringChunkHeader(chunkHeader, majorType);
                    int chunkSize = ReadSize();
                    if (chunkSize == 0)
                        continue;

                    ExpectLength(chunkSize);
                    ReadOnlySpan<byte> chunk = GetBytes(chunkSize, allowScratchBuffer: false);
                    if (majorType == CborMajorType.TextString)
                        ValidateTextStringChunk(chunk);
                    Advance(chunkSize);

                    int requiredLength = totalLength + chunkSize;
                    if (rented == null)
                    {
                        rented = ArrayPool<byte>.Shared.Rent(Math.Max(requiredLength, 256));
                    }
                    else if (requiredLength > rented.Length)
                    {
                        byte[] newRented = ArrayPool<byte>.Shared.Rent(requiredLength * 2);
                        rented.AsSpan(0, totalLength).CopyTo(newRented);
                        ArrayPool<byte>.Shared.Return(rented);
                        rented = newRented;
                    }

                    chunk.CopyTo(rented.AsSpan(totalLength));
                    totalLength += chunkSize;
                }

                _state = CborReaderState.Start;

                if (totalLength == 0)
                {
                    return [];
                }

                byte[] result = new byte[totalLength];
                rented.AsSpan(0, totalLength).CopyTo(result);
                return result;
            }
            finally
            {
                if (rented != null)
                {
                    ArrayPool<byte>.Shared.Return(rented);
                }
            }
        }

        private const string InvalidTextChunk = "Invalid UTF-8 in indefinite-length text string chunk";

        private void ValidateStringChunkHeader(CborReaderHeader header, CborMajorType outerMajorType)
        {
            if (header.MajorType != outerMajorType || header.AdditionalValue == INDEFINITE_LENGTH)
                ThrowCbor("Invalid indefinite-length string chunk");
        }

        private void ValidateTextStringChunk(ReadOnlySpan<byte> chunk)
        {
            if (!Utf8.IsValid(chunk))
                ThrowCbor(InvalidTextChunk);
        }

        private void ValidateTextStringChunk(int length)
        {
            if (!_sequence.HasValue || _sequenceReader.UnreadSpan.Length >= length)
            {
                ValidateTextStringChunk(GetBytes(length));
                return;
            }

            // A UTF-8 scalar may span physical buffers, but not CBOR chunks.
            // Limit lookahead to this chunk and keep the main reader at its payload start.
            var sequenceReader = _sequenceReader;
            Span<byte> prefix = stackalloc byte[4];
            while (length > 0)
            {
                Span<byte> scalar = prefix.Slice(0, Math.Min(length, prefix.Length));
                sequenceReader.TryCopyTo(scalar);
                if (Rune.DecodeFromUtf8(scalar, out _, out int consumed) != OperationStatus.Done)
                    ThrowCbor(InvalidTextChunk);
                sequenceReader.Advance(consumed);
                length -= consumed;
            }
        }

        /// <summary>Skips the next data item and returns its encoded bytes.</summary>
        /// <param name="advance">True to move past the item; false to leave the reader where it was.</param>
        /// <returns>The bytes of the data item.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<byte> ReadDataItem(bool advance = true)
        {
            int positionBefore = _currentPos;
            var stateBefore = _state;
            var headerBefore = _header;

            int headerOffset = _state == CborReaderState.Header ? 1 : 0;
            int currentDataItemPos = _currentPos - headerOffset;

            SkipDataItem();

            int size = _currentPos - currentDataItemPos;

            if (!advance)
            {
                _currentPos = positionBefore;
                _state = stateBefore;
                _header = headerBefore;
            }

            return _buffer.Slice(currentDataItemPos, size);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ReadOnlySequence<byte> ReadSizeAndSequence()
        {
            int size = ReadSize();

            if (size == -1)
            {
                return new ReadOnlySequence<byte>(ReadIndefiniteString(CborMajorType.ByteString));
            }

            ExpectLength(size);

            ReadOnlySequence<byte> sequence;

            if (_sequence.HasValue)
            {
                sequence = _sequence.Value.Slice(_currentPos, size);
            }
            else
            {
                var buffer = new byte[size];
                _buffer.Slice(_currentPos, size).CopyTo(buffer);
                sequence = new ReadOnlySequence<byte>(buffer);
            }

            Advance(size);

            return sequence;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private CborReaderHeader GetHeader()
        {
            if (_state == CborReaderState.Header)
            {
                return _header;
            }

            byte headerByte = ReadBytes(1)[0];
            _header.MajorType = (CborMajorType)((headerByte >> 5) & 0x07);
            _header.AdditionalValue = (byte)(headerByte & 0x1f);

            if (_header.MajorType > CborMajorType.Max)
            {
                ThrowCbor($"Invalid major type {_header.MajorType}");
            }

            _state = CborReaderState.Header;

            return _header;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ReadOnlySpan<byte> ReadBytes(int length, bool allowScratchBuffer = true)
        {
            ExpectLength(length);
            ReadOnlySpan<byte> slice = GetBytes(length, allowScratchBuffer);
            Advance(length);
            return slice;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private CborMajorType GetCurrentMajorType()
        {
            ExpectLength(1);
            byte headerByte = GetBytes(1)[0];
            CborMajorType majorType = (CborMajorType)((headerByte >> 5) & 0x07);

            if (majorType > CborMajorType.Max)
            {
                ThrowCbor($"Invalid major type {majorType}");
            }

            return majorType;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void SkipSemanticTag()
        {
            if (Accept(CborMajorType.SemanticTag))
            {
                ReadInteger();
                _state = CborReaderState.Data;
                return;
            }
        }

        private struct SkipFrame
        {
            public long Remaining;
            public CborMajorType MajorType;
            public bool ExpectingValue;
        }

        /// <summary>Skips one data item without a default nesting limit.</summary>
        /// <remarks>
        /// Use <see cref="SkipDataItem(int)"/> to impose a limit. Compared with 2.0.0,
        /// malformed breaks and reserved primitive headers 0xFD/0xFE are rejected;
        /// nested tags, simple-value payloads and indefinite text strings are skipped correctly.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SkipDataItem()
        {
            SkipDataItem(DEFAULT_MAX_SKIP_DEPTH);
        }

        /// <summary>
        /// Skips one data item without recursion. Arrays, maps, tags and indefinite
        /// strings consume depth; scalars have depth zero.
        /// </summary>
        /// <remarks>
        /// The parameterless overload is unbounded. Malformed breaks and reserved
        /// primitive headers 0xFD/0xFE are rejected; root-break cursor consumption is preserved.
        /// Skipping, type peeking and raw item slicing do not validate definite-length UTF-8; all three validate each indefinite text chunk.
        /// </remarks>
        [SkipLocalsInit]
        public void SkipDataItem(int maxDepth)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);

            Span<SkipFrame> frames = stackalloc SkipFrame[(int)Math.Min((long)maxDepth + 1, 32)];
            frames[0] = new SkipFrame { Remaining = 1, MajorType = CborMajorType.SemanticTag };
            SkipFrame[]? rented = null;
            int depth = 0;
            try
            {
                while (depth >= 0)
                {
                    ref SkipFrame frame = ref frames[depth];
                    if (frame.Remaining == 0)
                    {
                        if (depth > 0 && frame.MajorType != CborMajorType.SemanticTag)
                            _state = CborReaderState.Start;
                        depth--;
                        continue;
                    }

                    CborReaderHeader header = GetHeader();
                    if (header.MajorType == CborMajorType.Primitive && header.Primitive == CborPrimitive.Break)
                    {
                        if (depth == 0)
                        {
                            _state = CborReaderState.Data;
                            return;
                        }
                        if (frame.Remaining >= 0 || frame.ExpectingValue)
                            ThrowCbor("Unexpected break");
                        _state = CborReaderState.Start;
                        depth--;
                        continue;
                    }
                    if (frame.MajorType is CborMajorType.ByteString or CborMajorType.TextString)
                        ValidateStringChunkHeader(header, frame.MajorType);

                    if (frame.Remaining > 0)
                        frame.Remaining--;
                    else if (frame.MajorType == CborMajorType.Map)
                        frame.ExpectingValue = !frame.ExpectingValue;

                    long children;
                    switch (header.MajorType)
                    {
                        case CborMajorType.PositiveInteger:
                        case CborMajorType.NegativeInteger:
                            ReadInteger();
                            continue;
                        case CborMajorType.ByteString:
                        case CborMajorType.TextString:
                            int length = ReadSize();
                            if (length >= 0)
                            {
                                ExpectLength(length);
                                if (frame.MajorType == CborMajorType.TextString)
                                    ValidateTextStringChunk(length);
                                Advance(length);
                                continue;
                            }
                            children = -1;
                            break;
                        case CborMajorType.Array:
                        case CborMajorType.Map:
                            int size = ReadSize();
                            children = size < 0 ? -1 : (long)size * (header.MajorType == CborMajorType.Map ? 2 : 1);
                            break;
                        case CborMajorType.SemanticTag:
                            ReadInteger();
                            children = 1;
                            break;
                        case CborMajorType.Primitive:
                            if (header.AdditionalValue < (byte)CborPrimitive.SimpleValue)
                            {
                                _state = CborReaderState.Data;
                                continue;
                            }
                            int payloadSize = header.Primitive switch
                            {
                                CborPrimitive.SimpleValue => 1,
                                CborPrimitive.HalfFloat => 2,
                                CborPrimitive.SingleFloat => 4,
                                CborPrimitive.DoubleFloat => 8,
                                CborPrimitive.DecimalFloat => 16,
                                _ => throw BuildException("Primitive not supported")
                            };
                            ExpectLength(payloadSize);
                            Advance(payloadSize);
                            continue;
                        default:
                            throw BuildException("Major type not supported");
                    }

                    if (depth == maxDepth)
                        ThrowCbor("Maximum nesting depth exceeded");
                    if (depth + 1 == frames.Length)
                    {
                        int capacity = checked((int)Math.Min((long)frames.Length * 2, (long)maxDepth + 1));
                        SkipFrame[] next = ArrayPool<SkipFrame>.Shared.Rent(capacity);
                        frames.CopyTo(next);
                        if (rented != null)
                            ArrayPool<SkipFrame>.Shared.Return(rented);
                        rented = next;
                        frames = next;
                    }
                    frames[++depth] = new SkipFrame { Remaining = children, MajorType = header.MajorType };
                }
            }
            finally
            {
                if (rented != null)
                    ArrayPool<SkipFrame>.Shared.Return(rented);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool Accept(CborPrimitive primitive)
        {
            if (Accept(CborMajorType.Primitive) && _header.Primitive == primitive)
            {
                _state = CborReaderState.Data;
                return true;
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Expect(CborPrimitive primitive)
        {
            if (!Accept(primitive))
            {
                ThrowCbor($"Expected primitive {primitive} ({(byte)primitive})");
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool Accept(CborMajorType majorType)
        {
            return GetHeader().MajorType == majorType;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Expect(CborMajorType majorType)
        {
            if (!Accept(majorType))
            {
                ThrowCbor($"Expected major type {majorType} ({(byte)majorType})");
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ExpectLength(int length)
        {
            int remaining = _length - _currentPos;
            if (remaining < length)
            {
                ThrowCbor($"Unexpected end of buffer");
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ReadOnlySpan<byte> GetBytes(int length, bool allowScratchBuffer = true)
        {
            if (!_sequence.HasValue)
            {
                return _buffer.Slice(_currentPos, length);
            }

            if (_sequenceReader.UnreadSpan.Length >= length)
            {
                return _sequenceReader.UnreadSpan.Slice(0, length);
            }
            else if (allowScratchBuffer && length <= SCRATCH_BUFFER_SIZE)
            {
                byte[] scratchBuffer = _scratchBuffer ??= new byte[SCRATCH_BUFFER_SIZE];
                Span<byte> span = scratchBuffer.AsSpan(0, length);
                _sequenceReader.TryCopyTo(span);
                return span;
            }
            else
            {
                byte[] array = new byte[length];
                _sequenceReader.TryCopyTo(array);
                return array;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Advance(int length)
        {
            if (_state == CborReaderState.Header)
            {
                _state = CborReaderState.Data;
            }
            _currentPos += length;

            if (_sequence.HasValue)
            {
                _sequenceReader.Advance(length);
            }
        }

        /// <summary>Creates an exception that carries the current offset of the reader.</summary>
        /// <param name="message">The error message.</param>
        /// <returns>The new exception.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CborException BuildException(string message) => BuildException(message, _currentPos);

        private static CborException BuildException(string message, int offset, bool isDefinitive = false) =>
            new CborException($"[{offset}] {message}", offset, isDefinitive);

        private void ThrowCbor(string message)
        {
            throw BuildException(message);
        }

        private void ThrowNotSupported()
        {
            throw new NotSupportedException();
        }
    }
}
