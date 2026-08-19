using RBX_Alt_Manager.Api;
using RBX_Alt_Manager.Models;
using RBX_Alt_Manager.Services;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RBX_Alt_Manager
{
    public partial class AccountManager
    {
        private readonly LaunchQueueService launchQueueService = new LaunchQueueService();
        private readonly InstanceManager instanceManager = new InstanceManager();
        private readonly ProcessMonitorService processMonitorService = new ProcessMonitorService();
        private readonly ConcurrentDictionary<Guid, Account> launchAccounts = new ConcurrentDictionary<Guid, Account>();
        private readonly DateTimeOffset foundationStartedAtUtc = DateTimeOffset.UtcNow;
        private LaunchQueueProcessor launchQueueProcessor;
        private TimeSpan processReadinessTimeout;
        private LocalApiRouter localApiRouter;
        private ToolStripStatusLabel queueStatusLabel;
        private ToolStripStatusLabel instanceStatusLabel;

        internal LaunchQueueService LaunchQueue => launchQueueService;
        internal InstanceManager ManagedInstances => instanceManager;

        private void InitializeFoundation()
        {
            int maxAttempts = General.Exists("LaunchRetryCount") ? Math.Max(1, General.Get<int>("LaunchRetryCount")) : 3;
            int retrySeconds = General.Exists("LaunchRetryBaseDelaySeconds") ? Math.Max(1, General.Get<int>("LaunchRetryBaseDelaySeconds")) : 2;
            int joinDelay = General.Exists("AccountJoinDelay") ? Math.Max(0, General.Get<int>("AccountJoinDelay")) : 8;
            int readinessSeconds = General.Exists("ProcessReadinessTimeoutSeconds") ? Math.Max(1, General.Get<int>("ProcessReadinessTimeoutSeconds")) : 8;
            processReadinessTimeout = TimeSpan.FromSeconds(readinessSeconds);
            launchQueueProcessor = new LaunchQueueProcessor(
                launchQueueService,
                instanceManager,
                ExecuteQueuedLaunchAsync,
                new LaunchQueueOptions
                {
                    MaxAttempts = maxAttempts,
                    RetryBaseDelay = TimeSpan.FromSeconds(retrySeconds),
                    InterLaunchDelay = General.Get<bool>("AsyncJoin") ? TimeSpan.Zero : TimeSpan.FromSeconds(joinDelay)
                });
            localApiRouter = new LocalApiRouter(launchQueueService, instanceManager, foundationStartedAtUtc);

            StatusStrip statusStrip = new StatusStrip { SizingGrip = false };
            queueStatusLabel = new ToolStripStatusLabel("Queue: 0");
            instanceStatusLabel = new ToolStripStatusLabel("Instances: 0");
            statusStrip.Items.Add(queueStatusLabel);
            statusStrip.Items.Add(new ToolStripStatusLabel { Spring = true });
            statusStrip.Items.Add(instanceStatusLabel);
            Text = $"Roblox Account Manager ({FoundationVersion.Current})";
            launchQueueService.StateChanged += FoundationStateChanged;
            instanceManager.InstanceChanged += FoundationInstanceChanged;
            InitializeModernLayout(statusStrip);
        }

        private void FoundationStateChanged(object sender, LaunchStateChangedEventArgs e)
        {
            if (e.Request.State == LaunchState.Running || e.Request.State == LaunchState.Failed || e.Request.State == LaunchState.Cancelled)
                launchAccounts.TryRemove(e.Request.Id, out _);
            UpdateFoundationStatus();
            RefreshQueueList();
        }

        private void FoundationInstanceChanged(object sender, InstanceChangedEventArgs e)
        {
            UpdateFoundationStatus();
            RefreshQueueList();
        }

        private void UpdateFoundationStatus()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateFoundationStatus));
                return;
            }

            queueStatusLabel.Text = $"Queue: {launchQueueService.QueuedCount}";
            instanceStatusLabel.Text = $"Instances: {instanceManager.ActiveCount}";
        }

        private bool TryHandleFoundationApi(HttpListenerContext context, out string response)
        {
            response = null;
            string path = context.Request.Url.AbsolutePath;
            if (!path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)) return false;

            context.Response.ContentType = "application/json; charset=utf-8";
            if (!context.Request.IsLocal)
            {
                context.Response.StatusCode = 403;
                response = "{\"success\":false,\"error\":{\"code\":\"localhost_only\",\"message\":\"This API only accepts loopback requests.\"}}";
                return true;
            }

            ApiRouteResult result = localApiRouter.Handle(path, context.Request.HttpMethod);
            context.Response.StatusCode = result.StatusCode;
            response = result.Body;
            return true;
        }

        private LaunchRequest RegisterLaunch(Account account, long placeId, string jobId, bool followUser, bool joinVip)
        {
            LaunchRequest request = launchQueueService.Enqueue(account.UserID, account.Username, placeId, jobId, followUser, joinVip);
            launchAccounts[request.Id] = account;
            instanceManager.Register(request);
            return request;
        }

        private Task<LaunchResult> LaunchAccountTrackedAsync(Account account, long placeId, string jobId, bool followUser, bool joinVip, CancellationToken cancellationToken = default)
        {
            LaunchRequest request = RegisterLaunch(account, placeId, jobId, followUser, joinVip);
            return launchQueueProcessor.EnqueueAsync(request, cancellationToken);
        }

        private async Task<LaunchResult> ExecuteQueuedLaunchAsync(LaunchRequest request, CancellationToken cancellationToken)
        {
            if (!launchAccounts.TryGetValue(request.Id, out Account account))
                return new LaunchResult(request.Id, LaunchState.Failed, "Account is no longer available");

            ISet<int> existingProcesses = processMonitorService.CaptureRobloxProcessIds();

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                string result = await account.JoinServer(request.PlaceId, request.JobId, request.FollowUser, request.JoinVip);
                Process process = await processMonitorService.WaitForNewRobloxProcessAsync(existingProcesses, processReadinessTimeout, cancellationToken);
                bool reportedSuccess = IsSuccessfulLaunchResult(result);
                bool success = IsSuccessfulLaunchOutcome(result, process != null);
                if (!success && process == null)
                    return new LaunchResult(request.Id, LaunchState.Failed, FriendlyLaunchFailure(result), IsRetryableLaunchFailure(result));

                if (process != null) processMonitorService.TrackExit(request.Id, process, instanceManager);
                return new LaunchResult(request.Id, LaunchState.Running, reportedSuccess ? "Running" : "Running (process detected)", false, process?.Id);
            }
            catch (Exception exception)
            {
                Program.Logger.Error($"Tracked launch failed: {exception.Message}{exception.StackTrace}");
                if (exception is OperationCanceledException) throw;
                return new LaunchResult(request.Id, LaunchState.Failed, "Roblox launch failed", IsRetryableLaunchFailure(exception.Message));
            }
        }

        private static bool IsRetryableLaunchFailure(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return false;
            string normalized = message.ToLowerInvariant();
            return normalized.Contains("429") || normalized.Contains("rate limit") || normalized.Contains("too many") ||
                   normalized.Contains("temporar") || normalized.Contains("timeout") || normalized.Contains("timed out");
        }

        internal static bool IsSuccessfulLaunchResult(string message)
        {
            return !string.IsNullOrWhiteSpace(message) &&
                   message.IndexOf("Success", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool IsSuccessfulLaunchOutcome(string message, bool processDetected)
        {
            return processDetected || IsSuccessfulLaunchResult(message);
        }

        private static string FriendlyLaunchFailure(string message)
        {
            return IsRetryableLaunchFailure(message) ? "Roblox rate limited the launch" : "Roblox launch was not accepted";
        }
    }
}
