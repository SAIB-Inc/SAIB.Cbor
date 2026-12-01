using SAIB.Cbor.Attributes;
using SAIB.Cbor.Serialization.Conventions;
using System;
using System.Reflection;
using System.Text;

namespace SAIB.Cbor.Serialization.Converters.Mappings
{
    /// <summary>Marks the member mapping that writes the discriminator of an object.</summary>
    public interface IDiscriminatorMapping : IMemberMapping
    {
    }

    /// <summary>The mapping of the discriminator member, which is always written first and is never read as a member.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    public class DiscriminatorMapping<T> : IDiscriminatorMapping
    {
        private readonly CborOptions _options;
        private readonly DiscriminatorConventionRegistry _discriminatorConventionRegistry;
        private readonly IObjectMapping _objectMapping;
        private string? _memberName;

        /// <inheritdoc />
        public MemberInfo? MemberInfo => null;
        /// <inheritdoc />
        public Type MemberType => throw new NotSupportedException();
        /// <inheritdoc />
        public int? MemberIndex => 0; // discriminator gets always the first index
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
        public ICborConverter Converter => throw new NotSupportedException();
        /// <inheritdoc />
        public bool CanBeDeserialized => false;
        /// <inheritdoc />
        public bool CanBeSerialized => true;
        /// <inheritdoc />
        public object DefaultValue => throw new NotSupportedException();
        /// <inheritdoc />
        public bool IgnoreIfDefault => false;
        /// <inheritdoc />
        public Func<object, bool> ShouldSerializeMethod => throw new NotSupportedException();
        /// <inheritdoc />
        public LengthMode LengthMode => LengthMode.Default;
        /// <inheritdoc />
        public RequirementPolicy RequirementPolicy => RequirementPolicy.Never;

        /// <summary>Creates the mapping.</summary>
        /// <param name="options">The options in use.</param>
        /// <param name="objectMapping">The object mapping that owns the discriminator.</param>
        public DiscriminatorMapping(CborOptions options, IObjectMapping objectMapping)
        {
            _options = options;
            _discriminatorConventionRegistry = options.Registry.DiscriminatorConventionRegistry;
            _objectMapping = objectMapping;
        }

        /// <summary>Finds the discriminator convention of the object type and takes the name of the discriminator member from it.</summary>
        public void EnsureInitialize()
        {
            lock (this)
            {
                IDiscriminatorConvention? discriminatorConvention = _discriminatorConventionRegistry.GetConvention(_objectMapping.ObjectType);
                if (discriminatorConvention != null)
                {
                    _memberName = Encoding.UTF8.GetString(discriminatorConvention.MemberName);
                }
            }
        }

        /// <inheritdoc />
        public IMemberConverter GenerateMemberConverter()
        {
            IDiscriminatorConvention? discriminatorConvention = _discriminatorConventionRegistry.GetConvention(_objectMapping.ObjectType);

            if (discriminatorConvention == null)
            {
                throw new CborException($"Cannot find a discriminator convention for type {_objectMapping.ObjectType}");
            }

            int? memberIndex = _objectMapping.ObjectFormat == CborObjectFormat.Array ? 0 : null;

            IMemberConverter memberConverter = new DiscriminatorMemberConverter<T>(
                _options, discriminatorConvention, _objectMapping.DiscriminatorPolicy, _objectMapping.ObjectFormat);

            return memberConverter;
        }

        /// <inheritdoc />
        public string? GetMemberNameForConverter(ICborConverter converter)
        {
            EnsureInitialize();
            return _memberName;
        }
    }
}
