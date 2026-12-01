namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a double-precision number to and from CBOR.</summary>
    public class DoubleConverter : CborConverterBase<double>
    {
        /// <inheritdoc />
        public override double Read(ref CborReader reader)
        {
            return reader.ReadDouble();
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, double value)
        {
            writer.WriteDouble(value);
        }
    }
}
