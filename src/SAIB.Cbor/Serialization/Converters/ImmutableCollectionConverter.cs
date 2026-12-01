using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace SAIB.Cbor.Serialization.Converters
{
    /// <summary>Converts an immutable collection to and from a CBOR array, building it with the type's <c>CreateRange</c> method.</summary>
    /// <typeparam name="TC">The type of the collection.</typeparam>
    /// <typeparam name="TI">The type of the items.</typeparam>
    public class ImmutableCollectionConverter<TC, TI> :
        AbstractCollectionConverter<TC, TI>
        where TC : ICollection<TI>
    {
        private readonly Func<IEnumerable<TI>, TC> _createRangeDelegate;

        /// <summary>Creates the converter and finds the <c>CreateRange</c> method of the collection type.</summary>
        /// <param name="options">The options of the converter.</param>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public ImmutableCollectionConverter(CborOptions options)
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
                .MakeGenericMethod(typeof(TI));
            _createRangeDelegate = (Func<IEnumerable<TI>, TC>)Delegate.CreateDelegate(typeof(Func<IEnumerable<TI>, TC>), methodInfo);
        }

        /// <inheritdoc />
        protected override TC InstantiateCollection(ICollection<TI> tempCollection)
        {
            return _createRangeDelegate(tempCollection);
        }

        /// <inheritdoc />
        protected override ICollection<TI> InstantiateTempCollection()
        {
            return new List<TI>();
        }
    }
}
