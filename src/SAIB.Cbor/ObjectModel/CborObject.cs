using SAIB.Cbor.Serialization;
using SAIB.Cbor.Serialization.Converters;
using SAIB.Cbor.Util;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Text;
using CborPair = System.Collections.Generic.KeyValuePair<SAIB.Cbor.ObjectModel.CborValue, SAIB.Cbor.ObjectModel.CborValue>;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR map: a dictionary of data items that can also be read and written as a dynamic object.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborObject :
        CborValue,
        IComparable<CborObject>,
        IEquatable<CborObject>,
        IDictionary<CborValue, CborValue>
    {
        private readonly Dictionary<CborValue, CborValue> _pairs;

        /// <inheritdoc />
        public override CborValueType Type => CborValueType.Object;
        /// <inheritdoc />
        public ICollection<CborValue> Keys => _pairs.Keys;
        /// <inheritdoc />
        public ICollection<CborValue> Values => _pairs.Values;
        /// <inheritdoc />
        public int Count => _pairs.Count;
        /// <inheritdoc />
        public bool IsReadOnly => false;

        /// <summary>Creates an empty map.</summary>
        public CborObject()
        {
            _pairs = new Dictionary<CborValue, CborValue>();
        }

        /// <summary>Creates a map holding the given pairs.</summary>
        /// <param name="pairs">The pairs of the map, copied as given.</param>
        public CborObject(IDictionary<CborValue, CborValue> pairs)
        {
            _pairs = new Dictionary<CborValue, CborValue>(pairs);
        }

        /// <summary>Converts a dictionary to a CBOR map.</summary>
        /// <param name="pairs">The pairs of the map.</param>
        /// <returns>The new CBOR map.</returns>
        public static implicit operator CborObject(Dictionary<CborValue, CborValue> pairs)
        {
            return new CborObject(pairs);
        }

        /// <summary>The value stored under the given name; a null value is stored as CBOR null.</summary>
        /// <param name="name">The key of the pair.</param>
        public CborValue this[CborValue name]
        {
            get => _pairs[name];
            set => _pairs[name] = value ?? Null;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder("{");

            bool separator = false;

            foreach (CborPair pair in _pairs)
            {
                if (separator)
                {
                    sb.Append(',');
                }

                separator = true;

                sb.AppendFormat(CultureInfo.InvariantCulture, "{0}:{1}", pair.Key, pair.Value);
            }

            sb.Append('}');

            return sb.ToString();
        }

        /// <inheritdoc />
        public override int CompareTo(CborValue? other)
        {
            if (other == null)
            {
                return 1;
            }

            if (other is CborObject otherObject)
            {
                return CompareTo(otherObject);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborObject? other)
        {
            if (other == null)
            {
                return 1;
            }

            using var enumerator = _pairs.GetEnumerator();
            using var otherEnumerator = other._pairs.GetEnumerator();
            while (true)
            {
                bool hasNext = enumerator.MoveNext();
                bool otherHasNext = otherEnumerator.MoveNext();
                if (!hasNext && !otherHasNext) { return 0; }
                if (!hasNext) { return -1; }
                if (!otherHasNext) { return 1; }

                CborPair pair = enumerator.Current;
                CborPair otherPair = otherEnumerator.Current;
                int result = pair.Key.CompareTo(otherPair.Key);
                if (result != 0) { return result; }
                result = pair.Value.CompareTo(otherPair.Value);
                if (result != 0) { return result; }
            }
        }

        /// <inheritdoc />
        public bool Equals(CborObject? other)
        {
            return other != null && _pairs.SequenceEqual(other._pairs);
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborObject value))
            {
                return false;
            }

            return Equals(value);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            int hash = 17;
            hash = 37 * hash + Type.GetHashCode();

            foreach (CborPair pair in _pairs)
            {
                hash = 37 * hash + pair.Key.GetHashCode();
                hash = 37 * hash + pair.Value.GetHashCode();
            }

            return hash;
        }

        /// <inheritdoc />
        public void Add(CborValue key, CborValue value)
        {
            _pairs.Add(key, value ?? Null);
        }

        /// <inheritdoc />
        public bool ContainsKey(CborValue key)
        {
            return _pairs.ContainsKey(key);
        }

        /// <inheritdoc />
        public bool Remove(CborValue key)
        {
            return _pairs.Remove(key);
        }

        /// <inheritdoc />
        public bool TryGetValue(CborValue key, [NotNullWhen(true)] out CborValue? value)
        {
            if (!_pairs.TryGetValue(key, out CborValue? result))
            {
                value = null!;
                return false;
            }

            value = result;
            return true;
        }

        /// <inheritdoc />
        public void Add(CborPair pair)
        {
            ((ICollection<CborPair>)_pairs)
                .Add(pair.Value != null ? pair : new CborPair(pair.Key, Null));
        }

        /// <inheritdoc />
        public void Clear()
        {
            _pairs.Clear();
        }

        /// <inheritdoc />
        public bool Contains(CborPair pair)
        {
            return ((ICollection<CborPair>)_pairs).Contains(pair);
        }

        /// <inheritdoc />
        public void CopyTo(CborPair[] array, int arrayIndex)
        {
            ((ICollection<CborPair>)_pairs).CopyTo(array, arrayIndex);
        }

        /// <inheritdoc />
        public bool Remove(CborPair pair)
        {
            return ((ICollection<CborPair>)_pairs).Remove(pair);
        }

        /// <inheritdoc />
        public IEnumerator<CborPair> GetEnumerator()
        {
            return _pairs.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return ((IEnumerable)_pairs).GetEnumerator();
        }

        /// <summary>Creates a CBOR map from an object by writing it with its converter and reading the result back.</summary>
        /// <typeparam name="T">The type of the object.</typeparam>
        /// <param name="obj">The object to convert.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The CBOR map for the object.</returns>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public static CborObject FromObject<T>(T obj, CborOptions? options = null)
        {
            options ??= CborOptions.Default;

            using ByteBufferWriter buffer = new ByteBufferWriter();
            ICborConverter<T> objectConverter = options.Registry.ConverterRegistry.Lookup<T>();
            CborWriter writer = new CborWriter(buffer);
            objectConverter.Write(ref writer, obj);

            ICborConverter<CborObject> cborObjectConverter = options.Registry.ConverterRegistry.Lookup<CborObject>();
            CborReader reader = new CborReader(buffer.WrittenSpan);
            return cborObjectConverter.Read(ref reader);
        }

        /// <summary>Converts the map to an object of type T by writing it and reading it back with the converter of T.</summary>
        /// <typeparam name="T">The type of the object to create.</typeparam>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The object read from the map.</returns>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public T ToObject<T>(CborOptions? options = null)
        {
            options ??= CborOptions.Default;

            using ByteBufferWriter buffer = new ByteBufferWriter();
            ICborConverter<CborObject> cborObjectConverter = options.Registry.ConverterRegistry.Lookup<CborObject>();
            CborWriter writer = new CborWriter(buffer);
            cborObjectConverter.Write(ref writer, this);

            ICborConverter<T> objectConverter = options.Registry.ConverterRegistry.Lookup<T>();
            CborReader reader = new CborReader(buffer.WrittenSpan);
            return objectConverter.Read(ref reader);
        }

        /// <inheritdoc />
        public override bool TryGetMember(GetMemberBinder binder, [MaybeNullWhen(false)] out object? result)
        {
            if (!TryGetValue(binder.Name, out CborValue? value))
            {
                return base.TryGetMember(binder, out result);
            }

            result = value;
            return true;
        }

        /// <inheritdoc />
        public override bool TrySetMember(SetMemberBinder binder, object? value)
        {
            if (value == null)
            {
                this[binder.Name] = CborValue.Null;
                return true;
            }

            switch (value)
            {
                case sbyte sByteValue:
                    this[binder.Name] = sByteValue;
                    return true;

                case byte byteValue:
                    this[binder.Name] = byteValue;
                    return true;

                case short shortValue:
                    this[binder.Name] = shortValue;
                    return true;

                case ushort ushortValue:
                    this[binder.Name] = ushortValue;
                    return true;

                case int intValue:
                    this[binder.Name] = intValue;
                    return true;

                case uint uintValue:
                    this[binder.Name] = uintValue;
                    return true;

                case long longValue:
                    this[binder.Name] = longValue;
                    return true;

                case ulong ulongValue:
                    this[binder.Name] = ulongValue;
                    return true;

                case decimal decimalValue:
                    this[binder.Name] = decimalValue;
                    return true;

                case float singleValue:
                    this[binder.Name] = singleValue;
                    return true;

                case double doubleValue:
                    this[binder.Name] = doubleValue;
                    return true;

                case bool boolValue:
                    this[binder.Name] = boolValue;
                    return true;

                case string stringValue:
                    this[binder.Name] = stringValue;
                    return true;

                case CborValue cborValue:
                    this[binder.Name] = cborValue;
                    return true;

                case int[] intArray:
                    this[binder.Name] = new CborArray(intArray.Select(i => (CborValue)i));
                    return true;
            }

            return base.TrySetMember(binder, value);
        }
    }
}
