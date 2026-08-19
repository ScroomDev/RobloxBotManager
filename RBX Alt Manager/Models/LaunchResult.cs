using System;

namespace RBX_Alt_Manager.Models
{
    public sealed class LaunchResult
    {
        public Guid RequestId { get; }
        public LaunchState State { get; }
        public string Message { get; }
        public DateTimeOffset CompletedAtUtc { get; }

        public LaunchResult(Guid requestId, LaunchState state, string message)
        {
            RequestId = requestId;
            State = state;
            Message = message;
            CompletedAtUtc = DateTimeOffset.UtcNow;
        }
    }
}
