namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a decimal number to and from CBOR.</summary>
    public class DecimalConverter : CborConverterBase<decimal>
    {
        /// <inheritdoc />
        public override decimal Read(ref CborReader reader)
        {
            return reader.ReadDecimal();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, decimal value)
        {
            writer.WriteDecimal(value);
        }
    }
}
