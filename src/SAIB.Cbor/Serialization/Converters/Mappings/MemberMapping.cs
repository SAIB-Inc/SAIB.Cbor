using SAIB.Cbor.Attributes;
using SAIB.Cbor.Util;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Describes how one property or field of type T is serialized, and lets it be adjusted.</summary>
    /// <typeparam name="T">The type of the object that holds the member.</typeparam>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public class MemberMapping<T> : IMemberMapping
    {
        private bool _isInitialized;
        private readonly IObjectMapping _objectMapping;
        private readonly CborConverterRegistry _converterRegistry;
        private string? _memberName;
        private int? _memberIndex;
        private ICborConverter? _converter;
        private bool _canBeDeserialized;
        private bool _canBeSerialized;

        /// <inheritdoc />
        public MemberInfo MemberInfo { get; private set; }
        /// <inheritdoc />
        public Type MemberType { get; private set; }
        /// <inheritdoc />
        public string? MemberName
        {
            get
            {
                EnsureInitialize();
                return _memberName;
            }
        }

        /// <inheritdoc />
        public int? MemberIndex
        {
            get
            {
                EnsureInitialize();
                return _memberIndex;
            }
        }

        /// <inheritdoc />
        public ICborConverter? Converter
        {
            get
            {
                EnsureInitialize();
                return _converter;
            }
        }

        /// <inheritdoc />
        public bool CanBeDeserialized
        {
            get
            {
                EnsureInitialize();
                return _canBeDeserialized;
            }
        }

        /// <inheritdoc />
        public bool CanBeSerialized
        {
            get
            {
                EnsureInitialize();
                return _canBeSerialized;
            }
        }

        /// <inheritdoc />
        public object? DefaultValue { get; private set; }
        /// <inheritdoc />
        public bool IgnoreIfDefault { get; private set; }
        /// <inheritdoc />
        public Func<object, bool>? ShouldSerializeMethod { get; private set; }
        /// <inheritdoc />
        public LengthMode LengthMode { get; private set; }
        /// <inheritdoc />
        public RequirementPolicy RequirementPolicy { get; private set; }

        /// <summary>Creates the mapping of a member.</summary>
        /// <param name="converterRegistry">The registry used to find converters.</param>
        /// <param name="objectMapping">The object mapping that holds the member.</param>
        /// <param name="memberInfo">The property or field to map.</param>
        /// <param name="memberType">The type of the member.</param>
        public MemberMapping(CborConverterRegistry converterRegistry,
            IObjectMapping objectMapping, MemberInfo memberInfo, Type memberType)
        {
            _objectMapping = objectMapping;
            _converterRegistry = converterRegistry;
            MemberInfo = memberInfo;
            MemberType = memberType;
            DefaultValue = (memberType.IsClass || memberType.IsInterface) ? null : Activator.CreateInstance(memberType);
        }

        /// <summary>Sets the name of the member in a map.</summary>
        /// <param name="memberName">The name.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetMemberName(string memberName)
        {
            _memberName = memberName;
            return this;
        }

        /// <summary>Sets the index of the member in an array or in an integer-key map.</summary>
        /// <param name="memberIndex">The index.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetMemberIndex(int memberIndex)
        {
            _memberIndex = memberIndex;
            return this;
        }

        /// <summary>Sets the converter of the member.</summary>
        /// <param name="converter">The converter.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetConverter(ICborConverter converter)
        {
            _converter = converter;
            return this;
        }

        /// <summary>Sets the default value of the member.</summary>
        /// <param name="defaultValue">The default value.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetDefaultValue(object? defaultValue)
        {
            DefaultValue = defaultValue;
            return this;
        }

        /// <summary>Sets whether the member is skipped when it holds its default value.</summary>
        /// <param name="ignoreIfDefault">True to skip the member when it holds its default value.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetIngoreIfDefault(bool ignoreIfDefault)
        {
            IgnoreIfDefault = ignoreIfDefault;
            return this;
        }

        /// <summary>Sets the method that decides whether the member is written.</summary>
        /// <param name="shouldSerializeMethod">The method that receives the object and returns true to write the member.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetShouldSerializeMethod(Func<object, bool> shouldSerializeMethod)
        {
            ShouldSerializeMethod = shouldSerializeMethod;
            return this;
        }

        /// <summary>Sets the length mode used to write the member.</summary>
        /// <param name="lengthMode">The length mode.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetLengthMode(LengthMode lengthMode)
        {
            LengthMode = lengthMode;
            return this;
        }

        /// <summary>Sets whether the member is required.</summary>
        /// <param name="requirementPolicy">The requirement policy.</param>
        /// <returns>The mapping, for chaining.</returns>
        public MemberMapping<T> SetRequired(RequirementPolicy requirementPolicy)
        {
            RequirementPolicy = requirementPolicy;
            return this;
        }

        /// <summary>Initializes the name, index, converter and read and write flags of the member once.</summary>
        /// <param name="converter">The converter to use for the member, or null to look it up.</param>
        public void EnsureInitialize(ICborConverter? converter = null)
        {
            if (!_isInitialized)
            {
                lock (this)
                {
                    if (!_isInitialized)
                    {
                        InitializeMemberName();
                        InitializeConverter(converter);
                        InitializeCanBeDeserialized();
                        InitializeCanBeSerialized();
                        ValidateDefaultValue();

                        _isInitialized = true;
                    }
                }
            }
        }

        /// <inheritdoc />
        public IMemberConverter GenerateMemberConverter()
        {
            Type type;

            if (typeof(T).IsStruct())
            {
                type = typeof(StructMemberConverter<,>).MakeGenericType(typeof(T), MemberType);
            }
            else
            {
                type = typeof(MemberConverter<,>).MakeGenericType(typeof(T), MemberType);
            }

            IMemberConverter? memberConverter =
                (IMemberConverter?)Activator.CreateInstance(type, _converterRegistry, this);

            if (memberConverter == null)
            {
                throw new CborException($"Cannot instantiate {type}");
            }

            return memberConverter;
        }

        /// <inheritdoc />
        public string? GetMemberNameForConverter(ICborConverter converter)
        {
            EnsureInitialize(converter);
            return _memberName;
        }

        private void InitializeMemberName()
        {
            CborPropertyAttribute? cborPropertyAttribute = MemberInfo.GetCustomAttribute<CborPropertyAttribute>();
            if (cborPropertyAttribute != null && cborPropertyAttribute.Index.HasValue)
            {
                _memberIndex = cborPropertyAttribute.Index;
            }

            if (!_memberIndex.HasValue && string.IsNullOrEmpty(_memberName))
            {
                if (cborPropertyAttribute != null && cborPropertyAttribute.PropertyName != null)
                {
                    _memberName = cborPropertyAttribute.PropertyName;
                }
                else if (_objectMapping.NamingConvention != null)
                {
                    _memberName = _objectMapping.NamingConvention.GetPropertyName(MemberInfo);
                }
                else
                {
                    _memberName = MemberInfo.Name;
                }
            }

            if (_memberName != null && _memberIndex.HasValue)
            {
                throw new CborException($"MemberName and MemberIndex cannot coexist in member {MemberType.Name}.{MemberInfo.Name}");
            }
        }

        private void InitializeConverter(ICborConverter? parentConverter = null)
        {
            if (_converter == null)
            {
                CborConverterAttribute? converterAttribute = MemberInfo.GetCustomAttribute<CborConverterAttribute>();
                if (converterAttribute != null)
                {
                    Type converterType = converterAttribute.ConverterType;
                    VerifyMemberConverterType(converterType);

                    _converter = (ICborConverter?)Activator.CreateInstance(converterType);

                    if (_converter == null)
                    {
                        throw new CborException($"Cannot instantiate {converterType}");
                    }

                    return;
                }

                if (parentConverter is not null)
                {
                    var parentConverterType = parentConverter.GetType();
                    var parentConverterToType = parentConverterType.IsGenericType
                        ? parentConverterType.GenericTypeArguments[0]
                        : null;

                    if (parentConverterToType is not null && parentConverterToType == MemberType)
                    {
                        _converter = parentConverter;
                        return;
                    }
                }

                _converter = _converterRegistry.Lookup(MemberType);
                return;
            }

            VerifyMemberConverterType(_converter.GetType());
        }

        private void InitializeCanBeDeserialized()
        {
            switch (MemberInfo)
            {
                case PropertyInfo propertyInfo:
                    _canBeDeserialized = propertyInfo.CanWrite && propertyInfo.GetMethod != null && !propertyInfo.GetMethod.IsStatic;
                    break;

                case FieldInfo fieldInfo:
                    _canBeDeserialized = !fieldInfo.IsInitOnly && !fieldInfo.IsStatic;
                    break;

                default:
                    _canBeDeserialized = false;
                    break;
            }
        }

        private void InitializeCanBeSerialized()
        {
            switch (MemberInfo)
            {
                case PropertyInfo propertyInfo:
                    _canBeSerialized = propertyInfo.CanRead;
                    break;

                case FieldInfo fieldInfo:
                    _canBeSerialized = true;
                    break;

                default:
                    _canBeSerialized = false;
                    break;
            }
        }

        private void VerifyMemberConverterType(Type memberConverterType)
        {
            Type interfaceType = typeof(ICborConverter<>).MakeGenericType(MemberType);
            if (!memberConverterType.GetInterfaces().Any(i => i == interfaceType))
            {
                throw new CborException($"Custom converter on member {MemberInfo.ReflectedType?.Name}.{MemberInfo.Name} is not a ICborConverter<{MemberType.Name}>");
            }
        }

        private void ValidateDefaultValue()
        {
            if ((DefaultValue == null && MemberType.IsValueType && Nullable.GetUnderlyingType(MemberType) == null)
                || (DefaultValue != null && DefaultValue.GetType() != MemberType))
            {
                throw new CborException($"Default value type mismatch on {MemberInfo.ReflectedType?.Name}.{MemberInfo.Name}");
            }
        }
    }
}
