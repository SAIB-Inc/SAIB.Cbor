using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace SAIB.Cbor.Util
{
    /// <summary>Extension methods that compile delegates for constructors.</summary>
    public static class ConstructorInfoExtensions
    {
        /// <summary>Compiles a delegate that calls a parameterless constructor.</summary>
        /// <typeparam name="T">The type of the created object.</typeparam>
        /// <param name="constructorInfo">The constructor to call.</param>
        /// <returns>A delegate that creates a new instance.</returns>
        public static Func<T> CreateDelegate<T>(this ConstructorInfo constructorInfo)
        {
            ParameterExpression[] parameters = constructorInfo.GetParameters()
                .Select(p => Expression.Parameter(p.ParameterType, p.Name))
                .ToArray();

            NewExpression body = Expression.New(constructorInfo, parameters);

            Expression<Func<T>> lambda = Expression.Lambda<Func<T>>(body, parameters);
            return lambda.Compile();

        }

        /// <summary>Compiles a delegate that calls a constructor with the constructor's own parameters.</summary>
        /// <param name="constructorInfo">The constructor to call.</param>
        /// <returns>A delegate that takes the constructor's parameters and creates a new instance.</returns>
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public static Delegate CreateDelegate(this ConstructorInfo constructorInfo)
        {
            ParameterExpression[] parameters = constructorInfo.GetParameters()
                .Select(p => Expression.Parameter(p.ParameterType, p.Name))
                .ToArray();

            NewExpression body = Expression.New(constructorInfo, parameters);

            LambdaExpression lambda = Expression.Lambda(body, parameters);
            return lambda.Compile();
        }
    }
}
