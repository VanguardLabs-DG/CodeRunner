using System;

namespace CodeWalker.Project.Events
{
    public interface IProjectEvent
    {
    }

    public interface IProjectEventBus
    {
        IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IProjectEvent;

        void Publish<TEvent>(TEvent projectEvent) where TEvent : IProjectEvent;
    }
}
