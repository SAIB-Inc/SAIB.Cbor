namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a boolean to and from a CBOR boolean.</summary>
    public class BooleanConverter : CborConverterBase<bool>
    {
        /// <inheritdoc />
        public override bool Read(ref CborReader reader)
        {
            return reader.ReadBoolean();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, bool value)
        {
            writer.WriteBoolean(value);
        }
    }
}
