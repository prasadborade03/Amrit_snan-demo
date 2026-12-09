using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snan.Core
{
    /// <summary>
    /// Static typed publish/subscribe event bus with zero steady-state heap allocations.
    /// </summary>
    public static class EventBus
    {
        private static readonly List<Action> ClearCallbacks = new List<Action>(16);

        private static class Channel<T> where T : struct
        {
            public static readonly List<Action<T>> Handlers = new List<Action<T>>(8);
            public static readonly List<Action<T>> PendingAdds = new List<Action<T>>(4);
            public static readonly List<Action<T>> PendingRemoves = new List<Action<T>>(4);
            public static bool IsPublishing;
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
                Handlers.Clear();
                PendingAdds.Clear();
                PendingRemoves.Clear();
                IsPublishing = false;
            }
        }

        /// <summary>
        /// Subscribes a listener for events of type <typeparamref name="T"/>.
        /// Duplicate subscriptions of the same delegate are ignored.
        /// </summary>
        /// <typeparam name="T">The value-type event struct.</typeparam>
        /// <param name="handler">Callback invoked when <typeparamref name="T"/> is published.</param>
        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
            {
                return;
            }

            Channel<T>.EnsureRegisteredForClear();

            if (Channel<T>.IsPublishing)
            {
                Channel<T>.PendingRemoves.Remove(handler);
                if (!Channel<T>.Handlers.Contains(handler) && !Channel<T>.PendingAdds.Contains(handler))
                {
                    Channel<T>.PendingAdds.Add(handler);
                }

                return;
            }

            if (!Channel<T>.Handlers.Contains(handler))
            {
                Channel<T>.Handlers.Add(handler);
            }
        }

        /// <summary>
        /// Unsubscribes a previously registered listener for events of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The value-type event struct.</typeparam>
        /// <param name="handler">Callback to remove.</param>
        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
            {
                return;
            }

            if (Channel<T>.IsPublishing)
            {
                Channel<T>.PendingAdds.Remove(handler);
                if (!Channel<T>.PendingRemoves.Contains(handler))
                {
                    Channel<T>.PendingRemoves.Add(handler);
                }

                return;
            }

            Channel<T>.Handlers.Remove(handler);
        }

        /// <summary>
        /// Publishes an event of type <typeparamref name="T"/> synchronously to all current subscribers.
        /// Re-entrant subscriptions or unsubscriptions are deferred until dispatch completes.
        /// </summary>
        /// <typeparam name="T">The value-type event struct.</typeparam>
        /// <param name="evt">Event payload passed by readonly reference.</param>
        public static void Publish<T>(in T evt) where T : struct
        {
            List<Action<T>> handlers = Channel<T>.Handlers;
            int count = handlers.Count;
            if (count == 0)
            {
                return;
            }

            bool wasPublishing = Channel<T>.IsPublishing;
            Channel<T>.IsPublishing = true;

            try
            {
                for (int i = 0; i < count; i++)
                {
                    Action<T> handler = handlers[i];
                    if (handler == null)
                    {
                        continue;
                    }

                    if (Channel<T>.PendingRemoves.Contains(handler))
                    {
                        continue;
                    }

                    try
                    {
                        handler.Invoke(evt);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }
            }
            finally
            {
                Channel<T>.IsPublishing = wasPublishing;

                if (!wasPublishing)
                {
                    List<Action<T>> removes = Channel<T>.PendingRemoves;
                    for (int i = 0; i < removes.Count; i++)
                    {
                        handlers.Remove(removes[i]);
                    }
                    removes.Clear();

                    List<Action<T>> adds = Channel<T>.PendingAdds;
                    for (int i = 0; i < adds.Count; i++)
                    {
                        if (!handlers.Contains(adds[i]))
                        {
                            handlers.Add(adds[i]);
                        }
                    }
                    adds.Clear();
                }
            }
        }

        /// <summary>
        /// Clears all subscriptions across every event channel. Call on scene teardown or between unit tests.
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
