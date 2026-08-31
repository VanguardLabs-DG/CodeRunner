using System;
using System.Collections.Generic;

namespace CodeWalker.Project.Commands
{
    public sealed class CommandManager
    {
        private readonly Stack<IProjectCommand> undoStack = new Stack<IProjectCommand>();
        private readonly Stack<IProjectCommand> redoStack = new Stack<IProjectCommand>();
        private CompositeCommand activeTransaction;

        public bool CanUndo { get { lock (this) return undoStack.Count > 0; } }
        public bool CanRedo { get { lock (this) return redoStack.Count > 0; } }
        public IEnumerable<IProjectCommand> UndoHistory
        {
            get { lock (this) return new List<IProjectCommand>(undoStack); }
        }
        public IEnumerable<IProjectCommand> RedoHistory
        {
            get { lock (this) return new List<IProjectCommand>(redoStack); }
        }

        public void Record(IProjectCommand command)
        {
            if (command == null) throw new ArgumentNullException("command");

            lock (this)
            {
                if (activeTransaction != null)
                {
                    activeTransaction.Add(command);
                }
                else
                {
                    undoStack.Push(command);
                    redoStack.Clear();
                }
            }
        }

        public void Execute(IProjectCommand command)
        {
            if (command == null) throw new ArgumentNullException("command");
            try
            {
                command.Execute();
                Record(command);
            }
            catch
            {
                RollbackTransaction();
                throw;
            }
        }

        public void Undo()
        {
            IProjectCommand command;
            lock (this)
            {
                if (undoStack.Count == 0) return;
                command = undoStack.Pop();
            }

            try
            {
                command.Undo();
                lock (this) redoStack.Push(command);
            }
            catch
            {
                lock (this) undoStack.Push(command);
                throw;
            }
        }

        public void Redo()
        {
            IProjectCommand command;
            lock (this)
            {
                if (redoStack.Count == 0) return;
                command = redoStack.Pop();
            }

            try
            {
                command.Execute();
                lock (this) undoStack.Push(command);
            }
            catch
            {
                lock (this) redoStack.Push(command);
                throw;
            }
        }

        public IDisposable BeginTransaction(string description)
        {
            lock (this)
            {
                if (activeTransaction != null)
                    throw new InvalidOperationException("Nested transactions are not supported.");

                activeTransaction = new CompositeCommand(description);
                return new TransactionScope(this);
            }
        }

        private void CommitTransaction()
        {
            lock (this)
            {
                if (activeTransaction == null) return;

                CompositeCommand transaction = activeTransaction;
                activeTransaction = null;
                if (transaction.Count == 0) return;

                undoStack.Push(transaction);
                redoStack.Clear();
            }
        }

        private void RollbackTransaction()
        {
            CompositeCommand transaction;
            lock (this)
            {
                transaction = activeTransaction;
                activeTransaction = null;
            }

            if (transaction != null)
                transaction.Undo();
        }

        private sealed class TransactionScope : IDisposable
        {
            private readonly CommandManager owner;
            private bool disposed;

            public TransactionScope(CommandManager owner)
            {
                this.owner = owner;
            }

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                owner.CommitTransaction();
            }
        }

        private sealed class CompositeCommand : IProjectCommand
        {
            private readonly List<IProjectCommand> commands = new List<IProjectCommand>();

            public string Description { get; private set; }
            public int Count { get { return commands.Count; } }

            public CompositeCommand(string description)
            {
                Description = description ?? "Transaction";
            }

            public void Add(IProjectCommand command)
            {
                commands.Add(command);
            }

            public bool CanMergeWith(IProjectCommand other)
            {
                return false;
            }

            public void Execute()
            {
                foreach (IProjectCommand command in commands) command.Execute();
            }

            public void Undo()
            {
                for (int i = commands.Count - 1; i >= 0; i--) commands[i].Undo();
            }

            public override string ToString()
            {
                return Description;
            }
        }
    }
}
