using System;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a block of bytes to and from a CBOR byte string.</summary>
    public class ReadOnlyMemoryConverter : CborConverterBase<ReadOnlyMemory<byte>>
    {
        /// <inheritdoc />
        public override ReadOnlyMemory<byte> Read(ref CborReader reader)
        {
            return new ReadOnlyMemory<byte>(reader.ReadByteString().ToArray());
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, ReadOnlyMemory<byte> value)
        {
            writer.WriteByteString(value.Span);
        }
    }
}
