namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an unsigned 64-bit integer to and from CBOR.</summary>
    public class UInt64Converter : CborConverterBase<ulong>
    {
        /// <inheritdoc />
        public override ulong Read(ref CborReader reader)
        {
            return reader.ReadUInt64();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, ulong value)
        {
            writer.WriteUInt64(value);
        }
    }
}
