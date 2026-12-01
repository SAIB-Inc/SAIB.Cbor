namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a signed 64-bit integer to and from CBOR.</summary>
    public class Int64Converter : CborConverterBase<long>
    {
        /// <inheritdoc />
        public override long Read(ref CborReader reader)
        {
            return reader.ReadInt64();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, long value)
        {
            writer.WriteInt64(value);
        }
    }
}
