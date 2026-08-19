using System;

namespace RBX_Alt_Manager.Models
{
    /// <summary>
    /// Public-safe runtime information for a launched Roblox instance.
    /// </summary>
    public sealed class ManagedInstance
    {
        public Guid Id { get; }
        public Guid LaunchRequestId { get; }
        public long UserId { get; }
        public string Username { get; }
        public long PlaceId { get; }
        public int? ProcessId { get; private set; }
        public LaunchState State { get; private set; }
        public DateTimeOffset CreatedAtUtc { get; }
        public DateTimeOffset UpdatedAtUtc { get; private set; }

        public ManagedInstance(LaunchRequest request)
        {
            Id = Guid.NewGuid();
            LaunchRequestId = request.Id;
            UserId = request.UserId;
            Username = request.Username;
            PlaceId = request.PlaceId;
            State = LaunchState.Preparing;
            CreatedAtUtc = DateTimeOffset.UtcNow;
            UpdatedAtUtc = CreatedAtUtc;
        }

        internal void TransitionTo(LaunchState state, int? processId = null)
        {
            State = state;
            ProcessId = processId ?? ProcessId;
            UpdatedAtUtc = DateTimeOffset.UtcNow;
        }
    }
}
