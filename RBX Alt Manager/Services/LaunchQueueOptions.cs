using System;

namespace RBX_Alt_Manager.Services
{
    public sealed class LaunchQueueOptions
    {
        public int MaxAttempts { get; set; } = 3;
        public TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromSeconds(2);
        public TimeSpan InterLaunchDelay { get; set; } = TimeSpan.FromSeconds(8);

        internal TimeSpan GetRetryDelay(int completedAttempts)
        {
            double multiplier = Math.Pow(2, Math.Max(0, completedAttempts - 1));
            double jitterMilliseconds = (completedAttempts * 137) % 400;
            return TimeSpan.FromMilliseconds((RetryBaseDelay.TotalMilliseconds * multiplier) + jitterMilliseconds);
        }
    }
}
