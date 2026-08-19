using System;

namespace RBX_Alt_Manager.Models
{
    public sealed class LaunchStateChangedEventArgs : EventArgs
    {
        public LaunchRequest Request { get; }
        public LaunchState PreviousState { get; }

        public LaunchStateChangedEventArgs(LaunchRequest request, LaunchState previousState)
        {
            Request = request;
            PreviousState = previousState;
        }
    }

    public sealed class InstanceChangedEventArgs : EventArgs
    {
        public ManagedInstance Instance { get; }

        public InstanceChangedEventArgs(ManagedInstance instance)
        {
            Instance = instance;
        }
    }
}
