namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a signed 32-bit integer to and from CBOR.</summary>
    public class Int32Converter : CborConverterBase<int>
    {
        /// <inheritdoc />
        public override int Read(ref CborReader reader)
        {
            return reader.ReadInt32();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, int value)
        {
            writer.WriteInt32(value);
        }
    }
}
