namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a character to and from a CBOR text string.</summary>
    public class CharConverter : CborConverterBase<char>
    {
        /// <inheritdoc />
        public override char Read(ref CborReader reader)
        {
            return reader.ReadChar();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, char value)
        {
            writer.WriteChar(value);
        }
    }
}
