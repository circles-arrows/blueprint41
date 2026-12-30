using System;
using System.Collections.Generic;
using System.Linq;
using Blueprint41.TypeConversion;

namespace Blueprint41.Core
{
    public abstract partial class Conversion
    {
        #region DateTime Specific

        internal const long MaxDateTimeInMS = 253402300800000;
        internal const long MinDateTimeInMS = -62135596800000;

        public static readonly DateTime MinDateTime = FromTimeInMS(MinDateTimeInMS);
        public static readonly DateTime MaxDateTime = FromTimeInMS(MaxDateTimeInMS);

        private protected static DateTime FromTimeInMS(long value)
        {
            long ticks = (value >= MaxDateTimeInMS) ? (MaxDateTimeInMS * 10000L) - 1 : value * 10000L;
            ticks = (value <= MinDateTimeInMS) ? unchecked((MinDateTimeInMS * 10000L)) : ticks;
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).Add(new TimeSpan(ticks)).ToUniversalTime();
        }
        private protected static long ToTimeInMS(DateTime value)
        {
            //if date is not utc convert to utc.
            DateTime utcTime = value.Kind != DateTimeKind.Utc ? value.ToUniversalTime() : value;

            //return value.Ticks;
            DateTime dt = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return (long)utcTime.Subtract(dt).TotalMilliseconds;
        }

        protected static DateTime FixDateTime(DateTime value)
        {
            if (value.IsMin())
                return MinDateTime;

            if (value.IsMax())
                return MaxDateTime;

            return value;
        }

        #endregion

        public abstract Type FromType { get; }
        public abstract Type ToType { get; }

        /// <summary>
        /// The replay identity of a registered conversion, or null when the conversion is not replayable. Directional conversions are built in
        /// and unique per type pair, so the type pair identifies the conversion.
        /// </summary>
        internal virtual string? GetReplayIdentity()
        {
            if (!ReferenceEquals(GetRegisteredReplayDependency(FromType, ToType), this))
                return null;
            return ComposeReplayIdentity(FromType, ToType);
        }

        internal static string ComposeReplayIdentity(Type fromType, Type toType) => "bp41:" + GetStableTypeName(fromType) + "->" + GetStableTypeName(toType);

        /// <summary>
        /// The full type name without assembly names or versions, so it stays the same across Blueprint41 releases and target frameworks.
        /// </summary>
        internal static string GetStableTypeName(Type type)
        {
            if (type.IsArray)
                return GetStableTypeName(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
            if (!type.IsGenericType)
                return type.FullName ?? type.Name;
            Type definition = type.GetGenericTypeDefinition();
            return (definition.FullName ?? definition.Name) + "[" + string.Join(",", type.GetGenericArguments().Select(GetStableTypeName)) + "]";
        }

        internal static Conversion? GetRegisteredReplayDependency(Type from, Type to)
        {
            Register();
            return registeredConverters.FirstOrDefault(item => item.FromType == from && item.ToType == to);
        }

        private static bool registrationsLoaded;
        private static bool conversionsInUse;
        internal abstract void RegisterConversion();

        private static void InitializeRegistrations()
        {
            if (registrationsLoaded)
                return;

            AddBuiltIn(new DecimalToLong());
            AddBuiltIn(new LongToDecimal());
            AddBuiltIn(new DateTimeToLong());
            AddBuiltIn(new LongToDateTime());
            AddBuiltIn(new GuidToString());
            AddBuiltIn(new StringToGuid());
            RegisterCollectionConversions();
            registrationsLoaded = true;
        }

        private static void AddBuiltIn(Conversion converter)
        {
            converter.RegisterConversion();
            registeredConverters.Add(converter);
        }

        internal static void Register(Conversion converter)
        {
            if (converter is null)
                throw new ArgumentNullException(nameof(converter));

            lock (typeof(Conversion))
            {
                if (conversionsInUse)
                    throw new InvalidOperationException("Conversions must be registered before any conversion is used.");

                InitializeRegistrations();
                if (registeredConverters.Any(item => item.FromType == converter.FromType && item.ToType == converter.ToType))
                    throw new InvalidOperationException($"A conversion from '{converter.FromType}' to '{converter.ToType}' is already registered.");

                converter.RegisterConversion();
                registeredConverters.Add(converter);
            }
        }

        static private protected void Register()
        {
            lock (typeof(Conversion))
            {
                InitializeRegistrations();
                conversionsInUse = true;
            }
        }

        private static readonly List<Conversion> registeredConverters = new List<Conversion>();
        private static AtomicDictionary<Type, AtomicDictionary<Type, Conversion?>> cache = new AtomicDictionary<Type, AtomicDictionary<Type, Conversion?>>();
        public static object? Convert(Type from, Type to, object? value)
        {
            if (value is null && from?.BaseType == typeof(ValueType) && (!from.IsGenericType || from.GetGenericTypeDefinition() != typeof(Nullable<>)))
                throw new NullReferenceException($"Cannot convert null to '{from.Name}'");

            if (from == to)
                return value;

            Conversion? converter = GetConverter(from!, to); // BUG: C#8 thinks it might be null due to -> if (from?.BaseType... etc
            if (converter is null)
                return value;

            return converter.Convert(value);
        }

        internal static Conversion? GetConverter(Type fromType, Type toType)
        {
            if (fromType == toType)
                return null;

            Register();

            AtomicDictionary<Type, Conversion?> toCache = cache.TryGetOrAdd(fromType, key => new AtomicDictionary<Type, Core.Conversion?>());

            Conversion? converter = toCache.TryGetOrAdd(toType, key =>
            {
                converter = registeredConverters.FirstOrDefault(item => item.FromType == fromType && item.ToType == toType);
                if (converter is null)
                {
                    Type genericConversionType = typeof(ConversionInstance<,>).MakeGenericType(fromType, toType);
                    converter = (Conversion)Activator.CreateInstance(genericConversionType, true)!;
                    if (!converter.IsValidConversion())
                        converter = null;
                }
                return converter;
            });

            return converter;
        }

        internal abstract bool IsValidConversion();
        public abstract object? Convert(object? value);
    }
}
