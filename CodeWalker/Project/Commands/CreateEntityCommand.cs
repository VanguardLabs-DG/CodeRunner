using System;
using System.Collections.Generic;
using CodeWalker.GameFiles;
using CodeWalker.Project.Events;
using CodeWalker.World;

namespace CodeWalker.Project.Commands
{
    public sealed class CreateEntityCommand : IProjectCommand
    {
        private readonly YmapFile parentYmap;
        private readonly YmapEntityDef entity;
        private readonly WorldForm worldForm;
        private readonly IProjectEventBus eventBus;
        private int index;
        private bool hasBeenExecuted;

        public string Description { get { return "Create entity"; } }

        public CreateEntityCommand(YmapFile parentYmap, YmapEntityDef entity,
            WorldForm worldForm, IProjectEventBus eventBus)
        {
            if (parentYmap == null) throw new ArgumentNullException("parentYmap");
            if (entity == null) throw new ArgumentNullException("entity");

            this.parentYmap = parentYmap;
            this.entity = entity;
            this.worldForm = worldForm;
            this.eventBus = eventBus;
            index = entity.Index;
        }

        public bool CanMergeWith(IProjectCommand other)
        {
            return false;
        }

        public void Execute()
        {
            if (ContainsEntity())
            {
                index = entity.Index;
                parentYmap.CalcExtents();
                parentYmap.HasChanged = true;
                if (!hasBeenExecuted)
                    eventBus.Publish(new EntityAddedEvent(parentYmap, entity, index));
                hasBeenExecuted = true;
                if (worldForm != null)
                    worldForm.SelectObject(entity);
                return;
            }

            if (!hasBeenExecuted)
                index = parentYmap.AllEntities == null ? 0 : parentYmap.AllEntities.Length;
            if (worldForm != null)
            {
                lock (worldForm.RenderSyncRoot)
                {
                    AddEntity();
                }
            }
            else
            {
                AddEntity();
            }
        }

        private void AddEntity()
        {
            if (hasBeenExecuted)
                InsertEntity();
            else
                parentYmap.AddEntity(entity);
            parentYmap.CalcExtents();
            parentYmap.HasChanged = true;
            eventBus.Publish(new EntityAddedEvent(parentYmap, entity, index));
            hasBeenExecuted = true;

        }

        public void Undo()
        {
            if (!ContainsEntity()) return;

            if (worldForm != null)
            {
                lock (worldForm.RenderSyncRoot)
                {
                    RemoveEntity();
                }
            }
            else
            {
                RemoveEntity();
            }
        }

        private void RemoveEntity()
        {
            if (!parentYmap.RemoveEntity(entity))
                throw new InvalidOperationException("Entity index did not match the YMAP.");
            parentYmap.CalcExtents();
            parentYmap.HasChanged = true;
            eventBus.Publish(new EntityRemovedEvent(parentYmap, entity, index));

            if (worldForm != null && worldForm.CurrentMapSelection.EntityDef == entity)
                worldForm.SelectObject(null);
        }

        private bool ContainsEntity()
        {
            if (parentYmap.AllEntities == null) return false;
            foreach (YmapEntityDef current in parentYmap.AllEntities)
            {
                if (current == entity) return true;
            }
            return false;
        }

        private void InsertEntity()
        {
            var entities = new List<YmapEntityDef>(parentYmap.AllEntities ?? new YmapEntityDef[0]);
            int insertIndex = Math.Max(0, Math.Min(index, entities.Count));
            entities.Insert(insertIndex, entity);
            parentYmap.AllEntities = entities.ToArray();
            for (int i = 0; i < parentYmap.AllEntities.Length; i++)
                parentYmap.AllEntities[i].Index = i;

            if (entity.Parent == null || entity.Parent.Ymap != parentYmap)
            {
                var roots = new List<YmapEntityDef>(parentYmap.RootEntities ?? new YmapEntityDef[0]);
                int rootIndex = Math.Max(0, Math.Min(index, roots.Count));
                roots.Insert(rootIndex, entity);
                parentYmap.RootEntities = roots.ToArray();
            }

            entity.Ymap = parentYmap;
            parentYmap.LodManagerUpdate = true;
        }
    }
}
