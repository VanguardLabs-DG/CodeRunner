using CodeWalker.GameFiles;
using CodeWalker.Project.Events;
using CodeWalker.World;
using SharpDX;

namespace CodeWalker.Project.Commands
{
    public sealed class TransformEntityCommand : IProjectCommand
    {
        private readonly MapSelection selection;
        private readonly WorldForm worldForm;
        private readonly bool editPivot;
        private readonly WidgetMode mode;
        private readonly TransformSnapshot before;
        private readonly TransformSnapshot after;

        public string Description { get; private set; }

        public TransformEntityCommand(MapSelection selection, WidgetMode mode,
            Vector3 startPosition, Quaternion startRotation, Vector3 startScale,
            WorldForm worldForm, bool editPivot)
        {
            this.selection = selection;
            this.mode = mode;
            this.worldForm = worldForm;
            this.editPivot = editPivot;
            before = new TransformSnapshot(startPosition, startRotation, startScale);
            after = new TransformSnapshot(selection.WidgetPosition, selection.WidgetRotation, selection.WidgetScale);
            Description = "Transform selection";
        }

        public bool CanMergeWith(IProjectCommand other)
        {
            TransformEntityCommand command = other as TransformEntityCommand;
            return command != null && command.mode == mode && command.selection.EntityDef == selection.EntityDef;
        }

        public void Execute() { Apply(after, before, after); }

        public void Undo() { Apply(before, after, before); }

        private void Apply(TransformSnapshot state, TransformSnapshot eventBefore, TransformSnapshot eventAfter)
        {
            if (selection.MultipleSelectionItems != null)
                worldForm.SelectMulti(selection.MultipleSelectionItems, false, false);
            else if (selection.EntityDef != null)
                worldForm.SelectObject(selection.EntityDef, null, false);

            switch (mode)
            {
                case WidgetMode.Position: selection.SetPosition(state.Position, editPivot); break;
                case WidgetMode.Rotation: selection.SetRotation(state.Rotation, editPivot); break;
                case WidgetMode.Scale: selection.SetScale(state.Scale, editPivot); break;
            }

            selection.UpdateGraphics(worldForm);
            worldForm.SetWidgetPosition(selection.WidgetPosition);
            worldForm.SetWidgetRotation(selection.WidgetRotation);
            worldForm.SetWidgetScale(selection.WidgetScale);
            if (selection.EntityDef != null)
            {
                worldForm.ProjectEventBus.Publish(new EntityTransformChanged(
                    selection.EntityDef,
                    eventBefore,
                    eventAfter));
            }
        }

        public override string ToString()
        {
            return Description;
        }
    }
}
