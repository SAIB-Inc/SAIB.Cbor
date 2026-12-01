using SAIB.Cbor.Attributes;
using SAIB.Cbor.Serialization;
using SAIB.Cbor.Serialization.Conventions;
using System;
using System.Diagnostics.CodeAnalysis;

namespace SAIB.Cbor
{
    /// <summary>Defines what happens when data holds a name or index that has no matching member in the target type.</summary>
    public enum UnhandledNameMode
    {
        /// <summary>The unmatched name or index is skipped.</summary>
        Silent = 0,
        /// <summary>A <see cref="CborException"/> is thrown for the unmatched name or index.</summary>
        ThrowException = 1,
    }

    /// <summary>Defines how enum values are written.</summary>
    public enum ValueFormat
    {
        /// <summary>Enum values are written as their underlying integer.</summary>
        WriteToInt = 0,
        /// <summary>Enum values are written as their name.</summary>
        WriteToString = 1,
    }

    /// <summary>Defines how date and time values are written.</summary>
    public enum DateTimeFormat
    {
        /// <summary>Written as an ISO 8601 text string.</summary>
        ISO8601 = 0,
        /// <summary>Written as an integer number of seconds since the Unix epoch.</summary>
        Unix = 1,
        /// <summary>Written as seconds since the Unix epoch, with millisecond precision.</summary>
        UnixMilliseconds = 2,
    }

    /// <summary>
    /// https://tools.ietf.org/html/rfc7049#section-2.2
    /// </summary>
    public enum LengthMode
    {
        /// <summary>No length mode is chosen here, so the next level applies: the member, then the class, then the options.</summary>
        Default = 0,
        /// <summary>The length is written before the items.</summary>
        DefiniteLength = 1,
        /// <summary>The items are followed by a break marker and no length is written.</summary>
        IndefiniteLength = 2
    }

    /// <summary>Holds the settings of a serialization or deserialization call.</summary>
    [RequiresUnreferencedCode(TrimMessages.Mapping)]
    [RequiresDynamicCode(TrimMessages.MappingCode)]
    public class CborOptions
    {
        /// <summary>The options used when a call is given none.</summary>
        public static CborOptions Default { get; } = new CborOptions()
        {
            UnqualifiedTimeZoneDateTimeKind = DateTimeKind.Local
        };

        /// <summary>The registry of converters, mappings and conventions used with these options.</summary>
        public SerializationRegistry Registry { get; private set; }
        /// <summary>What happens when data holds a name or index that has no matching member in the target type.</summary>
        public UnhandledNameMode UnhandledNameMode { get; set; }
        /// <summary>How enum values are written.</summary>
        public ValueFormat EnumFormat { get; set; }
        /// <summary>How date and time values are written.</summary>
        public DateTimeFormat DateTimeFormat { get; set; }
        /// <summary>
        /// When an ISO date with an unqualified timezone is parsed, this option gives the DateTimeKind to use
        /// </summary>
        public DateTimeKind UnqualifiedTimeZoneDateTimeKind { get; set; }
        /// <summary>The policy that decides when discriminators are written.</summary>
        public CborDiscriminatorPolicy DiscriminatorPolicy { get; set; }
        /// <summary>The format used to serialize objects; the default is a map with string keys.</summary>
        public CborObjectFormat ObjectFormat { get; set; } = CborObjectFormat.StringKeyMap;
        /// <summary>The length mode used to write arrays; the default is definite length.</summary>
        public LengthMode ArrayLengthMode { get; set; } = LengthMode.DefiniteLength;
        /// <summary>The length mode used to write maps; the default is definite length.</summary>
        public LengthMode MapLengthMode { get; set; } = LengthMode.DefiniteLength;
        /// <summary>
        /// Semantic Tag to check if the discriminator is present when ObjectFormat is Array
        /// </summary>
        /// Default value is 39 (see: https://github.com/lucas-clemente/cbor-specs/blob/master/id.md)
        public ulong DiscriminatorSemanticTag { get; set; } = 39;

        /// <summary>
        /// The default naming convention to use when no naming convention is specified.
        /// </summary>
        public INamingConvention? DefaultNamingConvention { get; set; }

        /// <summary>Creates the options with a new serialization registry.</summary>
        public CborOptions()
        {
            Registry = new SerializationRegistry(this);
        }
    }
}