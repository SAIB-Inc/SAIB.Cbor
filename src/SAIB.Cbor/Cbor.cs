using SAIB.Cbor.ObjectModel;
using SAIB.Cbor.Serialization;
using SAIB.Cbor.Serialization.Converters;
using SAIB.Cbor.Util;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace SAIB.Cbor
{
    /// <summary>Serializes and deserializes values to and from CBOR.</summary>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public static class Cbor
    {
        /// <summary>Deserializes a value of type T from a stream.</summary>
        /// <typeparam name="T">The type of the value to read.</typeparam>
        /// <param name="stream">The stream to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<T> DeserializeAsync<T>(
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            if (stream is MemoryStream ms && ms.TryGetBuffer(out ArraySegment<byte> buffer))
            {
                ReadOnlySpan<byte> span = new ReadOnlySpan<byte>(buffer.Array, buffer.Offset, buffer.Count);
                return new ValueTask<T>(Deserialize<T>(span, options));
            }

            ValueTask<IMemoryOwner<byte>> task = stream.ReadAsync(256, token);

            if (task.IsCompletedSuccessfully)
            {
                return new ValueTask<T>(Deserialize(task.Result));
            }

            return FinishDeserializeAsync(task);

            T Deserialize(IMemoryOwner<byte> memoryOwner)
            {
                using (memoryOwner)
                {
                    return Deserialize<T>(memoryOwner.Memory.Span, options);
                }
            }

            async ValueTask<T> FinishDeserializeAsync(ValueTask<IMemoryOwner<byte>> localTask)
            {
                return Deserialize(await localTask.ConfigureAwait(false));
            }
        }

        /// <summary>Deserializes a value of the given type from a stream.</summary>
        /// <param name="objectType">The type of the value to read.</param>
        /// <param name="stream">The stream to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<object?> DeserializeAsync(
            Type objectType,
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            if (stream is MemoryStream ms && ms.TryGetBuffer(out ArraySegment<byte> buffer))
            {
                ReadOnlySpan<byte> span = new ReadOnlySpan<byte>(buffer.Array, buffer.Offset, buffer.Count);
                return new ValueTask<object?>(Cbor.Deserialize(objectType, span, options));
            }

            ValueTask<IMemoryOwner<byte>> task = stream.ReadAsync(256, token);

            if (task.IsCompletedSuccessfully)
            {
                return new ValueTask<object?>(Deserialize(task.Result));
            }

            return FinishDeserializeAsync(task);

            object? Deserialize(IMemoryOwner<byte> memoryOwner)
            {
                using (memoryOwner)
                {
                    return Cbor.Deserialize(objectType, memoryOwner.Memory.Span, options);
                }
            }

            async ValueTask<object?> FinishDeserializeAsync(ValueTask<IMemoryOwner<byte>> localTask)
            {
                return Deserialize(await localTask.ConfigureAwait(false));
            }
        }

        /// <summary>Reads a pipe reader to its end and deserializes a value of type T from the data.</summary>
        /// <typeparam name="T">The type of the value to read.</typeparam>
        /// <param name="reader">The pipe reader to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<T> DeserializeAsync<T>(
            PipeReader reader,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            ValueTask<ReadOnlySequence<byte>> task = reader.FullReadAsync(token);

            if (task.IsCompletedSuccessfully)
            {
                ReadOnlySequence<byte> sequence = task.Result;
                T result = Deserialize<T>(sequence, options);
                reader.AdvanceTo(sequence.End);
                return new ValueTask<T>(result);
            }

            return FinishDeserializeAsync(task);

            async ValueTask<T> FinishDeserializeAsync(ValueTask<ReadOnlySequence<byte>> localTask)
            {
                ReadOnlySequence<byte> sequence = await localTask.ConfigureAwait(false);
                T result = Deserialize<T>(sequence, options);
                reader.AdvanceTo(sequence.End);
                return result;
            }
        }

        /// <summary>Reads a pipe reader to its end and deserializes a value of the given type from the data.</summary>
        /// <param name="objectType">The type of the value to read.</param>
        /// <param name="reader">The pipe reader to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<object?> DeserializeAsync(
            Type objectType,
            PipeReader reader,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            ValueTask<ReadOnlySequence<byte>> task = reader.FullReadAsync(token);

            if (task.IsCompletedSuccessfully)
            {
                ReadOnlySequence<byte> sequence = task.Result;
                object? result = Cbor.Deserialize(objectType, sequence, options);
                reader.AdvanceTo(sequence.End);
                return new ValueTask<object?>(result);
            }

            return FinishDeserializeAsync(task);

            async ValueTask<object?> FinishDeserializeAsync(ValueTask<ReadOnlySequence<byte>> localTask)
            {
                ReadOnlySequence<byte> sequence = await localTask.ConfigureAwait(false);
                object? result = Cbor.Deserialize(objectType, sequence, options);
                reader.AdvanceTo(sequence.End);
                return result;
            }
        }

        /// <summary>Deserializes every value of type T in a stream.</summary>
        /// <typeparam name="T">The type of the values to read.</typeparam>
        /// <param name="stream">The stream to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized values, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<T[]> DeserializeMultipleAsync<T>(
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            if (stream is MemoryStream ms && ms.TryGetBuffer(out ArraySegment<byte> buffer))
            {
                ReadOnlySpan<byte> span = new ReadOnlySpan<byte>(buffer.Array, buffer.Offset, buffer.Count);
                return new ValueTask<T[]>(DeserializeMultiple<T>(span, options));
            }

            ValueTask<AsyncReadResult> task = stream.ReadAndGivePreciseLengthAsync(256, token);

            if (task.IsCompletedSuccessfully)
            {
                return new ValueTask<T[]>(DeserializeMultiple(task.Result));
            }

            return FinishDeserializeAsync(task);

            T[] DeserializeMultiple(AsyncReadResult asyncResult)
            {
                if (asyncResult.MemoryOwner != null)
                {
                    using (asyncResult.MemoryOwner)
                    {
                        return DeserializeMultiple<T>(asyncResult.MemoryOwner.Memory.Span.Slice(0, asyncResult.DataRead), options);
                    }
                }
                else
                {
                    return Array.Empty<T>();
                }
            }

            async ValueTask<T[]> FinishDeserializeAsync(ValueTask<AsyncReadResult> localTask)
            {
                return DeserializeMultiple(await localTask.ConfigureAwait(false));
            }
        }

        /// <summary>Deserializes every non-null value of the given type in a stream; null items are left out.</summary>
        /// <param name="objectType">The type of the values to read.</param>
        /// <param name="stream">The stream to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized values that are not null, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<object[]> DeserializeMultipleAsync(
            Type objectType,
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            if (stream is MemoryStream ms && ms.TryGetBuffer(out ArraySegment<byte> buffer))
            {
                ReadOnlySpan<byte> span = new ReadOnlySpan<byte>(buffer.Array, buffer.Offset, buffer.Count);
                return new ValueTask<object[]>(Cbor.DeserializeMultiple(objectType, span, options));
            }

            ValueTask<AsyncReadResult> task = stream.ReadAndGivePreciseLengthAsync(256, token);

            if (task.IsCompletedSuccessfully)
            {
                return new ValueTask<object[]>(DeserializeMultiple(task.Result));
            }

            return FinishDeserializeMultipleAsync(task);

            object[] DeserializeMultiple(AsyncReadResult result)
            {
                if (result.MemoryOwner != null)
                {
                    using (result.MemoryOwner)
                    {
                        return Cbor.DeserializeMultiple(objectType, result.MemoryOwner.Memory.Span.Slice(0, result.DataRead), options);
                    }
                }
                else
                {
                    return Array.Empty<object>();
                }
            }

            async ValueTask<object[]> FinishDeserializeMultipleAsync(ValueTask<AsyncReadResult> localTask)
            {
                return DeserializeMultiple(await localTask.ConfigureAwait(false));
            }
        }

        /// <summary>Reads a pipe reader to its end and deserializes every value of type T in the data.</summary>
        /// <typeparam name="T">The type of the values to read.</typeparam>
        /// <param name="reader">The pipe reader to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized values, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<T[]> DeserializeMultipleAsync<T>(
            PipeReader reader,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            ValueTask<ReadOnlySequence<byte>> task = reader.FullReadAsync(token);

            if (task.IsCompletedSuccessfully)
            {
                ReadOnlySequence<byte> sequence = task.Result;
                T[] result = DeserializeMultiple<T>(sequence, options);
                reader.AdvanceTo(sequence.End);
                return new ValueTask<T[]>(result);
            }

            return FinishDeserializeMultipleAsync(task);

            async ValueTask<T[]> FinishDeserializeMultipleAsync(ValueTask<ReadOnlySequence<byte>> localTask)
            {
                ReadOnlySequence<byte> sequence = await localTask.ConfigureAwait(false);
                T[] result = DeserializeMultiple<T>(sequence, options);
                reader.AdvanceTo(sequence.End);
                return result;
            }
        }

        /// <summary>Reads a pipe reader to its end and deserializes every non-null value of the given type in the data; null items are left out.</summary>
        /// <param name="objectType">The type of the values to read.</param>
        /// <param name="reader">The pipe reader to read the CBOR data from.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the read.</param>
        /// <returns>The deserialized values that are not null, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ValueTask<object[]> DeserializeMultipleAsync(
            Type objectType,
            PipeReader reader,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            ValueTask<ReadOnlySequence<byte>> task = reader.FullReadAsync(token);

            if (task.IsCompletedSuccessfully)
            {
                ReadOnlySequence<byte> sequence = task.Result;
                object[] result = Cbor.DeserializeMultiple(objectType, sequence, options);
                reader.AdvanceTo(sequence.End);
                return new ValueTask<object[]>(result);
            }

            return FinishDeserializeMultipleAsync(task);

            async ValueTask<object[]> FinishDeserializeMultipleAsync(ValueTask<ReadOnlySequence<byte>> localTask)
            {
                ReadOnlySequence<byte> sequence = await localTask.ConfigureAwait(false);
                object[] result = Cbor.DeserializeMultiple(objectType, sequence, options);
                reader.AdvanceTo(sequence.End);
                return result;
            }
        }

        /// <summary>Deserializes a value of type T from a buffer.</summary>
        /// <typeparam name="T">The type of the value to read.</typeparam>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Deserialize<T>(
            ReadOnlySpan<byte> buffer,
            CborOptions? options = null)
        {
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            ICborConverter<T> converter = options.Registry.ConverterRegistry.Lookup<T>();
            return converter.Read(ref reader);
        }

        /// <summary>Deserializes a value of type T from a buffer sequence.</summary>
        /// <typeparam name="T">The type of the value to read.</typeparam>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Deserialize<T>(
            ReadOnlySequence<byte> buffer,
            CborOptions? options = null)
        {
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            ICborConverter<T> converter = options.Registry.ConverterRegistry.Lookup<T>();
            return converter.Read(ref reader);
        }

        /// <summary>Deserializes a value of the given type from a buffer.</summary>
        /// <param name="objectType">The type of the value to read.</param>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static object? Deserialize(
            Type objectType,
            ReadOnlySpan<byte> buffer,
            CborOptions? options = null)
        {
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            ICborConverter cborConverter = options.Registry.ConverterRegistry.Lookup(objectType);
            return cborConverter.Read(ref reader);
        }

        /// <summary>Deserializes a value of the given type from a buffer sequence.</summary>
        /// <param name="objectType">The type of the value to read.</param>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static object? Deserialize(
            Type objectType,
            ReadOnlySequence<byte> buffer,
            CborOptions? options = null)
        {
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            ICborConverter cborConverter = options.Registry.ConverterRegistry.Lookup(objectType);
            return cborConverter.Read(ref reader);
        }

        /// <summary>Deserializes every value of type T in a buffer.</summary>
        /// <typeparam name="T">The type of the values to read.</typeparam>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized values, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T[] DeserializeMultiple<T>(
            ReadOnlySpan<byte> buffer,
            CborOptions? options = null)
        {
            var list = new List<T>();
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            while (reader.DataAvailable)
            {
                ICborConverter<T> converter = options.Registry.ConverterRegistry.Lookup<T>();
                list.Add(converter.Read(ref reader));
            }
            return list.ToArray();
        }

        /// <summary>Deserializes every value of type T in a buffer sequence.</summary>
        /// <typeparam name="T">The type of the values to read.</typeparam>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized values, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T[] DeserializeMultiple<T>(
            ReadOnlySequence<byte> buffer,
            CborOptions? options = null)
        {
            var list = new List<T>();
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            while (reader.DataAvailable)
            {
                ICborConverter<T> converter = options.Registry.ConverterRegistry.Lookup<T>();
                list.Add(converter.Read(ref reader));
            }
            return list.ToArray();
        }

        /// <summary>Deserializes every non-null value of the given type in a buffer; null items are left out.</summary>
        /// <param name="objectType">The type of the values to read.</param>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized values that are not null, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static object[] DeserializeMultiple(
            Type objectType,
            ReadOnlySpan<byte> buffer,
            CborOptions? options = null)
        {
            var list = new List<object>();
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            while (reader.DataAvailable)
            {
                ICborConverter cborConverter = options.Registry.ConverterRegistry.Lookup(objectType);

                var obj = cborConverter.Read(ref reader);
                if (obj != null)
                {
                    list.Add(obj);
                }
            }
            return list.ToArray();
        }

        /// <summary>Deserializes every non-null value of the given type in a buffer sequence; null items are left out.</summary>
        /// <param name="objectType">The type of the values to read.</param>
        /// <param name="buffer">The CBOR data to read.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The deserialized values that are not null, in the order they appear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static object[] DeserializeMultiple(
            Type objectType,
            ReadOnlySequence<byte> buffer,
            CborOptions? options = null)
        {
            var list = new List<object>();
            options ??= CborOptions.Default;
            CborReader reader = new CborReader(buffer);
            while (reader.DataAvailable)
            {
                ICborConverter cborConverter = options.Registry.ConverterRegistry.Lookup(objectType);
                var obj = cborConverter.Read(ref reader);
                if (obj != null)
                {
                    list.Add(obj);
                }
            }
            return list.ToArray();
        }

        /// <summary>
        /// Deserializes the CBOR buffer to the given anonymous type.
        /// </summary>
        /// <typeparam name="T">The anonymous type to deserialize to. This can't be specified directly and will be inferred from the anonymous type passed as a parameter.</typeparam>
        /// <param name="buffer">The CBOR buffer to deserialize.</param>
        /// <param name="anonymousTypeObject">The anonymous type object.</param>
        /// <param name="options">The options used to deserialize the object. If this is null, default options will be used.</param>
        /// <returns>The deserialized anonymous type from the CBOR buffer.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T DeserializeAnonymousType<T>(
            ReadOnlySpan<byte> buffer, T anonymousTypeObject, CborOptions? options = null)
        {
            return Deserialize<T>(buffer, options);
        }

        /// <summary>Serializes a value of type T to a stream.</summary>
        /// <typeparam name="T">The type of the value to write.</typeparam>
        /// <param name="input">The value to write.</param>
        /// <param name="stream">The stream to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the write.</param>
        /// <returns>A task that completes when the data has been written to the stream.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task SerializeAsync<T>(
            T input,
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            using ByteBufferWriter bufferWriter = new ByteBufferWriter();
            Serialize(input, bufferWriter, options);
            return bufferWriter.CopyToAsync(stream, token);
        }

        /// <summary>Serializes a value of the given type to a stream.</summary>
        /// <param name="input">The value to write; a null value is written as CBOR null.</param>
        /// <param name="inputType">The type used to look up the converter.</param>
        /// <param name="stream">The stream to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the write.</param>
        /// <returns>A task that completes when the data has been written to the stream.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task SerializeAsync(
            object? input,
            Type inputType,
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            using ByteBufferWriter bufferWriter = new ByteBufferWriter();
            Serialize(input, inputType, bufferWriter, options);
            return bufferWriter.CopyToAsync(stream, token);
        }

        /// <summary>Serializes each item of an array of type T to a stream, one after the other.</summary>
        /// <typeparam name="T">The type of the values to write.</typeparam>
        /// <param name="input">The values to write.</param>
        /// <param name="stream">The stream to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the write.</param>
        /// <returns>A task that completes when the data has been written to the stream.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task SerializeMultipleAsync<T>(
            T[] input,
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            using ByteBufferWriter bufferWriter = new ByteBufferWriter();
            SerializeMultiple(input, bufferWriter, options);
            return bufferWriter.CopyToAsync(stream, token);
        }

        /// <summary>Serializes each item of an array of the given type to a stream, one after the other.</summary>
        /// <param name="input">The values to write.</param>
        /// <param name="inputType">The type used to look up the converter.</param>
        /// <param name="stream">The stream to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <param name="token">The token to cancel the write.</param>
        /// <returns>A task that completes when the data has been written to the stream.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task SerializeMultipleAsync(
            object[] input,
            Type inputType,
            Stream stream,
            CborOptions? options = null,
            CancellationToken token = default)
        {
            using ByteBufferWriter bufferWriter = new ByteBufferWriter();
            SerializeMultiple(input, inputType, bufferWriter, options);
            return bufferWriter.CopyToAsync(stream, token);
        }
        /// <summary>Serializes a value of type T to a buffer writer.</summary>
        /// <typeparam name="T">The type of the value to write.</typeparam>
        /// <param name="input">The value to write.</param>
        /// <param name="buffer">The buffer writer to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Serialize<T>(
            T input,
            in IBufferWriter<byte> buffer,
            CborOptions? options = null)
        {
            options ??= CborOptions.Default;
            CborWriter writer = new CborWriter(buffer);
            ICborConverter<T> converter = options.Registry.ConverterRegistry.Lookup<T>();
            converter.Write(ref writer, input);
        }

        /// <summary>Serializes a value of the given type to a buffer writer.</summary>
        /// <param name="input">The value to write; a null value is written as CBOR null.</param>
        /// <param name="inputType">The type used to look up the converter.</param>
        /// <param name="buffer">The buffer writer to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Serialize(
            object? input,
            Type inputType,
            in IBufferWriter<byte> buffer,
            CborOptions? options = null)
        {
            CborWriter writer = new CborWriter(buffer);
            if (input is null)
            {
                writer.WriteNull();
            }
            else
            {
                options ??= CborOptions.Default;
                ICborConverter converter = options.Registry.ConverterRegistry.Lookup(inputType);
                converter.Write(ref writer, input);
            }
        }

        /// <summary>Serializes each item of an array of type T to a buffer writer, one after the other.</summary>
        /// <typeparam name="T">The type of the values to write.</typeparam>
        /// <param name="input">The values to write.</param>
        /// <param name="buffer">The buffer writer to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SerializeMultiple<T>(
            T[] input,
            in IBufferWriter<byte> buffer,
            CborOptions? options = null)
        {
            options ??= CborOptions.Default;
            CborWriter writer = new CborWriter(buffer);
            ICborConverter<T> converter = options.Registry.ConverterRegistry.Lookup<T>();
            for (int i = 0; i < input.Length; i++)
            {
                converter.Write(ref writer, input[i]);
            }
        }


        /// <summary>Serializes each item of an array of the given type to a buffer writer, one after the other.</summary>
        /// <param name="input">The values to write; a null array is written as CBOR null.</param>
        /// <param name="inputType">The type used to look up the converter.</param>
        /// <param name="buffer">The buffer writer to write the CBOR data to.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SerializeMultiple(
            object[] input,
            Type inputType,
            in IBufferWriter<byte> buffer,
            CborOptions? options = null)
        {
            CborWriter writer = new CborWriter(buffer);
            if (input is null)
            {
                writer.WriteNull();
            }
            else
            {
                options ??= CborOptions.Default;
                ICborConverter converter = options.Registry.ConverterRegistry.Lookup(inputType);
                for (int i = 0; i < input.Length; i++)
                {
                    converter.Write(ref writer, input[i]);
                }
            }
        }

        /// <summary>
        /// Deserialize the next item of a CBOR sequence.
        /// </summary>
        /// <typeparam name="TItem">The type of item to read</typeparam>
        /// <param name="reader">The pipe reader to read the sequence from</param>
        /// <param name="options">The cbor options</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <returns>The next item in the sequence. default(TItem) is returned when no more items are available</returns>
        /// <exception cref="CborException">Thrown if the reader does not contain a valid cbor sequence</exception>
        public static async ValueTask<TItem?> ReadNextItemAsync<TItem>(PipeReader reader, CborOptions? options = null, CancellationToken cancellationToken = default)
        {
            while (true)
            {
                ReadResult result = await reader.ReadAsync(cancellationToken: cancellationToken);
                if (result.IsCanceled)
                {
                    await Task.FromCanceled(cancellationToken);
                }

                ReadOnlySequence<byte> buffer = result.Buffer;
                if (buffer.IsEmpty)
                {
                    return default;
                }

                try
                {
                    if (TryReadItem(buffer, options ?? CborOptions.Default, out TItem? item, out var consumed))
                    {
                        reader.AdvanceTo(buffer.GetPosition(offset: consumed));
                        result = default;
                        return item;
                    }
                    else
                    {
                        if (result.IsCompleted)
                        {
                            throw new CborException("Reader has completed with some buffer bytes but no item was read");
                        }

                        reader.AdvanceTo(buffer.Start, examined: buffer.End);
                        result = default;
                    }
                }
                catch (CborException error) when (error.IsDefinitive)
                {
                    // End the read without consuming the item or making the next read wait for new bytes.
                    reader.AdvanceTo(buffer.Start);
                    throw;
                }
                catch (Exception) when (!result.IsCompleted)
                {
                    // Eat exception, as there is more data in the pipe, and we want to try again.
                    // This is kind of naive, as the exception could be thrown either because
                    // the object is not complete -or- because something actually went
                    // wrong (IOException)
                    // 
                    // Anyways, if the pipe is complete, the exception will not be catched (see filter)

                    reader.AdvanceTo(buffer.Start, examined: buffer.End);
                    result = default;
                }
            }

            static bool TryReadItem(
                in ReadOnlySequence<byte> sequence,
                CborOptions options,
                out TItem? item,
                out int consumed)
            {
                CborReader reader = new CborReader(sequence);
                ICborConverter<TItem> converter = options.Registry.ConverterRegistry.Lookup<TItem>();

                try
                {
                    item = converter.Read(ref reader);
                    consumed = reader.GetBookmark().currentPos;
                    return true;
                }
                catch (CborException error) when (!error.IsDefinitive)
                {
                    item = default;
                    consumed = 0;
                    return false;
                }
            }
        }

        /// <summary>
        /// Converts a CBOR binary buffer to a Json string for debugging purposes
        /// </summary>
        /// <param name="buffer"></param>
        /// <param name="options"></param>
        /// <returns></returns>
        public static string? ToJson(
            ReadOnlySpan<byte> buffer,
            CborOptions? options = null)
        {
            return Deserialize<CborValue>(buffer, options)?.ToString();
        }
    }
}
