using RBX_Alt_Manager.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace RBX_Alt_Manager.Services
{
    public sealed class InstanceManager
    {
        private readonly ConcurrentDictionary<Guid, ManagedInstance> instances = new ConcurrentDictionary<Guid, ManagedInstance>();

        public event EventHandler<InstanceChangedEventArgs> InstanceChanged;

        public int ActiveCount => instances.Values.Count(x => x.State == LaunchState.Preparing || x.State == LaunchState.Launching || x.State == LaunchState.Running);

        public ManagedInstance Register(LaunchRequest request)
        {
            ManagedInstance instance = new ManagedInstance(request);
            instances[request.Id] = instance;
            InstanceChanged?.Invoke(this, new InstanceChangedEventArgs(instance));
            return instance;
        }

        public bool Transition(Guid requestId, LaunchState state, int? processId = null)
        {
            if (!instances.TryGetValue(requestId, out ManagedInstance instance)) return false;

            instance.TransitionTo(state, processId);
            InstanceChanged?.Invoke(this, new InstanceChangedEventArgs(instance));
            return true;
        }

        public IReadOnlyCollection<ManagedInstance> Snapshot()
        {
            return instances.Values.OrderByDescending(x => x.CreatedAtUtc).ToArray();
        }
    }
}
