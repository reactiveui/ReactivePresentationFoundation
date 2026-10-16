namespace System.Windows.Threading
{
    /// <summary>Associates an object with its creating thread's dispatcher.</summary>
#nullable disable annotations
    public abstract class DispatcherObject
    {
#nullable restore annotations
        /// <summary>Stores the creating dispatcher until immutable detachment.</summary>
        private Dispatcher? _dispatcher = Dispatcher.CurrentDispatcher;
        /// <summary>Initializes an object associated with the creating dispatcher.</summary>
        protected DispatcherObject() { }
        /// <summary>Gets the owner; frozen detached objects return null.</summary>
#nullable disable annotations
        [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Advanced)]
        public Dispatcher Dispatcher
        {
#nullable restore annotations
            get => global::System.Threading.Volatile.Read(ref _dispatcher)!;
        }
        /// <summary>Gets whether immutable derived state permits independent read access.</summary>
        internal virtual bool IsDispatcherAccessThreadIndependent => false;
        /// <summary>Determines whether this thread may read the object.</summary>
        /// <returns>Whether access is permitted.</returns>
        [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
        public bool CheckAccess() => IsDispatcherAccessThreadIndependent || Dispatcher?.CheckAccess() != false;
        /// <summary>Throws when another thread owns the object.</summary>
        [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
        public void VerifyAccess()
        {
            if (CheckAccess()) return;
            throw new global::System.InvalidOperationException("The calling thread cannot access this object because another thread owns it.");
        }
        /// <summary>Releases dispatcher ownership after immutable values have been installed.</summary>
        internal void DetachFromDispatcher() => global::System.Threading.Volatile.Write(ref _dispatcher, null);
    }
}

