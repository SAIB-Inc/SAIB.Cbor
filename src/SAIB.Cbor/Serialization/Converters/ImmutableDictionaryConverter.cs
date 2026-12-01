using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an immutable dictionary to and from a CBOR map, building it with the type's <c>CreateRange</c> method.</summary>
    /// <typeparam name="TC">The type of the dictionary.</typeparam>
    /// <typeparam name="TK">The type of the keys.</typeparam>
    /// <typeparam name="TV">The type of the values.</typeparam>
    public class ImmutableDictionaryConverter<TC, TK, TV> :
        AbstractDictionaryConverter<TC, TK, TV>
        where TC : IDictionary<TK, TV>
        where TK : notnull
    {
        private readonly Func<IEnumerable<KeyValuePair<TK, TV>>, TC> _createRangeDelegate;

        /// <summary>Creates the converter and finds the <c>CreateRange</c> method of the dictionary type.</summary>
        /// <param name="options">The options of the converter.</param>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public ImmutableDictionaryConverter(CborOptions options)
            : base(options)
        {
            string? typeFullName = typeof(TC).GetGenericTypeDefinition().FullName;

            if (typeFullName == null)
            {
                throw new CborException($"Cannot find {typeof(TC)} full name");
            }

            string staticTypeFullName = typeFullName.Substring(0, typeFullName.Length - 2);
            Assembly assembly = typeof(TC).Assembly;
            Type? type = assembly.GetType(staticTypeFullName);

            if (type == null)
            {
                throw new CborException($"Cannot find type from {staticTypeFullName}");
            }

            MethodInfo methodInfo = type.GetMethods(BindingFlags.Static | BindingFlags.Public)
                .First(m => m.IsGenericMethod && m.GetGenericMethodDefinition().Name == "CreateRange")
                .MakeGenericMethod(typeof(TK), typeof(TV));
            _createRangeDelegate = (Func<IEnumerable<KeyValuePair<TK, TV>>, TC>)Delegate.CreateDelegate(typeof(Func<IEnumerable<KeyValuePair<TK, TV>>, TC>), methodInfo);
        }

        /// <inheritdoc />
        protected override TC InstantiateCollection(IDictionary<TK, TV> tempCollection)
        {
            return _createRangeDelegate(tempCollection);
        }

        /// <inheritdoc />
        protected override IDictionary<TK, TV> InstantiateTempCollection()
        {
            return new Dictionary<TK, TV>();
        }
    }
}
