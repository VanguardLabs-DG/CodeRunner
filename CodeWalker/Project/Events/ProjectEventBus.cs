using System;
using System.Collections.Generic;

namespace CodeWalker.Project.Events
{
    public sealed class ProjectEventBus : IProjectEventBus
    {
        private readonly object syncRoot = new object();
        private readonly Dictionary<Type, List<Delegate>> handlers = new Dictionary<Type, List<Delegate>>();

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IProjectEvent
        {
            if (handler == null) throw new ArgumentNullException("handler");

            lock (syncRoot)
            {
                List<Delegate> list;
                if (!handlers.TryGetValue(typeof(TEvent), out list))
                {
                    list = new List<Delegate>();
                    handlers.Add(typeof(TEvent), list);
                }
                list.Add(handler);
            }

            return new Subscription(() =>
            {
                lock (syncRoot)
                {
                    List<Delegate> list;
                    if (handlers.TryGetValue(typeof(TEvent), out list))
                    {
                        list.Remove(handler);
                        if (list.Count == 0) handlers.Remove(typeof(TEvent));
                    }
                }
            });
        }

        public void Publish<TEvent>(TEvent projectEvent) where TEvent : IProjectEvent
        {
            Delegate[] snapshot;
            lock (syncRoot)
            {
                List<Delegate> list;
                snapshot = handlers.TryGetValue(typeof(TEvent), out list)
                    ? list.ToArray()
                    : new Delegate[0];
            }

            foreach (Delegate handler in snapshot) ((Action<TEvent>)handler)(projectEvent);
        }

        private sealed class Subscription : IDisposable
        {
            private readonly Action dispose;
            private bool disposed;

            public Subscription(Action dispose) { this.dispose = dispose; }

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                dispose();
            }
        }
    }
}
