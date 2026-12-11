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
        /// A nonsecret, stable replay identity, or null when replay is unsupported. Override only if conversion
        /// is deterministic across retries, including external dependencies, and change the identity whenever
        /// behavior or configuration changes. This is an author assertion, not a verification of external state.
        /// </summary>
        public virtual string? ReplayIdentity => null;

        internal virtual string? GetReplayIdentity()
        {
            if (!ReferenceEquals(GetRegisteredReplayDependency(FromType, ToType), this))
                return null;
            return ComposeReplayIdentity(GetType(), FromType, ToType, ReplayIdentity);
        }

        internal static string? ComposeReplayIdentity(Type converterType, Type fromType, Type toType, string? identity)
        {
            string? type = converterType.AssemblyQualifiedName;
            string? from = fromType.AssemblyQualifiedName;
            string? to = toType.AssemblyQualifiedName;
            if (string.IsNullOrWhiteSpace(identity) || type is null || from is null || to is null)
                return null;
            string Part(string value) => value.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + value;
            return "conversion-v1:" + Part(type) + Part(from) + Part(to) + Part(identity!);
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

        public static void Register(Conversion converter)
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
