using SAIB.Cbor.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an enum to and from CBOR, as its integer value or as its name.</summary>
    /// <typeparam name="T">The enum type.</typeparam>
    public class EnumConverter<T> : CborConverterBase<T> where T : struct
    {
        private readonly ByteBufferDictionary<T> names2Values = new ByteBufferDictionary<T>();
        private readonly Dictionary<T, ReadOnlyMemory<byte>> values2Names;

        private readonly CborOptions _options;

        /// <summary>Creates the converter and collects the names and values of the enum.</summary>
        /// <param name="options">The options that choose between names and integers when writing.</param>
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public EnumConverter(CborOptions options)
        {
            _options = options;

            string[] names = Enum.GetNames(typeof(T));
            T[] values = Enum.GetValues(typeof(T)).Cast<T>().ToArray();

            values2Names = new Dictionary<T, ReadOnlyMemory<byte>>(names.Length);

            for (int i = 0; i < names.Length; i++)
            {
                T value = values[i];
                ReadOnlyMemory<byte> name = Encoding.ASCII.GetBytes(names[i]);

                names2Values.Add(name.Span, value);
                values2Names[value] = name;
            }
        }

        /// <summary>Reads an enum from an integer or from a text string holding a name.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <returns>The enum value read.</returns>
        public override T Read(ref CborReader reader)
        {
            switch (reader.GetCurrentDataItemType())
            {
                case CborDataItemType.Unsigned:
                case CborDataItemType.Signed:
                    return ReadInt32(ref reader);

                case CborDataItemType.String:
                    return ReadString(ref reader);

                default:
                    throw new NotSupportedException();
            }
        }

        /// <summary>Reads an enum from a text string holding the name of a value.</summary>
        /// <param name="reader">The reader positioned at the text string.</param>
        /// <returns>The enum value read.</returns>
        public T ReadString(ref CborReader reader)
        {
            ReadOnlySpan<byte> rawName = reader.ReadRawString();
            if (!names2Values.TryGetValue(rawName, out T enumValue))
            {
                throw reader.BuildException($"Unknown name {Encoding.ASCII.GetString(rawName)} for enum {typeof(T).Name}");
            }

            return enumValue;
        }

        /// <summary>Reads an enum from an integer.</summary>
        /// <param name="reader">The reader positioned at the integer.</param>
        /// <returns>The enum value read.</returns>
        public T ReadInt32(ref CborReader reader)
        {
            int value = (int)reader.ReadInt64();
            return Unsafe.As<int, T>(ref value);
        }

        /// <summary>Writes an enum as a name or as an integer, as the enum format of the options says.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        public override void Write(ref CborWriter writer, T value)
        {
            if (_options.EnumFormat == ValueFormat.WriteToString)
            {
                WriteString(ref writer, value);
            }
            else
            {
                WriteInt32(ref writer, value);
            }
        }

        /// <summary>Writes an enum value as its name, or as an integer when the value has no name.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        public void WriteString(ref CborWriter writer, T value)
        {
            if (values2Names.TryGetValue(value, out ReadOnlyMemory<byte> name))
            {
                writer.WriteString(name.Span);
            }
            else
            {
                WriteInt32(ref writer, value);
            }
        }

        /// <summary>Writes an enum value as an integer.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="value">The value to write.</param>
        public void WriteInt32(ref CborWriter writer, T value)
        {
            writer.WriteInt64(Unsafe.As<T, int>(ref value));
        }
    }
}
