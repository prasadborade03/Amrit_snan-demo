using System;
using System.Collections.Generic;

namespace Snan.Core
{
    /// <summary>
    /// O(1) generic service locator registry avoiding scattered singletons and runtime allocations.
    /// </summary>
    public static class Services
    {
        private static readonly List<Action> ClearCallbacks = new List<Action>(16);

        private static class Slot<T> where T : class
        {
            public static T Instance;
            private static bool s_RegisteredClear;

            public static void EnsureRegisteredForClear()
            {
                if (!s_RegisteredClear)
                {
                    s_RegisteredClear = true;
                    ClearCallbacks.Add(Clear);
                }
            }

            public static void Clear()
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Registers a concrete service instance under interface or class type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Service contract type.</typeparam>
        /// <param name="service">Non-null service instance.</param>
        public static void Register<T>(T service) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            Slot<T>.EnsureRegisteredForClear();
            Slot<T>.Instance = service;
        }

        /// <summary>
        /// Retrieves a registered service of type <typeparamref name="T"/>, throwing if not registered.
        /// </summary>
        /// <typeparam name="T">Service contract type.</typeparam>
        /// <returns>The registered service instance.</returns>
        public static T Get<T>() where T : class
        {
            T instance = Slot<T>.Instance;
            if (instance == null)
            {
                throw new InvalidOperationException("Service of type '" + typeof(T).Name + "' is not registered.");
            }

            return instance;
        }

        /// <summary>
        /// Attempts to retrieve a registered service of type <typeparamref name="T"/> without throwing.
        /// </summary>
        /// <typeparam name="T">Service contract type.</typeparam>
        /// <param name="service">Resolved service instance, or <c>null</c> when missing.</param>
        /// <returns><c>true</c> if registered; otherwise <c>false</c>.</returns>
        public static bool TryGet<T>(out T service) where T : class
        {
            service = Slot<T>.Instance;
            return service != null;
        }

        /// <summary>
        /// Unregisters any service registered under <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Service contract type.</typeparam>
        public static void Unregister<T>() where T : class
        {
            Slot<T>.Instance = null;
        }

        /// <summary>
        /// Clears all registered services. Primarily used during teardown and unit tests.
        /// </summary>
        public static void ClearAll()
        {
            for (int i = 0; i < ClearCallbacks.Count; i++)
            {
                ClearCallbacks[i]?.Invoke();
            }
        }
    }
}
