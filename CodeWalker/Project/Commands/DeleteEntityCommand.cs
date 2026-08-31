using System;
using System.Collections.Generic;
using CodeWalker.GameFiles;
using CodeWalker.Project.Events;
using CodeWalker.World;

namespace CodeWalker.Project.Commands
{
    public sealed class DeleteEntityCommand : IProjectCommand
    {
        private readonly YmapFile parentYmap;
        private readonly YmapEntityDef entity;
        private readonly WorldForm worldForm;
        private readonly IProjectEventBus eventBus;
        private readonly int index;
        private readonly int rootIndex;
        private readonly MapSelection selectionToRestore;

        public string Description { get { return "Delete entity"; } }

        public DeleteEntityCommand(YmapFile parentYmap, YmapEntityDef entity,
            WorldForm worldForm, IProjectEventBus eventBus)
        {
            if (parentYmap == null) throw new ArgumentNullException("parentYmap");
            if (entity == null) throw new ArgumentNullException("entity");

            this.parentYmap = parentYmap;
            this.entity = entity;
            this.worldForm = worldForm;
            this.eventBus = eventBus;
            index = entity.Index;
            rootIndex = FindRootIndex(parentYmap, entity);
            selectionToRestore = worldForm != null ? worldForm.CurrentMapSelection : new MapSelection();
        }

        public bool CanMergeWith(IProjectCommand other)
        {
            return false;
        }

        public void Execute()
        {
            if (!CanDelete(parentYmap, entity))
                throw new InvalidOperationException("Entities with children cannot be deleted.");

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
            if (!HasExpectedIndex())
                throw new InvalidOperationException("Entity index did not match the YMAP.");

            if (!parentYmap.RemoveEntity(entity))
                throw new InvalidOperationException("Entity index did not match the YMAP.");

            parentYmap.CalcExtents();
            parentYmap.HasChanged = true;

            if (worldForm != null && IsSelected())
                worldForm.SelectObject(null);

            eventBus.Publish(new EntityRemovedEvent(parentYmap, entity, index));
        }

        public void Undo()
        {
            if (worldForm != null)
            {
                lock (worldForm.RenderSyncRoot)
                {
                    RestoreEntity();
                }
            }
            else
            {
                RestoreEntity();
            }
        }

        private void RestoreEntity()
        {
            InsertEntity();
            parentYmap.CalcExtents();
            parentYmap.HasChanged = true;
            eventBus.Publish(new EntityAddedEvent(parentYmap, entity, index));

            if (worldForm != null)
            {
                if (selectionToRestore.MultipleSelectionItems != null)
                    worldForm.SelectMulti(selectionToRestore.MultipleSelectionItems, false, false);
                else
                    worldForm.SelectObject(entity);
            }
        }

        private bool IsSelected()
        {
            MapSelection selection = worldForm.CurrentMapSelection;
            if (selection.EntityDef == entity)
                return true;

            if (selection.MultipleSelectionItems == null)
                return false;

            foreach (MapSelection item in selection.MultipleSelectionItems)
            {
                if (item.EntityDef == entity)
                    return true;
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
                int insertRootIndex = Math.Max(0, Math.Min(rootIndex, roots.Count));
                roots.Insert(insertRootIndex, entity);
                parentYmap.RootEntities = roots.ToArray();
            }

            entity.Ymap = parentYmap;
            parentYmap.LodManagerUpdate = true;
        }

        private static int FindRootIndex(YmapFile ymap, YmapEntityDef entity)
        {
            if (ymap.RootEntities == null) return 0;
            for (int i = 0; i < ymap.RootEntities.Length; i++)
            {
                if (ymap.RootEntities[i] == entity) return i;
            }
            return ymap.RootEntities.Length;
        }

        private bool HasExpectedIndex()
        {
            return parentYmap.AllEntities != null &&
                index >= 0 && index < parentYmap.AllEntities.Length &&
                parentYmap.AllEntities[index] == entity;
        }

        public static bool CanDelete(YmapFile ymap, YmapEntityDef entity)
        {
            if (ymap == null || entity == null || entity.Ymap != ymap)
                return false;
            if (entity._CEntityDef.numChildren != 0)
                return false;
            if (ymap.AllEntities == null)
                return false;

            for (int i = entity.Index + 1; i < ymap.AllEntities.Length; i++)
            {
                if (ymap.AllEntities[i]._CEntityDef.numChildren != 0)
                    return false;
            }
            return true;
        }
    }
}
