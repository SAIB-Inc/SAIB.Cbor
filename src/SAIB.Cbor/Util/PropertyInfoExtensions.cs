using System;
using System.Linq.Expressions;
using System.Reflection;

namespace SAIB.Cbor.Util
{
    /// <summary>Extension methods that compile getters and setters for properties.</summary>
    public static class PropertyInfoExtensions
    {
        /// <summary>Tells whether a property is static.</summary>
        /// <param name="propertyInfo">The property to test.</param>
        /// <returns>True when the first accessor of the property is static.</returns>
        public static bool IsStatic(this PropertyInfo propertyInfo)
        {
            return propertyInfo.GetAccessors(true)[0].IsStatic;
        }

        /// <summary>Creates a getter for a property.</summary>
        /// <typeparam name="T">The type of the object holding the property.</typeparam>
        /// <typeparam name="TP">The type of the property.</typeparam>
        /// <param name="propertyInfo">The property to read.</param>
        /// <returns>A delegate that reads the property of an instance.</returns>
        public static Func<T, TP> GenerateGetter<T, TP>(this PropertyInfo propertyInfo)
        {
            if (propertyInfo.GetMethod == null)
            {
                throw new CborException("Unexpected");
            }

            return propertyInfo.GetMethod.CreateDelegate<Func<T, TP>>();
        }

        /// <summary>Creates a setter for a property.</summary>
        /// <typeparam name="T">The type of the object holding the property.</typeparam>
        /// <typeparam name="TP">The type of the property.</typeparam>
        /// <param name="propertyInfo">The property to write.</param>
        /// <returns>A delegate that writes the property of an instance.</returns>
        public static Action<T, TP> GenerateSetter<T, TP>(this PropertyInfo propertyInfo)
        {
            if (propertyInfo.SetMethod == null)
            {
                throw new CborException("Unexpected");
            }

            return propertyInfo.SetMethod.CreateDelegate<Action<T, TP>>();
        }

        /// <summary>Compiles a getter for a property of a struct passed by reference.</summary>
        /// <typeparam name="T">The type of the struct holding the property.</typeparam>
        /// <typeparam name="TP">The type of the property.</typeparam>
        /// <param name="propertyInfo">The property to read.</param>
        /// <returns>A delegate that reads the property of a struct.</returns>
        public static StructMemberGetterDelegate<T, TP> GenerateStructGetter<T, TP>(this PropertyInfo propertyInfo)
        {
            ParameterExpression instanceParam = Expression.Parameter(typeof(T).MakeByRefType(), "instance");
            return Expression.Lambda<StructMemberGetterDelegate<T, TP>>(
                Expression.Property(propertyInfo.IsStatic() ? null : instanceParam, propertyInfo),
                instanceParam).Compile();
        }

        /// <summary>Compiles a setter for a property of a struct passed by reference.</summary>
        /// <typeparam name="T">The type of the struct holding the property.</typeparam>
        /// <typeparam name="TP">The type of the property.</typeparam>
        /// <param name="propertyInfo">The property to write.</param>
        /// <returns>A delegate that writes the property of a struct.</returns>
        public static StructMemberSetterDelegate<T, TP> GenerateStructSetter<T, TP>(this PropertyInfo propertyInfo)
        {
            ParameterExpression instanceParam = Expression.Parameter(typeof(T).MakeByRefType(), "instance");
            ParameterExpression valueParam = Expression.Parameter(typeof(TP), "value");

            return Expression.Lambda<StructMemberSetterDelegate<T, TP>>(
                Expression.Assign(
                    Expression.Property(
                        propertyInfo.IsStatic() ? null : instanceParam,
                        propertyInfo),
                    valueParam),
                instanceParam, valueParam).Compile();
        }
    }
}
