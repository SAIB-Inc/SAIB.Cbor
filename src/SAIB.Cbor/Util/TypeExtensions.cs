using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace SAIB.Cbor.Util
{
    /// <summary>Extension methods for <see cref="Type"/>.</summary>
    public static class TypeExtensions
    {
        /// <summary>Gets the default value of a type.</summary>
        /// <param name="type">The type to get the default of.</param>
        /// <returns>Null for a class, otherwise a new instance created with its parameterless constructor.</returns>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public static object? GetDefaultValue(this Type type)
        {
            if (type.IsClass)
            {
                return null;
            }

            return Activator.CreateInstance(type);
        }

        /// <summary>Tells whether a type is a compiler-generated anonymous type.</summary>
        /// <param name="type">The type to test.</param>
        /// <returns>True when the type is an anonymous type.</returns>
        public static bool IsAnonymous(this Type type)
        {
            return type.Namespace == null
                && type.IsSealed
                && type.BaseType == typeof(object)
                && !type.IsPublic
                && type.IsDefined(typeof(CompilerGeneratedAttribute), false);
        }

        /// <summary>Tells whether a type is a struct.</summary>
        /// <param name="type">The type to test.</param>
        /// <returns>True when the type is a value type that is not a primitive or an enum.</returns>
        public static bool IsStruct(this Type type)
        {
            return type.IsValueType && !type.IsPrimitive && !type.IsEnum;
        }
    }
}
