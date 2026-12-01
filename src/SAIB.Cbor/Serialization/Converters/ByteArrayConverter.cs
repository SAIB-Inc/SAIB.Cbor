namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a byte array to and from a CBOR byte string.</summary>
    public class ByteArrayConverter : CborConverterBase<byte[]>
    {
        /// <inheritdoc />
        public override byte[] Read(ref CborReader reader)
        {
            return reader.ReadByteString().ToArray();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, byte[] value)
        {
            writer.WriteByteString(value);
        }
    }
}
