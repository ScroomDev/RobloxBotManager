using RBX_Alt_Manager.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace RBX_Alt_Manager.Services
{
    public sealed class LaunchQueueService
    {
        private readonly ConcurrentDictionary<Guid, LaunchRequest> requests = new ConcurrentDictionary<Guid, LaunchRequest>();

        public event EventHandler<LaunchStateChangedEventArgs> StateChanged;

        public int QueuedCount => requests.Values.Count(x => x.State == LaunchState.Queued);

        public LaunchRequest Enqueue(long userId, string username, long placeId, string jobId, bool followUser, bool joinVip)
        {
            LaunchRequest request = new LaunchRequest(userId, username, placeId, jobId, followUser, joinVip);
            requests[request.Id] = request;
            StateChanged?.Invoke(this, new LaunchStateChangedEventArgs(request, LaunchState.Queued));
            return request;
        }

        public bool Transition(Guid requestId, LaunchState state, string message = null)
        {
            if (!requests.TryGetValue(requestId, out LaunchRequest request)) return false;

            LaunchState previous = request.State;
            request.TransitionTo(state, message);
            StateChanged?.Invoke(this, new LaunchStateChangedEventArgs(request, previous));
            return true;
        }

        public IReadOnlyCollection<LaunchRequest> Snapshot()
        {
            return requests.Values.OrderByDescending(x => x.CreatedAtUtc).ToArray();
        }

        public int ClearCompleted()
        {
            int removed = 0;
            foreach (LaunchRequest request in requests.Values.Where(x => x.State == LaunchState.Failed || x.State == LaunchState.Cancelled || x.State == LaunchState.Exited).ToArray())
                if (requests.TryRemove(request.Id, out _)) removed++;

            return removed;
        }
    }
}
