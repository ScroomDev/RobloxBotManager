using RBX_Alt_Manager.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RBX_Alt_Manager.Services
{
    public sealed class ProcessMonitorService
    {
        public ISet<int> CaptureRobloxProcessIds()
        {
            return new HashSet<int>(Process.GetProcessesByName("RobloxPlayerBeta").Select(x => x.Id));
        }

        public async Task<Process> WaitForNewRobloxProcessAsync(ISet<int> existingProcessIds, TimeSpan timeout, CancellationToken cancellationToken)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow.Add(timeout);
            while (DateTimeOffset.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Process process = Process.GetProcessesByName("RobloxPlayerBeta")
                    .FirstOrDefault(x => existingProcessIds == null || !existingProcessIds.Contains(x.Id));
                if (process != null) return process;
                await Task.Delay(250, cancellationToken);
            }

            return null;
        }

        public void TrackExit(Guid requestId, Process process, InstanceManager instanceManager)
        {
            if (process == null || instanceManager == null) return;

            instanceManager.Transition(requestId, LaunchState.Running, process.Id);
            try
            {
                process.EnableRaisingEvents = true;
                process.Exited += (sender, args) =>
                {
                    instanceManager.Transition(requestId, LaunchState.Exited, process.Id);
                    process.Dispose();
                };

                if (process.HasExited)
                    instanceManager.Transition(requestId, LaunchState.Exited, process.Id);
            }
            catch (InvalidOperationException)
            {
                instanceManager.Transition(requestId, LaunchState.Exited, process.Id);
            }
        }
    }
}
