using SAIB.Cbor.Attributes;
using SAIB.Cbor.Serialization.Conventions;
using SAIB.Cbor.Serialization.Converters.Mappings;
using SAIB.Cbor.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Reads and writes objects member by member, without a static type.</summary>
    public interface IObjectConverter
    {
        /// <summary>Reads the value of a member found by name and sets it on an object; an unmatched name is handled as the options say.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="obj">The object whose member is set.</param>
        /// <param name="memberName">The name of the member, as UTF-8 bytes.</param>
        /// <param name="readMembers">The set that collects the members read, or null.</param>
        void ReadValue(ref CborReader reader, object obj, ReadOnlySpan<byte> memberName, HashSet<IMemberConverter> readMembers);
        /// <summary>Reads the value of a member found by index and sets it on an object; an unmatched index is handled as the options say.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="obj">The object whose member is set.</param>
        /// <param name="memberIndex">The index of the member.</param>
        /// <param name="readMembers">The set that collects the members read, or null.</param>
        void ReadValue(ref CborReader reader, object obj, int memberIndex, HashSet<IMemberConverter> readMembers);
        /// <summary>Reads the value of a member found by name without setting it.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="memberName">The name of the member, as UTF-8 bytes.</param>
        /// <param name="readMembers">The set that collects the members read, or null.</param>
        /// <param name="value">The value read, when the member was found.</param>
        /// <returns>True when the member was found.</returns>
        bool ReadValue(ref CborReader reader, ReadOnlySpan<byte> memberName, HashSet<IMemberConverter> readMembers, [MaybeNullWhen(false)] out object value);
        /// <summary>Reads the value of a member found by index without setting it.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="memberIndex">The index of the member.</param>
        /// <param name="readMembers">The set that collects the members read, or null.</param>
        /// <param name="value">The value read, when the member was found.</param>
        /// <returns>True when the member was found.</returns>
        bool ReadValue(ref CborReader reader, int memberIndex, HashSet<IMemberConverter> readMembers, [MaybeNullWhen(false)] out object value);
        /// <summary>The converters of the members that are written, in order.</summary>
        IReadOnlyList<IMemberConverter> MemberConvertersForWrite { get; }
        /// <summary>The converters of the members that are read, found by name.</summary>
        ByteBufferDictionary<IMemberConverter> MemberConvertersForRead { get; }
        /// <summary>The converters of the members that are read, found by index.</summary>
        Dictionary<int, IMemberConverter> MemberConvertersForReadByIndex { get; }
        /// <summary>The converters of the members that must be present when reading.</summary>
        IReadOnlyList<IMemberConverter> RequiredMemberConvertersForRead { get; }
        /// <summary>The mapping that describes the object.</summary>
        IObjectMapping ObjectMapping { get; }
    }

    /// <summary>Reads and writes objects of type T member by member, and can create an instance of T.</summary>
    /// <typeparam name="T">The type of the objects.</typeparam>
    public interface IObjectConverter<out T> : IObjectConverter
    {
        /// <summary>Creates a new instance of the object type.</summary>
        /// <returns>The new instance.</returns>
        T CreateInstance();
    }

    /// <summary>Converts an object to and from a CBOR map or array, as its object mapping describes.</summary>
    /// <typeparam name="T">The type of the objects.</typeparam>
    public class ObjectConverter<T> :
        CborConverterBase<T>,
        IObjectConverter<T>,
        ICborMapReader<ObjectConverter<T>.ReaderContext>,
        ICborMapWriter<ObjectConverter<T>.WriterContext>,
        ICborArrayReader<ObjectConverter<T>.ReaderContext>,
        ICborArrayWriter<ObjectConverter<T>.WriterContext>
    {
        /// <summary>The state kept while an object is read.</summary>
        public struct ReaderContext
        {
            /// <summary>The object being read.</summary>
            public T obj;
            /// <summary>The converter of the actual type of the object.</summary>
            public IObjectConverter<T> converter;
            /// <summary>The values of the creator parameters read so far, by name.</summary>
            public Dictionary<RawString, object>? creatorValues;
            /// <summary>The values of the other members read so far, by name; they are set once the object is created.</summary>
            public Dictionary<RawString, object>? regularValues;
            /// <summary>The values of the creator parameters read so far, by index.</summary>
            public Dictionary<int, object>? creatorValuesByIndex;
            /// <summary>The values of the other members read so far, by index; they are set once the object is created.</summary>
            public Dictionary<int, object>? regularValuesByIndex;
            /// <summary>The members read so far, kept when some members are required.</summary>
            public HashSet<IMemberConverter>? readMembers;
            /// <summary>The index of the next member to read.</summary>
            public int memberIndex;
        }

        /// <summary>The state kept while an object is written.</summary>
        public struct WriterContext
        {
            /// <summary>The options in use.</summary>
            public CborOptions options;
            /// <summary>The object being written.</summary>
            public T obj;
            /// <summary>The index of the next member to write.</summary>
            public int memberIndex;
            /// <summary>The converter of the actual type of the object.</summary>
            public IObjectConverter objectConverter;
            /// <summary>The length mode used to write the object.</summary>
            public LengthMode lengthMode;
        }

        private readonly ByteBufferDictionary<IMemberConverter> _memberConvertersForRead = new ByteBufferDictionary<IMemberConverter>();
        private readonly Dictionary<int, IMemberConverter> _memberConvertersForReadByIndex = new();
        /// <summary>The converters of the members that must be present when reading.</summary>
        public List<IMemberConverter> _requiredMemberConvertersForRead = new List<IMemberConverter>();
        private readonly List<IMemberConverter> _memberConvertersForWrite;
        private readonly CborOptions _options;
        private readonly SerializationRegistry _registry;
        private readonly IObjectMapping _objectMapping;
        private readonly Func<T>? _constructor;
        private readonly bool _isInterfaceOrAbstract;
        private readonly bool _isStruct;
        private readonly IDiscriminatorConvention? _discriminatorConvention;

        /// <inheritdoc />
        public IReadOnlyList<IMemberConverter> MemberConvertersForWrite => _memberConvertersForWrite;
        /// <inheritdoc />
        public ByteBufferDictionary<IMemberConverter> MemberConvertersForRead => _memberConvertersForRead;
        /// <inheritdoc />
        public Dictionary<int, IMemberConverter> MemberConvertersForReadByIndex => _memberConvertersForReadByIndex;
        /// <inheritdoc />
        public IReadOnlyList<IMemberConverter> RequiredMemberConvertersForRead => _requiredMemberConvertersForRead;
        /// <inheritdoc />
        public IObjectMapping ObjectMapping => _objectMapping;

        /// <summary>Creates the converter, finds the object mapping of T and builds the converters of its members.</summary>
        /// <param name="options">The options in use.</param>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public ObjectConverter(CborOptions options)
        {
            _options = options;
            _registry = options.Registry;
            _objectMapping = _registry.ObjectMappingRegistry.Lookup<T>();

            _memberConvertersForWrite = new List<IMemberConverter>();

            foreach (IMemberMapping memberMapping in _objectMapping.GetMemberMappingsForConverter(this))
            {
                IMemberConverter memberConverter = memberMapping.GenerateMemberConverter();

                bool isCreatorMember = false;

                switch (_objectMapping.ObjectFormat)
                {
                    case CborObjectFormat.StringKeyMap:
                        isCreatorMember = _objectMapping.IsCreatorMember(memberConverter.MemberName);
                        break;

                    case CborObjectFormat.IntKeyMap:
                    case CborObjectFormat.Array:
                        isCreatorMember = _objectMapping.IsCreatorMember(memberConverter.MemberIndex!.Value);
                        break;
                }

                if (memberMapping.CanBeDeserialized || isCreatorMember)
                {
                    switch (_objectMapping.ObjectFormat)
                    {
                        case CborObjectFormat.StringKeyMap:
                            _memberConvertersForRead.Add(memberConverter.MemberName, memberConverter);
                            break;
                        case CborObjectFormat.IntKeyMap:
                        case CborObjectFormat.Array:
                            if (memberConverter.MemberIndex.HasValue)
                            {
                                _memberConvertersForReadByIndex.Add(memberConverter.MemberIndex.Value, memberConverter);
                            }
                            break;
                    }

                    if (memberConverter.RequirementPolicy == RequirementPolicy.AllowNull
                        || memberConverter.RequirementPolicy == RequirementPolicy.Always)
                    {
                        _requiredMemberConvertersForRead.Add(memberConverter);
                    }
                }

                if (memberMapping.CanBeSerialized)
                {
                    _memberConvertersForWrite.Add(memberConverter);
                }
            }

            _isInterfaceOrAbstract = typeof(T).IsInterface || typeof(T).IsAbstract;
            _isStruct = typeof(T).IsStruct();

            if (!_isInterfaceOrAbstract && !_isStruct && _objectMapping.CreatorMapping == null)
            {
                ConstructorInfo? defaultConstructorInfo = typeof(T).GetConstructor(
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                    null,
                    Type.EmptyTypes,
                    null);

                if (defaultConstructorInfo == null)
                {
                    throw new CborException($"Cannot find a default constructor on type {typeof(T)}");
                }

                _constructor = defaultConstructorInfo.CreateDelegate<T>();
            }

            _discriminatorConvention = _registry.DiscriminatorConventionRegistry.GetConvention(typeof(T));
        }

        /// <inheritdoc />
        public T CreateInstance()
        {
            if (_isInterfaceOrAbstract || _constructor == null)
            {
                throw new CborException($"A CreatorMapping should be defined for interfaces or abstract classes ({typeof(T)})");
            }

            return _constructor();
        }

        /// <inheritdoc />
        public override T Read(ref CborReader reader)
        {
            if (reader.ReadNull())
            {
                return default!;
            }

            ReaderContext context = new ReaderContext
            {
                readMembers = _requiredMemberConvertersForRead.Count != 0 ? new HashSet<IMemberConverter>() : null
            };

            switch (_objectMapping.ObjectFormat)
            {
                case CborObjectFormat.StringKeyMap:
                    {
                        context.creatorValues = _objectMapping.CreatorMapping != null ? new() : null;
                        context.regularValues = _objectMapping.CreatorMapping != null ? new() : null;
                        reader.ReadMap(this, ref context);
                    }
                    break;
                case CborObjectFormat.IntKeyMap:
                    {
                        context.creatorValuesByIndex = _objectMapping.CreatorMapping != null ? new() : null;
                        context.regularValuesByIndex = _objectMapping.CreatorMapping != null ? new() : null;
                        reader.ReadMap(this, ref context);
                    }
                    break;
                case CborObjectFormat.Array:
                    {
                        context.creatorValuesByIndex = _objectMapping.CreatorMapping != null ? new() : null;
                        context.regularValuesByIndex = _objectMapping.CreatorMapping != null ? new() : null;
                        reader.ReadArray(this, ref context);
                    }
                    break;
            }

            if (context.converter == null)
            {
                context.converter = this;
            }
            IObjectMapping objectMapping = context.converter.ObjectMapping;

            if (objectMapping.CreatorMapping != null)
            {
                switch (_objectMapping.ObjectFormat)
                {
                    case CborObjectFormat.StringKeyMap:
                        {
                            context.obj = (T)objectMapping.CreatorMapping.CreateInstance(context.creatorValues!);
                            if (objectMapping.OnDeserializingMethod != null)
                            {
                                ((Action<T>)objectMapping.OnDeserializingMethod)(context.obj);
                            }

                            foreach (KeyValuePair<RawString, object> value in context.regularValues!)
                            {
                                if (!context.converter.MemberConvertersForRead.TryGetValue(value.Key.Buffer.Span, out IMemberConverter? memberConverter))
                                {
                                    // should not happen
                                    throw new CborException("Unexpected error");
                                }

                                memberConverter.Set(context.obj, value.Value);
                            }
                        }
                        break;
                    case CborObjectFormat.IntKeyMap:
                    case CborObjectFormat.Array:
                        {
                            context.obj = (T)objectMapping.CreatorMapping.CreateInstance(context.creatorValuesByIndex!);
                            if (objectMapping.OnDeserializingMethod != null)
                            {
                                ((Action<T>)objectMapping.OnDeserializingMethod)(context.obj);
                            }

                            foreach (KeyValuePair<int, object> value in context.regularValuesByIndex!)
                            {
                                if (!context.converter.MemberConvertersForReadByIndex.TryGetValue(value.Key, out IMemberConverter? memberConverter))
                                {
                                    // should not happen
                                    throw new CborException("Unexpected error");
                                }

                                memberConverter.Set(context.obj, value.Value);
                            }
                        }
                        break;
                }
            }

            if (context.readMembers != null)
            {
                foreach (IMemberConverter memberConverter in context.converter.RequiredMemberConvertersForRead)
                {
                    if (!context.readMembers.Contains(memberConverter))
                    {
                        throw new CborException($"Required property '{Encoding.UTF8.GetString(memberConverter.MemberName)}' not found in JSON.");
                    }
                }
            }

            if (objectMapping.OnDeserializedMethod != null)
            {
                ((Action<T>)objectMapping.OnDeserializedMethod)(context.obj);
            }

            return context.obj;
        }

        /// <inheritdoc />
        public void ReadValue(ref CborReader reader, object obj, ReadOnlySpan<byte> memberName, HashSet<IMemberConverter> readMembers)
        {
            T value = (T)obj;

            if (!_memberConvertersForRead.TryGetValue(memberName, out IMemberConverter? memberConverter))
            {
                HandleUnknownName(ref reader, typeof(T), memberName);
                reader.SkipDataItem();
            }
            else
            {
                if (readMembers != null)
                {
                    readMembers.Add(memberConverter);
                }
                memberConverter.Read(ref reader, value);
            }
        }
        /// <inheritdoc />
        public void ReadValue(ref CborReader reader, object obj, int memberIndex, HashSet<IMemberConverter> readMembers)
        {
            T value = (T)obj;

            if (!_memberConvertersForReadByIndex.TryGetValue(memberIndex, out IMemberConverter? memberConverter))
            {
                HandleUnknownIndex(ref reader, typeof(T), memberIndex);
                reader.SkipDataItem();
            }
            else
            {
                if (readMembers != null)
                {
                    readMembers.Add(memberConverter);
                }
                memberConverter.Read(ref reader, value);
            }
        }

        /// <inheritdoc />
        public bool ReadValue(ref CborReader reader, ReadOnlySpan<byte> memberName, HashSet<IMemberConverter> readMembers, [MaybeNullWhen(false)] out object value)
        {
            if (!_memberConvertersForRead.TryGetValue(memberName, out IMemberConverter? memberConverter))
            {
                HandleUnknownName(ref reader, typeof(T), memberName);
                reader.SkipDataItem();
                value = default!;
                return false;
            }
            else
            {
                if (readMembers != null)
                {
                    readMembers.Add(memberConverter);
                }
                value = memberConverter.Read(ref reader);
                return true;
            }
        }

        /// <inheritdoc />
        public bool ReadValue(ref CborReader reader, int memberIndex, HashSet<IMemberConverter> readMembers, [MaybeNullWhen(false)] out object value)
        {
            if (!_memberConvertersForReadByIndex.TryGetValue(memberIndex, out IMemberConverter? memberConverter))
            {
                HandleUnknownIndex(ref reader, typeof(T), memberIndex);
                reader.SkipDataItem();
                value = default!;
                return false;
            }
            else
            {
                if (readMembers != null)
                {
                    readMembers.Add(memberConverter);
                }
                value = memberConverter.Read(ref reader);
                return true;
            }
        }

        /// <inheritdoc />
        public override void Write(ref CborWriter writer, T value, LengthMode lengthMode)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            if (_objectMapping.OnSerializingMethod != null)
            {
                ((Action<T>)_objectMapping.OnSerializingMethod)(value);
            }

            WriterContext context = new WriterContext
            {
                options = _options,
                obj = value,
                lengthMode = lengthMode != LengthMode.Default
                    ? lengthMode : _objectMapping.LengthMode != LengthMode.Default
                        ? _objectMapping.LengthMode : _options.MapLengthMode
            };

            Type declaredType = typeof(T);
            Type actualType = value.GetType();

            if (_objectMapping.CreatorMapping == null && actualType != declaredType)
            {
                var converter = _registry.ConverterRegistry.Lookup(actualType);

                if (converter is IObjectConverter objectConverter)
                {
                    context.objectConverter = objectConverter;
                }
                else if (converter is not null)
                {
                    converter.Write(ref writer, value);
                    return;
                }
                else
                {
                    throw new CborException($"No converter found for type {actualType.Name}");
                }
            }
            else
            {
                context.objectConverter = this;
            }

            switch (_objectMapping.ObjectFormat)
            {
                case CborObjectFormat.StringKeyMap:
                case CborObjectFormat.IntKeyMap:
                    writer.WriteMap(this, ref context);
                    break;
                case CborObjectFormat.Array:
                    writer.WriteArray(this, ref context);
                    break;
            }

            if (_objectMapping.OnSerializedMethod != null)
            {
                ((Action<T>)_objectMapping.OnSerializedMethod)(value);
            }
        }

        void ICborMapReader<ReaderContext>.ReadBeginMap(int size, ref ReaderContext context)
        {
        }

        void ICborMapReader<ReaderContext>.ReadMapItem(ref CborReader reader, ref ReaderContext context)
        {
            ReadItem(ref reader, ref context);
        }

        void ICborArrayReader<ReaderContext>.ReadBeginArray(int size, ref ReaderContext context)
        {
        }

        void ICborArrayReader<ReaderContext>.ReadArrayItem(ref CborReader reader, ref ReaderContext context)
        {
            ReadItem(ref reader, ref context);
        }

        int ICborMapWriter<WriterContext>.GetMapSize(ref WriterContext context)
        {
            return GetSize(ref context);
        }

        bool ICborMapWriter<WriterContext>.WriteMapItem(ref CborWriter writer, ref WriterContext context)
        {
            return WriteItem(ref writer, ref context);
        }

        int ICborArrayWriter<WriterContext>.GetArraySize(ref WriterContext context)
        {
            return GetSize(ref context);
        }

        bool ICborArrayWriter<WriterContext>.WriteArrayItem(ref CborWriter writer, ref WriterContext context)
        {
            return WriteItem(ref writer, ref context);
        }

        private void ReadItem(ref CborReader reader, ref ReaderContext context)
        {
            if (context.obj == null || context.converter == null)
            {
                if (context.converter == null)
                {
                    if (_discriminatorConvention != null)
                    {
                        switch (_objectMapping.ObjectFormat)
                        {
                            case CborObjectFormat.StringKeyMap:
                                {
                                    CborReaderBookmark bookmark = reader.GetBookmark();

                                    if (FindItem(ref reader, _discriminatorConvention.MemberName))
                                    {
                                        // discriminator value
                                        Type actualType = _discriminatorConvention.ReadDiscriminator(ref reader);

                                        if (!_objectMapping.ObjectType.IsAssignableFrom(actualType))
                                        {
                                            throw new CborException($"expected type {_objectMapping.ObjectType} is not assignable from actual type {actualType}");
                                        }

                                        context.converter = (IObjectConverter<T>)_registry.ConverterRegistry.Lookup(actualType);
                                        ICreatorMapping? creatorMapping = context.converter.ObjectMapping.CreatorMapping;
                                        context.creatorValues = creatorMapping != null ? new() : null;
                                        context.regularValues = creatorMapping != null ? new() : null;
                                    }
                                    else
                                    {
                                        context.converter = this;
                                    }

                                    reader.ReturnToBookmark(bookmark);
                                }
                                break;
                            case CborObjectFormat.IntKeyMap:
                                {
                                    CborReaderBookmark bookmark = reader.GetBookmark();

                                    if (FindItem(ref reader, 0)) // discriminator index is always 0
                                    {
                                        // discriminator value
                                        Type actualType = _discriminatorConvention.ReadDiscriminator(ref reader);

                                        if (!_objectMapping.ObjectType.IsAssignableFrom(actualType))
                                        {
                                            throw new CborException($"expected type {_objectMapping.ObjectType} is not assignable from actual type {actualType}");
                                        }

                                        context.converter = (IObjectConverter<T>)_registry.ConverterRegistry.Lookup(actualType);
                                        ICreatorMapping? creatorMapping = context.converter.ObjectMapping.CreatorMapping;
                                        context.creatorValuesByIndex = creatorMapping != null ? new() : null;
                                        context.regularValuesByIndex = creatorMapping != null ? new() : null;
                                    }
                                    else
                                    {
                                        context.converter = this;
                                    }

                                    reader.ReturnToBookmark(bookmark);
                                }
                                break;
                            case CborObjectFormat.Array:
                            default:
                                // discriminator is always the first item
                                // we need a Semantic Tag to check if the discriminator is present
                                if (reader.TryReadSemanticTag(out ulong semanticTag) && semanticTag == _options.DiscriminatorSemanticTag)
                                {
                                    // discriminator value
                                    Type actualType = _discriminatorConvention.ReadDiscriminator(ref reader);

                                    if (!_objectMapping.ObjectType.IsAssignableFrom(actualType))
                                    {
                                        throw new CborException($"expected type {_objectMapping.ObjectType} is not assignable from actual type {actualType}");
                                    }

                                    context.converter = (IObjectConverter<T>)_registry.ConverterRegistry.Lookup(actualType);
                                    ICreatorMapping? creatorMapping = context.converter.ObjectMapping.CreatorMapping;
                                    context.creatorValuesByIndex = creatorMapping != null ? new() : null;
                                    context.regularValuesByIndex = creatorMapping != null ? new() : null;
                                }
                                else
                                {
                                    context.converter = this;
                                }

                                // increment to skip discriminator index even when the semantic tag is not present
                                context.memberIndex++;
                                break;
                        }
                    }
                    else
                    {
                        context.converter = this;
                    }
                }

                if (context.creatorValues == null && context.creatorValuesByIndex == null)
                {
                    if (!_isStruct && context.obj == null)
                    {
                        context.obj = context.converter.CreateInstance();
                    }

                    if (context.converter.ObjectMapping.OnDeserializingMethod != null)
                    {
                        ((Action<T>)context.converter.ObjectMapping.OnDeserializingMethod)(context.obj);
                    }
                }

                if (_objectMapping.ObjectFormat == CborObjectFormat.Array && context.converter != this)
                {
                    // discrimnator read with no ReturnToBoomark, must exit here
                    return;
                }
            }
            else if (context.converter == null)
            {
                context.converter = this;
            }

            switch (_objectMapping.ObjectFormat)
            {
                case CborObjectFormat.StringKeyMap:
                    {
                        ReadOnlySpan<byte> memberName = reader.ReadRawString();
                        if (context.creatorValues == null)
                        {
                            if (_isStruct)
                            {
                                ReadValueForStruct(ref reader, ref context.obj, memberName, context.readMembers!);
                            }
                            else
                            {
                                context.converter.ReadValue(ref reader, context.obj!, memberName, context.readMembers!);
                            }
                        }
                        else if (context.converter.ReadValue(ref reader, memberName, context.readMembers!, out object? value))
                        {
                            if (context.converter.ObjectMapping.IsCreatorMember(memberName))
                            {
                                context.creatorValues.Add(new RawString(memberName), value);
                            }
                            else
                            {
                                context.regularValues!.Add(new RawString(memberName), value);
                            }
                        }
                    }
                    break;
                case CborObjectFormat.IntKeyMap:
                    {
                        int memberIndex = reader.ReadInt32();

                        if (context.creatorValuesByIndex == null)
                        {
                            if (_isStruct)
                            {
                                ReadValueForStruct(ref reader, ref context.obj, memberIndex, context.readMembers!);
                            }
                            else
                            {
                                context.converter.ReadValue(ref reader, context.obj!, memberIndex, context.readMembers!);
                            }
                        }
                        else if (context.converter.ReadValue(ref reader, memberIndex, context.readMembers!, out object? value))
                        {
                            if (context.converter.ObjectMapping.IsCreatorMember(memberIndex))
                            {
                                context.creatorValuesByIndex.Add(memberIndex, value);
                            }
                            else
                            {
                                context.regularValuesByIndex!.Add(memberIndex, value);
                            }
                        }
                    }
                    break;
                case CborObjectFormat.Array:
                    if (context.creatorValuesByIndex == null)
                    {
                        if (_isStruct)
                        {
                            ReadValueForStruct(ref reader, ref context.obj, context.memberIndex, context.readMembers!);
                        }
                        else
                        {
                            context.converter.ReadValue(ref reader, context.obj!, context.memberIndex, context.readMembers!);
                        }
                    }
                    else if (context.converter.ReadValue(ref reader, context.memberIndex, context.readMembers!, out object? value))
                    {
                        if (context.converter.ObjectMapping.IsCreatorMember(context.memberIndex))
                        {
                            context.creatorValuesByIndex.Add(context.memberIndex, value);
                        }
                        else
                        {
                            context.regularValuesByIndex!.Add(context.memberIndex, value);
                        }
                    }

                    context.memberIndex++;
                    break;
            }
        }

        private void ReadValueForStruct(ref CborReader reader, ref T instance, ReadOnlySpan<byte> memberName, HashSet<IMemberConverter> readMembers)
        {
            if (_memberConvertersForRead.TryGetValue(memberName, out IMemberConverter? memberConverter))
            {
                if (readMembers != null)
                {
                    readMembers.Add(memberConverter);
                }

                ((IMemberConverter<T>)memberConverter).Read(ref reader, ref instance);
            }
            else
            {
                reader.SkipDataItem();
            }
        }

        private void ReadValueForStruct(ref CborReader reader, ref T instance, int memberIndex, HashSet<IMemberConverter> readMembers)
        {
            if (_memberConvertersForReadByIndex.TryGetValue(memberIndex, out IMemberConverter? memberConverter))
            {
                if (readMembers != null)
                {
                    readMembers.Add(memberConverter);
                }

                ((IMemberConverter<T>)memberConverter).Read(ref reader, ref instance);
            }
            else
            {
                reader.SkipDataItem();
            }
        }

        private static bool FindItem(ref CborReader reader, ReadOnlySpan<byte> name)
        {
            do
            {
                ReadOnlySpan<byte> memberName = reader.ReadRawString();
                if (memberName.SequenceEqual(name))
                {
                    return true;
                }

                reader.SkipDataItem();
            }
            while (reader.MoveNextMapItem());

            return false;
        }

        private static bool FindItem(ref CborReader reader, int index)
        {
            do
            {
                int memberIndex = reader.ReadInt32();
                if (memberIndex == index)
                {
                    return true;
                }

                reader.SkipDataItem();
            }
            while (reader.MoveNextMapItem());

            return false;
        }

        private int GetSize(ref WriterContext context)
        {
            if (context.lengthMode == LengthMode.IndefiniteLength)
            {
                return -1;
            }

            int writableMembersCount = 0;

            foreach (IMemberConverter memberConverter in context.objectConverter.MemberConvertersForWrite)
            {
                if (_isStruct)
                {
                    IMemberConverter<T> typedMemberConverter = (IMemberConverter<T>)memberConverter;

                    if (typedMemberConverter.ShouldSerialize(ref context.obj, typeof(T)))
                    {
                        writableMembersCount++;
                    }
                }
                else if (memberConverter.ShouldSerialize(context.obj!, typeof(T), context.options))
                {
                    writableMembersCount++;
                }
            }

            return writableMembersCount;
        }

        private bool WriteItem(ref CborWriter writer, ref WriterContext context)
        {
            while (context.memberIndex < context.objectConverter.MemberConvertersForWrite.Count)
            {
                IMemberConverter memberConverter = context.objectConverter.MemberConvertersForWrite[context.memberIndex++];
                if (_isStruct)
                {
                    IMemberConverter<T> typedMemberConverter = (IMemberConverter<T>)memberConverter;

                    if (typedMemberConverter.ShouldSerialize(ref context.obj, typeof(T)))
                    {
                        switch (_objectMapping.ObjectFormat)
                        {
                            case CborObjectFormat.StringKeyMap:
                                writer.WriteString(memberConverter.MemberName);
                                break;
                            case CborObjectFormat.IntKeyMap:
                                if (memberConverter.MemberIndex.HasValue)
                                {
                                    writer.WriteInt32(memberConverter.MemberIndex.Value);
                                }
                                break;
                            case CborObjectFormat.Array:
                                //nothing to write here
                                break;
                        }

                        typedMemberConverter.Write(ref writer, ref context.obj);
                        break;
                    }
                }
                else if (memberConverter.ShouldSerialize(context.obj!, typeof(T), context.options))
                {
                    switch (_objectMapping.ObjectFormat)
                    {
                        case CborObjectFormat.StringKeyMap:
                            writer.WriteString(memberConverter.MemberName);
                            break;
                        case CborObjectFormat.IntKeyMap:
                            if (memberConverter.MemberIndex.HasValue)
                            {
                                writer.WriteInt32(memberConverter.MemberIndex.Value);
                            }
                            break;
                        case CborObjectFormat.Array:
                            //nothing to write here
                            break;
                    }

                    memberConverter.Write(ref writer, context.obj!);
                    break;
                }
            }

            return context.memberIndex < context.objectConverter.MemberConvertersForWrite.Count;
        }

        private void HandleUnknownName(ref CborReader reader, Type type, ReadOnlySpan<byte> rawName)
        {
            if (_options.UnhandledNameMode == UnhandledNameMode.ThrowException)
            {
                throw reader.BuildException($"Unhandled name [{Encoding.ASCII.GetString(rawName)}] in class [{type.Name}] while deserializing.");
            }
        }

        private void HandleUnknownIndex(ref CborReader reader, Type type, int memberIndex)
        {
            if (_options.UnhandledNameMode == UnhandledNameMode.ThrowException)
            {
                throw reader.BuildException($"Unhandled index [{memberIndex}] in class [{type.Name}] while deserializing.");
            }
        }
    }
}
