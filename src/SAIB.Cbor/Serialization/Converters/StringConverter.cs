namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a string to and from a CBOR text string.</summary>
    public class StringConverter : CborConverterBase<string?>
    {
        /// <inheritdoc />
        public override string? Read(ref CborReader reader)
        {
            return reader.ReadString();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, string? value)
        {
            writer.WriteString(value);
        }
    }
}
