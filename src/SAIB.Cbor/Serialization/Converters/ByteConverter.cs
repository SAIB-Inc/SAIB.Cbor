namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an unsigned 8-bit integer to and from CBOR.</summary>
    public class ByteConverter : CborConverterBase<byte>
    {
        /// <inheritdoc />
        public override byte Read(ref CborReader reader)
        {
            return reader.ReadByte();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, byte value)
        {
            writer.WriteByte(value);
        }
    }
}
