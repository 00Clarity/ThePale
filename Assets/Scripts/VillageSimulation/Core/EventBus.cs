using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// Central event bus for decoupled system communication.
    /// Systems publish events, other systems subscribe to them.
    /// This allows systems to be added/removed without breaking others.
    /// 
    /// USAGE:
    ///   Subscribe:   EventBus.Subscribe<TickEvent>(OnTick);
    ///   Unsubscribe: EventBus.Unsubscribe<TickEvent>(OnTick);
    ///   Publish:     EventBus.Publish(new TickEvent { hour = 6f });
    /// </summary>
    public static class EventBus
    {
        private static Dictionary<Type, List<Delegate>> listeners = new Dictionary<Type, List<Delegate>>();
        private static bool enableLogging = false;

        /// <summary>
        /// Subscribe a callback to an event type.
        /// Remember to Unsubscribe in OnDisable/OnDestroy!
        /// </summary>
        public static void Subscribe<T>(Action<T> callback)
        {
            var type = typeof(T);
            if (!listeners.ContainsKey(type))
                listeners[type] = new List<Delegate>();
            
            if (!listeners[type].Contains(callback))
                listeners[type].Add(callback);
        }

        /// <summary>
        /// Unsubscribe a callback from an event type.
        /// Always call this when your MonoBehaviour is disabled/destroyed!
        /// </summary>
        public static void Unsubscribe<T>(Action<T> callback)
        {
            var type = typeof(T);
            if (listeners.ContainsKey(type))
                listeners[type].Remove(callback);
        }

        /// <summary>
        /// Publish an event to all subscribers.
        /// </summary>
        public static void Publish<T>(T evt)
        {
            var type = typeof(T);
            
            if (enableLogging)
                Debug.Log($"[EventBus] Publishing: {type.Name}");
            
            if (listeners.ContainsKey(type))
            {
                // ToList() prevents modification during iteration
                foreach (var listener in listeners[type].ToArray())
                {
                    try
                    {
                        ((Action<T>)listener)(evt);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[EventBus] Error in listener for {type.Name}: {e}");
                    }
                }
            }
        }

        /// <summary>
        /// Clear all subscriptions. Useful for scene changes or testing.
        /// </summary>
        public static void Clear()
        {
            listeners.Clear();
        }

        /// <summary>
        /// Enable/disable debug logging for all events.
        /// </summary>
        public static void SetLogging(bool enabled)
        {
            enableLogging = enabled;
        }

        /// <summary>
        /// Get subscriber count for an event type. Useful for debugging.
        /// </summary>
        public static int GetSubscriberCount<T>()
        {
            var type = typeof(T);
            return listeners.ContainsKey(type) ? listeners[type].Count : 0;
        }
    }
}
