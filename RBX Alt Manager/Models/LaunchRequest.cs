using Newtonsoft.Json;
using System;

namespace RBX_Alt_Manager.Models
{
    /// <summary>
    /// A deliberately non-sensitive description of a requested launch.
    /// Authentication material must never be added to this model.
    /// </summary>
    public sealed class LaunchRequest
    {
        public Guid Id { get; }
        public long UserId { get; }
        public string Username { get; }
        public long PlaceId { get; }
        [JsonIgnore]
        public string JobId { get; }
        public bool FollowUser { get; }
        public bool JoinVip { get; }
        public LaunchState State { get; private set; }
        public int Attempt { get; private set; }
        public DateTimeOffset CreatedAtUtc { get; }
        public DateTimeOffset? UpdatedAtUtc { get; private set; }
        public string Message { get; private set; }

        public LaunchRequest(long userId, string username, long placeId, string jobId, bool followUser, bool joinVip)
        {
            Id = Guid.NewGuid();
            UserId = userId;
            Username = username ?? string.Empty;
            PlaceId = placeId;
            JobId = jobId ?? string.Empty;
            FollowUser = followUser;
            JoinVip = joinVip;
            State = LaunchState.Queued;
            CreatedAtUtc = DateTimeOffset.UtcNow;
        }

        internal void TransitionTo(LaunchState state, string message)
        {
            State = state;
            Message = message;
            UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        internal int BeginAttempt()
        {
            Attempt += 1;
            UpdatedAtUtc = DateTimeOffset.UtcNow;
            return Attempt;
        }
    }
}
