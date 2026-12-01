namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a signed 8-bit integer to and from CBOR.</summary>
    public class SByteConverter : CborConverterBase<sbyte>
    {
        /// <inheritdoc />
        public override sbyte Read(ref CborReader reader)
        {
            return reader.ReadSByte();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, sbyte value)
        {
            writer.WriteSByte(value);
        }
    }
}
