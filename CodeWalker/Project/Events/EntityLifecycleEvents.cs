using CodeWalker.GameFiles;

namespace CodeWalker.Project.Events
{
    public sealed class EntityAddedEvent : IProjectEvent
    {
        public YmapFile ParentYmap { get; private set; }
        public YmapEntityDef Entity { get; private set; }
        public int Index { get; private set; }

        public EntityAddedEvent(YmapFile parentYmap, YmapEntityDef entity, int index)
        {
            ParentYmap = parentYmap;
            Entity = entity;
            Index = index;
        }
    }

    public sealed class EntityRemovedEvent : IProjectEvent
    {
        public YmapFile ParentYmap { get; private set; }
        public YmapEntityDef Entity { get; private set; }
        public int Index { get; private set; }

        public EntityRemovedEvent(YmapFile parentYmap, YmapEntityDef entity, int index)
        {
            ParentYmap = parentYmap;
            Entity = entity;
            Index = index;
        }
    }
}
