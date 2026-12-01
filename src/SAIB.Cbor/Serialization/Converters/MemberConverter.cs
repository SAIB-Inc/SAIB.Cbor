using SAIB.Cbor.Attributes;
using SAIB.Cbor.Serialization.Conventions;
using SAIB.Cbor.Serialization.Converters.Mappings;
using SAIB.Cbor.Util;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Reads and writes one member of an object, using the converter of the member's type.</summary>
    public interface IMemberConverter
    {
        /// <summary>The name of the member in the map, as UTF-8 bytes.</summary>
        ReadOnlySpan<byte> MemberName { get; }
        /// <summary>The index of the member, or null when it has none.</summary>
        int? MemberIndex { get; }
        /// <summary>True when the member is skipped while it holds its default value.</summary>
        bool IgnoreIfDefault { get; }
        /// <summary>The policy that says whether the member must be present and whether it may be null.</summary>
        RequirementPolicy RequirementPolicy { get; }

        /// <summary>Reads the value and sets it on the object.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="obj">The object whose member is set.</param>
        void Read(ref CborReader reader, object obj);
        /// <summary>Writes the value of the member of the object.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="obj">The object whose member is written.</param>
        void Write(ref CborWriter writer, object obj);
        /// <summary>Reads the value of the member without setting it.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <returns>The value read.</returns>
        object Read(ref CborReader reader);
        /// <summary>Sets the member of an object.</summary>
        /// <param name="obj">The object whose member is set.</param>
        /// <param name="value">The value to set.</param>
        void Set(object obj, object value);
        /// <summary>Tells whether the member must be written.</summary>
        /// <param name="obj">The object that holds the member.</param>
        /// <param name="declaredType">The declared type of the object.</param>
        /// <param name="options">The options in use.</param>
        /// <returns>True when the member must be written.</returns>
        bool ShouldSerialize(object obj, Type declaredType, CborOptions options);
    }

    /// <summary>Reads and writes one member of a struct passed by reference.</summary>
    /// <typeparam name="T">The struct type.</typeparam>
    public interface IMemberConverter<T>
    {
        /// <summary>Reads the value and sets it on the struct.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="instance">The struct whose member is set.</param>
        void Read(ref CborReader reader, ref T instance);
        /// <summary>Writes the value of the member of the struct.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="instance">The struct whose member is written.</param>
        void Write(ref CborWriter writer, ref T instance);
        /// <summary>Tells whether the member must be written.</summary>
        /// <param name="instance">The struct that holds the member.</param>
        /// <param name="declaredType">The declared type of the struct.</param>
        /// <returns>True when the member must be written.</returns>
        bool ShouldSerialize(ref T instance, Type declaredType);
    }
    /// <summary>Reads and writes one property or field of a class, using generated getters and setters.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <typeparam name="TM">The type of the member.</typeparam>
    public class MemberConverter<T, TM> : IMemberConverter
    {
        private readonly Func<T, TM>? _memberGetter;
        private readonly Action<T, TM>? _memberSetter;
        private readonly ICborConverter<TM> _converter;
        private ReadOnlyMemory<byte> _memberName;
        private int? _memberIndex;
        private readonly TM _defaultValue;
        private readonly bool _ignoreIfDefault;
        private readonly Func<object, bool>? _shouldSerializeMethod;
        private readonly LengthMode _lengthMode;
        private readonly RequirementPolicy _requirementPolicy;
        private readonly bool _isClass = typeof(TM).IsClass;

        /// <inheritdoc />
        public ReadOnlySpan<byte> MemberName => _memberName.Span;
        /// <inheritdoc />
        public int? MemberIndex => _memberIndex;
        /// <inheritdoc />
        public bool IgnoreIfDefault => _ignoreIfDefault;
        /// <inheritdoc />
        public RequirementPolicy RequirementPolicy => _requirementPolicy;

        /// <summary>Creates the converter for a member.</summary>
        /// <param name="registry">The registry used to find the converter of the member's type.</param>
        /// <param name="memberMapping">The mapping that describes the member.</param>
        public MemberConverter(CborConverterRegistry registry, IMemberMapping memberMapping)
        {
            MemberInfo? memberInfo = memberMapping.MemberInfo;

            if (memberInfo == null)
            {
                throw new CborException("MemberInfo must not be null");
            }

            if (memberMapping.MemberName != null)
            {
                _memberName = Encoding.UTF8.GetBytes(memberMapping.MemberName!);
            }
            _memberIndex = memberMapping.MemberIndex;

            _memberGetter = GenerateGetter(memberInfo);
            _memberSetter = GenerateSetter(memberInfo);
            _converter = (ICborConverter<TM>)memberMapping.Converter!;
            _defaultValue = (TM)memberMapping.DefaultValue!;
            _ignoreIfDefault = memberMapping.IgnoreIfDefault;
            _shouldSerializeMethod = memberMapping.ShouldSerializeMethod;
            _lengthMode = memberMapping.LengthMode;
            _requirementPolicy = memberMapping.RequirementPolicy;
        }

        /// <inheritdoc />
        public void Read(ref CborReader reader, object obj)
        {
            if (reader.GetCurrentDataItemType() == CborDataItemType.Null)
            {
                if (_requirementPolicy == RequirementPolicy.DisallowNull || _requirementPolicy == RequirementPolicy.Always)
                {
                    throw new CborException($"Property '{Encoding.UTF8.GetString(_memberName.Span)}' cannot be null.");
                }
            }

            if (_memberSetter == null)
            {
                throw new CborException($"No member setter for '{Encoding.UTF8.GetString(_memberName.Span)}'");
            }

            _memberSetter((T)obj, _converter.Read(ref reader));
        }

        /// <inheritdoc />
        public void Write(ref CborWriter writer, object obj)
        {
            if (_memberGetter == null)
            {
                throw new CborException($"No member getter for '{Encoding.UTF8.GetString(_memberName.Span)}'");
            }

            TM value = _memberGetter((T)obj);

            if (_isClass && value == null && (_requirementPolicy == RequirementPolicy.DisallowNull
                || _requirementPolicy == RequirementPolicy.Always))
            {
                throw new CborException($"Property '{Encoding.UTF8.GetString(_memberName.Span)}' cannot be null.");
            }

            _converter.Write(ref writer, value, _lengthMode);
        }

        /// <inheritdoc />
        public object Read(ref CborReader reader)
        {
            return _converter.Read(ref reader)!;
        }

        /// <inheritdoc />
        public void Set(object obj, object value)
        {
            if (_memberSetter == null)
            {
                throw new CborException($"No member setter for '{Encoding.UTF8.GetString(_memberName.Span)}'");
            }

            _memberSetter((T)obj, (TM)value);
        }

        /// <inheritdoc />
        public bool ShouldSerialize(object obj, Type declaredType, CborOptions options)
        {
            if (_memberGetter == null)
            {
                throw new CborException($"No member getter for '{Encoding.UTF8.GetString(_memberName.Span)}'");
            }

            if (IgnoreIfDefault && EqualityComparer<TM>.Default.Equals(_memberGetter((T)obj), _defaultValue))
            {
                return false;
            }

            if (_shouldSerializeMethod != null && !_shouldSerializeMethod(obj))
            {
                return false;
            }

            return true;
        }

        private static Func<T, TM>? GenerateGetter(MemberInfo memberInfo)
        {
            switch (memberInfo)
            {
                case PropertyInfo propertyInfo:
                    if (propertyInfo.GetMethod != null && propertyInfo.GetMethod.IsStatic)
                    {
                        if (!propertyInfo.CanRead)
                        {
                            return null;
                        }

                        ParameterExpression objParam = Expression.Parameter(typeof(T), "obj");
                        return Expression.Lambda<Func<T, TM>>(
                            Expression.Property(null, propertyInfo),
                            objParam).Compile();
                    }

                    return propertyInfo.CanRead
                       ? propertyInfo.GenerateGetter<T, TM>()
                       : null;

                case FieldInfo fieldInfo:
                    return fieldInfo.GenerateGetter<T, TM>();

                default:
                    return null;
            }
        }

        private static Action<T, TM>? GenerateSetter(MemberInfo memberInfo)
        {
            switch (memberInfo)
            {
                case PropertyInfo propertyInfo:
                    if (!propertyInfo.CanWrite || (propertyInfo.SetMethod != null && propertyInfo.SetMethod.IsStatic))
                    {
                        return null;
                    }

                    return propertyInfo.GenerateSetter<T, TM>();

                case FieldInfo fieldInfo:
                    if (fieldInfo.IsStatic || fieldInfo.IsInitOnly)
                    {
                        return null;
                    }

                    return fieldInfo.GenerateSetter<T, TM>();

                default:
                    return null;
            }
        }
    }

    /// <summary>Reads and writes one property or field of a struct, using generated getters and setters.</summary>
    /// <typeparam name="T">The type of the struct.</typeparam>
    /// <typeparam name="TM">The type of the member.</typeparam>
    public class StructMemberConverter<T, TM> : IMemberConverter, IMemberConverter<T>
        where T : struct
    {
        private readonly StructMemberGetterDelegate<T, TM>? _memberGetter;
        private readonly StructMemberSetterDelegate<T, TM>? _memberSetter;
        private readonly ICborConverter<TM> _converter;
        private readonly ReadOnlyMemory<byte> _memberName;
        private readonly TM _defaultValue;
        private readonly bool _ignoreIfDefault;
        private readonly RequirementPolicy _requirementPolicy;
        private readonly bool _isClass = typeof(TM).IsClass;

        /// <inheritdoc />
        public ReadOnlySpan<byte> MemberName => _memberName.Span;
        /// <inheritdoc />
        public int? MemberIndex { get; private set; }
        /// <summary>The name of the member as a string.</summary>
        public string MemberNameAsString { get; }
        /// <inheritdoc />
        public bool IgnoreIfDefault => _ignoreIfDefault;
        /// <inheritdoc />
        public RequirementPolicy RequirementPolicy => _requirementPolicy;

        /// <summary>Creates the converter for a member.</summary>
        /// <param name="registry">The registry used to find the converter of the member's type.</param>
        /// <param name="memberMapping">The mapping that describes the member.</param>
        public StructMemberConverter(CborConverterRegistry registry, IMemberMapping memberMapping)
        {
            MemberInfo? memberInfo = memberMapping.MemberInfo;

            if (memberInfo == null)
            {
                throw new CborException("MemberInfo must not be null");
            }

            MemberNameAsString = memberMapping.MemberName!;
            _memberName = Encoding.UTF8.GetBytes(MemberNameAsString);
            MemberIndex = memberMapping.MemberIndex;
            _memberGetter = GenerateGetter(memberInfo);
            _memberSetter = GenerateSetter(memberInfo);
            _converter = (ICborConverter<TM>)memberMapping.Converter!;
            _defaultValue = (TM)memberMapping.DefaultValue!;
            _ignoreIfDefault = memberMapping.IgnoreIfDefault;
            _requirementPolicy = memberMapping.RequirementPolicy;
        }

        /// <summary>Not supported: it always throws <see cref="NotSupportedException"/>, because a boxed struct cannot be changed in place.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="obj">The object whose member would be set.</param>
        public void Read(ref CborReader reader, object obj)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not supported: it always throws <see cref="NotSupportedException"/>.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="obj">The object whose member would be written.</param>
        public void Write(ref CborWriter writer, object obj)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public object Read(ref CborReader reader)
        {
            return _converter.Read(ref reader)!;
        }

        /// <summary>Not supported: it always throws <see cref="NotSupportedException"/>.</summary>
        /// <param name="obj">The object whose member would be set.</param>
        /// <param name="value">The value that would be set.</param>
        public void Set(object obj, object value)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not supported: it always throws <see cref="NotSupportedException"/>.</summary>
        /// <param name="obj">The object that holds the member.</param>
        /// <param name="declaredType">The declared type of the object.</param>
        /// <param name="options">The options in use.</param>
        /// <returns>Not returned; an exception is always thrown.</returns>
        public bool ShouldSerialize(object obj, Type declaredType, CborOptions options)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public void Read(ref CborReader reader, ref T instance)
        {
            if (reader.GetCurrentDataItemType() == CborDataItemType.Null)
            {
                if (_requirementPolicy == RequirementPolicy.DisallowNull || _requirementPolicy == RequirementPolicy.Always)
                {
                    throw new CborException($"Property '{MemberNameAsString}' cannot be null.");
                }
            }

            if (_memberSetter == null)
            {
                throw new CborException($"No member setter for '{MemberNameAsString}'");
            }

            _memberSetter(ref instance, _converter.Read(ref reader));
        }

        /// <inheritdoc />
        public void Write(ref CborWriter writer, ref T instance)
        {
            if (_memberGetter == null)
            {
                throw new CborException($"No member getter for '{MemberNameAsString}'");
            }

            TM value = _memberGetter(ref instance);

            if (_isClass && value == null && (_requirementPolicy == RequirementPolicy.DisallowNull
                || _requirementPolicy == RequirementPolicy.Always))
            {
                throw new CborException($"Property '{MemberNameAsString}' cannot be null.");
            }

            _converter.Write(ref writer, value);
        }

        /// <inheritdoc />
        public bool ShouldSerialize(ref T instance, Type declaredType)
        {
            if (_memberGetter == null)
            {
                throw new CborException($"No member getter for '{MemberNameAsString}'");
            }

            if (IgnoreIfDefault && EqualityComparer<TM>.Default.Equals(_memberGetter(ref instance), _defaultValue))
            {
                return false;
            }

            return true;
        }

        private static StructMemberGetterDelegate<T, TM>? GenerateGetter(MemberInfo memberInfo)
        {
            switch (memberInfo)
            {
                case PropertyInfo propertyInfo:
                    if (propertyInfo.GetMethod != null && propertyInfo.GetMethod.IsStatic)
                    {
                        if (!propertyInfo.CanRead)
                        {
                            return null;
                        }

                        ParameterExpression instanceParam = Expression.Parameter(typeof(T), "instance");
                        return Expression.Lambda<StructMemberGetterDelegate<T, TM>>(
                            Expression.Property(null, propertyInfo),
                            instanceParam).Compile();
                    }

                    return propertyInfo.CanRead
                       ? propertyInfo.GenerateStructGetter<T, TM>()
                       : null;

                case FieldInfo fieldInfo:
                    return fieldInfo.GenerateStructGetter<T, TM>();

                default:
                    return null;
            }
        }

        private static StructMemberSetterDelegate<T, TM>? GenerateSetter(MemberInfo memberInfo)
        {
            switch (memberInfo)
            {
                case PropertyInfo propertyInfo:
                    if (!propertyInfo.CanWrite || propertyInfo.SetMethod != null && propertyInfo.SetMethod.IsStatic)
                    {
                        return null;
                    }

                    return propertyInfo.GenerateStructSetter<T, TM>();

                case FieldInfo fieldInfo:
                    if (fieldInfo.IsStatic || fieldInfo.IsInitOnly)
                    {
                        return null;
                    }

                    return fieldInfo.GenerateStructSetter<T, TM>();

                default:
                    return null;
            }
        }
    }

    /// <summary>Writes the discriminator of an object as its first member; it is never read as a member.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    public class DiscriminatorMemberConverter<T> : IMemberConverter
    {
        private readonly CborOptions _options;
        private readonly IDiscriminatorConvention _discriminatorConvention;
        private readonly CborDiscriminatorPolicy _discriminatorPolicy;
        private readonly CborObjectFormat _objectFormat;
        private readonly ReadOnlyMemory<byte> _memberName;

        /// <summary>Creates the converter for a discriminator member.</summary>
        /// <param name="options">The options in use.</param>
        /// <param name="discriminatorConvention">The convention that writes the discriminator.</param>
        /// <param name="discriminatorPolicy">The policy that decides when the discriminator is written.</param>
        /// <param name="objectFormat">The object format in use.</param>
        public DiscriminatorMemberConverter(
            CborOptions options,
            IDiscriminatorConvention discriminatorConvention,
            CborDiscriminatorPolicy discriminatorPolicy,
            CborObjectFormat objectFormat)
        {
            _options = options;
            _discriminatorConvention = discriminatorConvention;
            _discriminatorPolicy = discriminatorPolicy;
            _objectFormat = objectFormat;

            if (discriminatorConvention != null)
            {
                _memberName = discriminatorConvention.MemberName.ToArray();
            }
        }

        /// <inheritdoc />
        public ReadOnlySpan<byte> MemberName => _memberName.Span;
        /// <inheritdoc />
        public int? MemberIndex => 0; // discriminator gets always the first index
        /// <inheritdoc />
        public bool IgnoreIfDefault => false;
        /// <inheritdoc />
        public RequirementPolicy RequirementPolicy => RequirementPolicy.Never;

        /// <summary>Not supported: it always throws <see cref="NotSupportedException"/>.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <param name="obj">The object that would be read into.</param>
        public void Read(ref CborReader reader, object obj)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not supported: it always throws <see cref="NotSupportedException"/>.</summary>
        /// <param name="reader">The reader positioned at the value.</param>
        /// <returns>Not returned; an exception is always thrown.</returns>
        public object Read(ref CborReader reader)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not supported: it always throws <see cref="NotSupportedException"/>.</summary>
        /// <param name="obj">The object that would be set.</param>
        /// <param name="value">The value that would be set.</param>
        public void Set(object obj, object value)
        {
            throw new NotSupportedException();
        }

        /// <summary>Tells whether the discriminator must be written, according to the discriminator policy.</summary>
        /// <param name="obj">The object that is written.</param>
        /// <param name="declaredType">The declared type of the object.</param>
        /// <param name="options">The options in use.</param>
        /// <returns>True when the discriminator must be written.</returns>
        public bool ShouldSerialize(object obj, Type declaredType, CborOptions options)
        {
            if (_discriminatorConvention == null)
            {
                return false;
            }

            CborDiscriminatorPolicy discriminatorPolicy = _discriminatorPolicy != CborDiscriminatorPolicy.Default ? _discriminatorPolicy
                : (options.DiscriminatorPolicy != CborDiscriminatorPolicy.Default ? options.DiscriminatorPolicy : CborDiscriminatorPolicy.Auto);

            return discriminatorPolicy == CborDiscriminatorPolicy.Always
                || discriminatorPolicy == CborDiscriminatorPolicy.Auto && obj.GetType() != declaredType;
        }

        /// <summary>Writes the discriminator, preceded by a semantic tag when the object format is an array.</summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="obj">The object whose discriminator is written.</param>
        public void Write(ref CborWriter writer, object obj)
        {
            if (_objectFormat == CborObjectFormat.Array)
            {
                // we need a Semantic Tag to check if the discriminator is present
                writer.WriteSemanticTag(_options.DiscriminatorSemanticTag);
            }
            _discriminatorConvention.WriteDiscriminator(ref writer, obj.GetType());
        }
    }
}
