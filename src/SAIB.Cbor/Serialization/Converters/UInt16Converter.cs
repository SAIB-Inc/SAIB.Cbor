namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an unsigned 16-bit integer to and from CBOR.</summary>
    public class UInt16Converter : CborConverterBase<ushort>
    {
        /// <inheritdoc />
        public override ushort Read(ref CborReader reader)
        {
            return reader.ReadUInt16();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, ushort value)
        {
            writer.WriteUInt16(value);
        }
    }
}
