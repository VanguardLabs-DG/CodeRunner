using CodeWalker.GameFiles;
using SharpDX;

namespace CodeWalker.Project.Events
{
    public struct TransformSnapshot
    {
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public Vector3 Scale { get; private set; }

        public TransformSnapshot(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            Position = position;
            Rotation = rotation;
            Scale = scale;
        }
    }

    public sealed class EntityTransformChanged : IProjectEvent
    {
        public YmapEntityDef Entity { get; private set; }
        public TransformSnapshot Before { get; private set; }
        public TransformSnapshot After { get; private set; }

        public EntityTransformChanged(YmapEntityDef entity, TransformSnapshot before, TransformSnapshot after)
        {
            Entity = entity;
            Before = before;
            After = after;
        }
    }
}
