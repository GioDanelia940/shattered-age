using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Base of the game-wide event channel assets (D7). Anything holding the asset can raise it or listen.
    /// Listeners subscribe in OnEnable and unsubscribe in OnDisable. Every listener is dropped when a play
    /// session starts, so a missed unsubscribe can't leak into the next play (domain reload is off, D5).
    /// </summary>
    public abstract class EventChannelBase : ScriptableObject
    {
        // Channels that gained listeners this session. This registry is the reset mechanism itself (D5).
        static readonly HashSet<EventChannelBase> WithListeners = new HashSet<EventChannelBase>();

        protected static void Register(EventChannelBase channel) => WithListeners.Add(channel);

        protected abstract void ClearListeners();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void DropAllListeners()
        {
            foreach (EventChannelBase channel in WithListeners)
                if (channel != null) channel.ClearListeners();
            WithListeners.Clear();
        }
    }

    /// <summary>An event channel without a payload, e.g. "the player rested".</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Events/Event Channel")]
    public sealed class EventChannel : EventChannelBase
    {
        Action listeners;

        public event Action Raised
        {
            add
            {
                listeners += value;
                Register(this);
            }
            remove => listeners -= value;
        }

        public void Raise() => listeners?.Invoke();

        protected override void ClearListeners() => listeners = null;
    }

    /// <summary>An event channel with a payload. Make a sealed subclass per payload type so it can be an asset.</summary>
    public abstract class EventChannel<T> : EventChannelBase
    {
        Action<T> listeners;

        public event Action<T> Raised
        {
            add
            {
                listeners += value;
                Register(this);
            }
            remove => listeners -= value;
        }

        public void Raise(T value) => listeners?.Invoke(value);

        protected override void ClearListeners() => listeners = null;
    }
}
