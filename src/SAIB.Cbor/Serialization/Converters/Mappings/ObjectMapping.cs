using SAIB.Cbor.Attributes;
using SAIB.Cbor.Serialization.Conventions;
using SAIB.Cbor.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices.ComTypes;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>
    /// Represent a mapping between a class and Cbor serialization framework
    /// </summary>
    /// <typeparam name="T">The class.</typeparam>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public class ObjectMapping<T> : IObjectMapping
    {
        private bool _isInitialized;
        private readonly SerializationRegistry _registry;
        private readonly CborOptions _options;
        private List<IMemberMapping> _memberMappings = new List<IMemberMapping>();
        private ICreatorMapping? _creatorMapping;
        private Action? _orderByAction;

        /// <inheritdoc />
        public Type ObjectType { get; private set; }

        /// <inheritdoc />
        public INamingConvention? NamingConvention { get; private set; }
        /// <inheritdoc />
        public IReadOnlyCollection<IMemberMapping> MemberMappings
        {
            get
            {
                EnsureInitialize();
                return _memberMappings;
            }
        }
        /// <inheritdoc />
        public ICreatorMapping? CreatorMapping
        {
            get
            {
                EnsureInitialize();
                return _creatorMapping;
            }
        }
        /// <inheritdoc />
        public Delegate? OnSerializingMethod { get; private set; }
        /// <inheritdoc />
        public Delegate? OnSerializedMethod { get; private set; }
        /// <inheritdoc />
        public Delegate? OnDeserializingMethod { get; private set; }
        /// <inheritdoc />
        public Delegate? OnDeserializedMethod { get; private set; }
        /// <inheritdoc />
        public CborDiscriminatorPolicy DiscriminatorPolicy { get; private set; }
        /// <inheritdoc />
        public object? Discriminator { get; private set; }
        /// <inheritdoc />
        public LengthMode LengthMode { get; private set; }
        /// <inheritdoc />
        public CborObjectFormat ObjectFormat { get; private set; }

        /// <summary>Creates an empty mapping for type T.</summary>
        /// <param name="registry">The serialization registry that owns the mapping.</param>
        /// <param name="options">The options in use; the mapping starts with their object format and naming convention.</param>
        public ObjectMapping(SerializationRegistry registry, CborOptions options)
        {
            _registry = registry;
            _options = options;
            ObjectType = typeof(T);
            ObjectFormat = options.ObjectFormat; // default value
            NamingConvention = options.DefaultNamingConvention;
        }

        void IObjectMapping.AutoMap()
        {
            AutoMap();
        }

        /// <summary>Fills the mapping from the type, using the object mapping convention.</summary>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> AutoMap()
        {
            IObjectMappingConvention convention = _registry.ObjectMappingConventionRegistry.Lookup<T>();
            convention.Apply<T>(_registry, this);
            return this;
        }

        /// <summary>Sets the discriminator that identifies the type, and adds the discriminator member when a discriminator convention is registered.</summary>
        /// <param name="discriminator">The discriminator.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetDiscriminator(object discriminator)
        {
            Discriminator = discriminator;

            if (discriminator != null
                && !ObjectType.IsAbstract
                && !ObjectType.IsInterface && !ObjectType.IsStruct()
                && _registry.DiscriminatorConventionRegistry.AnyConvention()
                && (_memberMappings.Count == 0 || _memberMappings[0] is not DiscriminatorMapping<T>))
            {
                DiscriminatorMapping<T> memberMapping = new DiscriminatorMapping<T>(_options, this);
                _memberMappings.Insert(0, memberMapping);
            }

            return this;
        }

        /// <summary>Sets the naming convention that names the members.</summary>
        /// <param name="namingConvention">The naming convention.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetNamingConvention(INamingConvention namingConvention)
        {
            NamingConvention = namingConvention;
            return this;
        }

        /// <summary>
        /// Creates a member map and adds it to the object mapping.
        /// </summary>
        /// <typeparam name="TM">The member type.</typeparam>
        /// <param name="memberLambda">A lambda expression specifying the member.</param>
        /// <returns>The member map.</returns>
        public MemberMapping<T> MapMember<TM>(Expression<Func<T, TM>> memberLambda)
        {
            (MemberInfo memberInfo, Type memberType) = GetMemberInfoFromLambda(memberLambda);
            return MapMember(memberInfo, memberType);
        }

        /// <summary>Maps a member of the given type and adds it to the mapping.</summary>
        /// <param name="memberInfo">The property or field to map.</param>
        /// <param name="memberType">The type of the member.</param>
        /// <returns>The member mapping.</returns>
        public MemberMapping<T> MapMember(MemberInfo memberInfo, Type memberType)
        {
            MemberMapping<T> memberMapping = new MemberMapping<T>(_registry.ConverterRegistry, this, memberInfo, memberType);
            _memberMappings.Add(memberMapping);
            return memberMapping;
        }

        /// <summary>Maps a field and adds it to the mapping.</summary>
        /// <param name="fieldInfo">The field to map.</param>
        /// <returns>The member mapping.</returns>
        public MemberMapping<T> MapMember(FieldInfo fieldInfo)
        {
            return MapMember(fieldInfo, fieldInfo.FieldType);
        }

        /// <summary>Maps a property and adds it to the mapping.</summary>
        /// <param name="propertyInfo">The property to map.</param>
        /// <returns>The member mapping.</returns>
        public MemberMapping<T> MapMember(PropertyInfo propertyInfo)
        {
            return MapMember(propertyInfo, propertyInfo.PropertyType);
        }

        /// <summary>Adds member mappings to the mapping.</summary>
        /// <param name="memberMappings">The member mappings to add.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> AddMemberMappings(IReadOnlyCollection<IMemberMapping> memberMappings)
        {
            _memberMappings.AddRange(memberMappings);
            return this;
        }

        /// <summary>Replaces the member mappings of the mapping.</summary>
        /// <param name="memberMappings">The new member mappings.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetMemberMappings(IEnumerable<IMemberMapping> memberMappings)
        {
            _memberMappings = memberMappings.ToList();
            return this;
        }

        /// <summary>Removes every member mapping.</summary>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> ClearMemberMappings()
        {
            _memberMappings.Clear();
            return this;
        }

        /// <summary>Sets a constructor as the creator of the object.</summary>
        /// <param name="constructorInfo">The constructor to call.</param>
        /// <returns>The creator mapping, to name the members whose values it takes.</returns>
        public CreatorMapping MapCreator(ConstructorInfo constructorInfo)
        {
            ArgumentNullException.ThrowIfNull(constructorInfo);

            CreatorMapping creatorMapping = new CreatorMapping(this, constructorInfo);
            _creatorMapping = creatorMapping;
            return creatorMapping;
        }


        private CreatorMapping MapCreator(MethodInfo method)
        {
            ArgumentNullException.ThrowIfNull(method);

            CreatorMapping creatorMapping = new CreatorMapping(this, method);
            _creatorMapping = creatorMapping;
            return creatorMapping;
        }

        /// <summary>Sets a delegate as the creator of the object.</summary>
        /// <param name="creatorFunc">The delegate to call.</param>
        /// <returns>The creator mapping, to name the members whose values it takes.</returns>
        public CreatorMapping MapCreator(Delegate creatorFunc)
        {
            ArgumentNullException.ThrowIfNull(creatorFunc);

            CreatorMapping creatorMapping = new CreatorMapping(this, creatorFunc);
            _creatorMapping = creatorMapping;
            return creatorMapping;
        }

        /// <summary>Sets the creator of the object from a lambda that is either a <c>new</c> expression or a static method call.</summary>
        /// <param name="creatorLambda">The lambda that creates the object.</param>
        /// <returns>The creator mapping, to name the members whose values it takes.</returns>
        public CreatorMapping MapCreator(Expression<Func<T, T>> creatorLambda)
        {
            ArgumentNullException.ThrowIfNull(creatorLambda);

            if (creatorLambda.Body is NewExpression newExpression && newExpression.Constructor != null)
            {
                return MapCreator(newExpression.Constructor);
            }
            else if (creatorLambda.Body is MethodCallExpression methodCallExpression && methodCallExpression.Object == null)
            {
                return MapCreator(methodCallExpression.Method);
            }

            throw new ArgumentException("creatorLambda should be a 'new' or a static 'method call' expression");
        }

        /// <summary>Sets the creator mapping of the object.</summary>
        /// <param name="creatorMapping">The creator mapping.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetCreatorMapping(ICreatorMapping creatorMapping)
        {
            _creatorMapping = creatorMapping;
            return this;
        }

        /// <summary>Sets the callback called before the object is serialized.</summary>
        /// <param name="onSerializingMethod">The callback.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetOnSerializingMethod(Action<T> onSerializingMethod)
        {
            OnSerializingMethod = onSerializingMethod;
            return this;
        }

        /// <summary>Sets the callback called after the object is serialized.</summary>
        /// <param name="onSerializedMethod">The callback.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetOnSerializedMethod(Action<T> onSerializedMethod)
        {
            OnSerializedMethod = onSerializedMethod;
            return this;
        }

        /// <summary>Sets the callback called before the object is deserialized.</summary>
        /// <param name="onDeserializingMethod">The callback.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetOnDeserializingMethod(Action<T> onDeserializingMethod)
        {
            OnDeserializingMethod = onDeserializingMethod;
            return this;
        }

        /// <summary>Sets the callback called after the object is deserialized.</summary>
        /// <param name="onDeserializedMethod">The callback.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetOnDeserializedMethod(Action<T> onDeserializedMethod)
        {
            OnDeserializedMethod = onDeserializedMethod;
            return this;
        }

        /// <summary>Sets the policy that decides when the discriminator is written, and adds the discriminator member when it is always written.</summary>
        /// <param name="discriminatorPolicy">The discriminator policy.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetDiscriminatorPolicy(CborDiscriminatorPolicy discriminatorPolicy)
        {
            DiscriminatorPolicy = discriminatorPolicy;

            if ((discriminatorPolicy == CborDiscriminatorPolicy.Always
                || discriminatorPolicy == CborDiscriminatorPolicy.Default && _options.DiscriminatorPolicy == CborDiscriminatorPolicy.Always)
                && !ObjectType.IsAbstract
                && !ObjectType.IsInterface && !ObjectType.IsStruct()
                && _registry.DiscriminatorConventionRegistry.AnyConvention()
                && (_memberMappings.Count == 0 || _memberMappings[0] is not DiscriminatorMapping<T>))
            {
                DiscriminatorMapping<T> memberMapping = new DiscriminatorMapping<T>(_options, this);
                _memberMappings.Insert(0, memberMapping);
            }

            return this;
        }

        /// <summary>Sets the length mode used to write the object.</summary>
        /// <param name="lengthMode">The length mode.</param>
        /// <returns>The mapping, for chaining.</returns>
        public ObjectMapping<T> SetLengthMode(LengthMode lengthMode)
        {
            LengthMode = lengthMode;
            return this;
        }

        /// <summary>Orders the members of the mapping by a key, when the mapping is initialized.</summary>
        /// <typeparam name="TP">The type of the key.</typeparam>
        /// <param name="propertySelector">The function that gives the key of a member mapping.</param>
        public void SetOrderBy<TP>(Func<IMemberMapping, TP> propertySelector)
        {
            _orderByAction = () =>
            {
                _memberMappings = _memberMappings
                    .OrderBy(propertySelector)
                    .ToList();
            };
        }

        /// <inheritdoc />
        public bool IsCreatorMember(ReadOnlySpan<byte> memberName)
        {
            if (CreatorMapping == null || CreatorMapping.MemberNames == null)
            {
                return false;
            }

            foreach (RawString creatorMemberName in CreatorMapping.MemberNames)
            {
                if (creatorMemberName.Buffer.Span.SequenceEqual(memberName))
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc />
        public bool IsCreatorMember(int memberIndex)
        {
            if (CreatorMapping == null || CreatorMapping.MemberIndexes == null)
            {
                return false;
            }

            foreach (int creatorMemberIndex in CreatorMapping.MemberIndexes)
            {
                if (creatorMemberIndex == memberIndex)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The class/struct will be serialized as a CBOR array instead of a CBOR map
        /// </summary>
        /// CborPropertyAttribute.Index will be used as the index of each property/field of the class in the CBOR array
        public void SetObjectFormat(CborObjectFormat objectFormat)
        {
            ObjectFormat = objectFormat;
        }

        /// <inheritdoc />
        public IReadOnlyCollection<IMemberMapping> GetMemberMappingsForConverter(ICborConverter converter)
        {
            EnsureInitialize(converter);
            return _memberMappings;
        }

        private void EnsureInitialize(ICborConverter? converter = null)
        {
            if (!_isInitialized)
            {
                lock (this)
                {
                    if (!_isInitialized)
                    {
                        _orderByAction?.Invoke();
                        ValidateMemberNamesAndindexes(converter);

                        _isInitialized = true;
                    }
                }
            }
        }

        private void ValidateMemberNamesAndindexes(ICborConverter? converter = null)
        {
            int memberNameCount = _memberMappings.Count(m =>
            {
                var memberName = converter is null ? m.MemberName : m.GetMemberNameForConverter(converter);
                return memberName != null;
            });
            int memberIndexCount = _memberMappings.Count(m => m.MemberIndex.HasValue);

            switch (ObjectFormat)
            {
                case CborObjectFormat.StringKeyMap:
                    {
                        if (memberNameCount != _memberMappings.Count)
                        {
                            throw new CborException($"expecting all fields/properties to get a member name in class/struct {ObjectType.Name}");
                        }
                    }
                    break;
                case CborObjectFormat.IntKeyMap:
                    {
                        if (memberIndexCount != _memberMappings.Count)
                        {
                            throw new CborException($"expecting all fields/properties to get a member index in class/struct {ObjectType.Name}");
                        }

                        bool indexDuplicates = _memberMappings
                            .GroupBy(x => x.MemberIndex)
                            .Any(g => g.Count() > 1);

                        if (indexDuplicates)
                        {
                            throw new CborException($"class/struct {ObjectType.Name} holds duplicated MemberIndex fields/properties");
                        }

                        _memberMappings = _memberMappings
                            .OrderBy(m => m.MemberIndex)
                            .ToList();
                    }
                    break;
                case CborObjectFormat.Array:
                    {
                        if (memberIndexCount != _memberMappings.Count)
                        {
                            throw new CborException($"exepcting all fields/properties to get a member index in class/struct {ObjectType.Name}");
                        }

                        bool indexDuplicates = _memberMappings
                            .GroupBy(x => x.MemberIndex)
                            .Any(g => g.Count() > 1);

                        if (indexDuplicates)
                        {
                            throw new CborException($"class/struct {ObjectType.Name} holds duplicated MemberIndex fields/properties");
                        }

                        _memberMappings = _memberMappings
                            .OrderBy(m => m.MemberIndex)
                            .ToList();
                    }
                    break;
            }
        }

        private static (MemberInfo, Type) GetMemberInfoFromLambda<TM>(Expression<Func<T, TM>> memberLambda)
        {
            var body = memberLambda.Body;
            MemberExpression memberExpression;
            switch (body.NodeType)
            {
                case ExpressionType.MemberAccess:
                    memberExpression = (MemberExpression)body;
                    break;
                case ExpressionType.Convert:
                    var convertExpression = (UnaryExpression)body;
                    memberExpression = (MemberExpression)convertExpression.Operand;
                    break;
                default:
                    throw new InvalidOperationException("Invalid lambda expression");
            }

            MemberInfo memberInfo = memberExpression.Member;

            switch (memberInfo)
            {
                case PropertyInfo propertyInfo:
                    return (memberInfo, propertyInfo.PropertyType);

                case FieldInfo fieldfInfo:
                    return (memberInfo, fieldfInfo.FieldType);

                default:
                    throw new InvalidOperationException("Invalid lambda expression");

            }
        }
    }
}
