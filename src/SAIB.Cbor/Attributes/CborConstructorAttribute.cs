using System;

namespace SAIB.Cbor.Attributes
{
    /// <summary>Marks the constructor to use when deserializing, optionally naming the members its parameters map to.</summary>
    [AttributeUsage(AttributeTargets.Constructor)]
    public class CborConstructorAttribute : Attribute
    {
        /// <summary>The member names the constructor parameters map to, or null when none were given.</summary>
        public string[]? MemberNames { get; private set; }
        /// <summary>The member indexes the constructor parameters map to, or null when none were given.</summary>
        public int[]? MemberIndexes { get; private set; }

        /// <summary>Creates the attribute with no explicit member mapping.</summary>
        public CborConstructorAttribute()
        {
        }

        /// <summary>Creates the attribute with the member names the constructor parameters map to.</summary>
        /// <param name="memberNames">The member names, in constructor parameter order.</param>
        public CborConstructorAttribute(params string[] memberNames)
        {
            MemberNames = memberNames;
        }

        /// <summary>Creates the attribute with the member indexes the constructor parameters map to.</summary>
        /// <param name="memberIndexes">The member indexes, in constructor parameter order.</param>
        public CborConstructorAttribute(params int[] memberIndexes)
        {
            MemberIndexes = memberIndexes;
        }
    }
}
