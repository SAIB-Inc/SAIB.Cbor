namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a signed 16-bit integer to and from CBOR.</summary>
    public class Int16Converter : CborConverterBase<short>
    {
        /// <inheritdoc />
        public override short Read(ref CborReader reader)
        {
            return reader.ReadInt16();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, short value)
        {
            writer.WriteInt16(value);
        }
    }
}
