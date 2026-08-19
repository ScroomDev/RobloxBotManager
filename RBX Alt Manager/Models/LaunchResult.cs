using System;

namespace RBX_Alt_Manager.Models
{
    public sealed class LaunchResult
    {
        public Guid RequestId { get; }
        public LaunchState State { get; }
        public string Message { get; }
        public bool Retryable { get; }
        public int? ProcessId { get; }
        public DateTimeOffset CompletedAtUtc { get; }

        public LaunchResult(Guid requestId, LaunchState state, string message, bool retryable = false, int? processId = null)
        {
            RequestId = requestId;
            State = state;
            Message = message;
            Retryable = retryable;
            ProcessId = processId;
            CompletedAtUtc = DateTimeOffset.UtcNow;
        }
    }
}
