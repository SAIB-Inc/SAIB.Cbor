namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a single-precision number to and from CBOR.</summary>
    public class SingleConverter : CborConverterBase<float>
    {
        /// <inheritdoc />
        public override float Read(ref CborReader reader)
        {
            return reader.ReadSingle();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, float value)
        {
            writer.WriteSingle(value);
        }
    }
}
