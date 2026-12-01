namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an unsigned 32-bit integer to and from CBOR.</summary>
    public class UInt32Converter : CborConverterBase<uint>
    {
        /// <inheritdoc />
        public override uint Read(ref CborReader reader)
        {
            return reader.ReadUInt32();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, uint value)
        {
            writer.WriteUInt32(value);
        }
    }
}
