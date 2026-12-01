namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Reads and writes values as CBOR, without a static type.</summary>
    public interface ICborConverter
    {
        /// <summary>Reads a value.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <returns>The value read, or null.</returns>
        object? Read(ref CborReader reader);
        /// <summary>Writes a value.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        void Write(ref CborWriter writer, object value);
    }

    /// <summary>Reads and writes values of type T as CBOR.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    public interface ICborConverter<T> : ICborConverter
    {
        /// <summary>Reads a value.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <returns>The value read.</returns>
        new T Read(ref CborReader reader);
        /// <summary>Writes a value.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        void Write(ref CborWriter writer, T value);
        /// <summary>Writes a value with a given length mode.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        /// <param name="lengthMode">The length mode for arrays and maps; the default mode defers to the options.</param>
        void Write(ref CborWriter writer, T value, LengthMode lengthMode);
    }

    /// <summary>The base class of converters for type T.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    public abstract class CborConverterBase<T> : ICborConverter<T>
    {
        object? ICborConverter.Read(ref CborReader reader)
        {
            return Read(ref reader);
        }

        /// <summary>Reads a value.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <returns>The value read.</returns>
        public abstract T Read(ref CborReader reader);

        void ICborConverter.Write(ref CborWriter writer, object value)
        {
            Write(ref writer, (T)value);
        }

        /// <summary>Writes a value with the default length mode.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        public virtual void Write(ref CborWriter writer, T value)
        {
            Write(ref writer, value, LengthMode.Default);
        }

        /// <summary>Writes a value with a given length mode, which applies to arrays and maps and is ignored for other values.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        /// <param name="lengthMode">The length mode for arrays and maps.</param>
        public virtual void Write(ref CborWriter writer, T value, LengthMode lengthMode)
        {
            Write(ref writer, value);
        }
    }
}
