namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts a nullable value to and from CBOR, writing null as a CBOR null.</summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    public sealed class NullableConverter<T> : CborConverterBase<T?> where T : struct
    {
        private readonly ICborConverter<T> _cborConverter;

        /// <summary>Creates the converter.</summary>
        /// <param name="options">The options of the converter.</param>
        public NullableConverter(CborOptions options)
        {
            this._cborConverter = options.Registry.ConverterRegistry.Lookup<T>();
        }

        /// <inheritdoc />
        public override T? Read(ref CborReader reader)
        {
            if (reader.ReadNull())
            {
                return default;
            }

            return this._cborConverter.Read(ref reader);
        }


        /// <inheritdoc />
        public override void Write(ref CborWriter writer, T? value)
        {
            if (value is null)
            {
                writer.WriteNull();
                return;
            }

            this._cborConverter.Write(ref writer, value.Value);
        }
    }
}
