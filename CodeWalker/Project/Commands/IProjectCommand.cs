namespace CodeWalker.Project.Commands
{
    public interface IProjectCommand
    {
        string Description { get; }

        bool CanMergeWith(IProjectCommand other);

        void Execute();

        void Undo();
    }
}
