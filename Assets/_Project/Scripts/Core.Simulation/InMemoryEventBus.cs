using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class InMemoryEventBus : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IGameEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            var type = typeof(TEvent);
            if (!_subscribers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>();
                _subscribers[type] = list;
            }
            list.Add(handler);
            return new Subscription(list, handler);
        }

        public void Publish<TEvent>(TEvent gameEvent) where TEvent : IGameEvent
        {
            if (!_subscribers.TryGetValue(typeof(TEvent), out var list) || list.Count == 0)
                return;

            var snapshot = list.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                ((Action<TEvent>)snapshot[i])(gameEvent);
            }
        }

        private sealed class Subscription : IDisposable
        {
            private readonly List<Delegate> _list;
            private readonly Delegate _handler;
            private bool _disposed;

            public Subscription(List<Delegate> list, Delegate handler)
            {
                _list = list;
                _handler = handler;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                _list.Remove(_handler);
            }
        }
    }

    public sealed class GameCommandDispatcher : IGameCommandDispatcher
    {
        private readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public void Register<TCommand>(Action<TCommand> handler) where TCommand : IGameCommand
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            _handlers[typeof(TCommand)] = handler;
        }

        public void Dispatch<TCommand>(TCommand command) where TCommand : IGameCommand
        {
            if (_handlers.TryGetValue(typeof(TCommand), out var handler))
            {
                ((Action<TCommand>)handler)(command);
            }
        }
    }
}
