using RBX_Alt_Manager.Api;
using RBX_Alt_Manager.Models;
using RBX_Alt_Manager.Services;
using System;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RBX_Alt_Manager
{
    public partial class AccountManager
    {
        private readonly LaunchQueueService launchQueueService = new LaunchQueueService();
        private readonly InstanceManager instanceManager = new InstanceManager();
        private readonly DateTimeOffset foundationStartedAtUtc = DateTimeOffset.UtcNow;
        private LocalApiRouter localApiRouter;
        private ToolStripStatusLabel queueStatusLabel;
        private ToolStripStatusLabel instanceStatusLabel;

        internal LaunchQueueService LaunchQueue => launchQueueService;
        internal InstanceManager ManagedInstances => instanceManager;

        private void InitializeFoundation()
        {
            localApiRouter = new LocalApiRouter(launchQueueService, instanceManager, foundationStartedAtUtc);

            StatusStrip statusStrip = new StatusStrip { SizingGrip = false };
            queueStatusLabel = new ToolStripStatusLabel("Queue: 0");
            instanceStatusLabel = new ToolStripStatusLabel("Instances: 0");
            statusStrip.Items.Add(queueStatusLabel);
            statusStrip.Items.Add(new ToolStripStatusLabel { Spring = true });
            statusStrip.Items.Add(instanceStatusLabel);
            Controls.Add(statusStrip);
            statusStrip.BringToFront();

            Text = $"Roblox Account Manager ({FoundationVersion.Current})";
            launchQueueService.StateChanged += FoundationStateChanged;
            instanceManager.InstanceChanged += FoundationInstanceChanged;
        }

        private void FoundationStateChanged(object sender, LaunchStateChangedEventArgs e)
        {
            UpdateFoundationStatus();
        }

        private void FoundationInstanceChanged(object sender, InstanceChangedEventArgs e)
        {
            UpdateFoundationStatus();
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
            instanceManager.Register(request);
            return request;
        }

        private async Task LaunchAccountTrackedAsync(Account account, long placeId, string jobId, bool followUser, bool joinVip)
        {
            LaunchRequest request = RegisterLaunch(account, placeId, jobId, followUser, joinVip);
            await ExecuteTrackedLaunchAsync(request, account, placeId, jobId, followUser, joinVip);
        }

        private async Task<string> ExecuteTrackedLaunchAsync(LaunchRequest request, Account account, long placeId, string jobId, bool followUser, bool joinVip)
        {
            launchQueueService.Transition(request.Id, LaunchState.Preparing);
            instanceManager.Transition(request.Id, LaunchState.Launching);
            launchQueueService.Transition(request.Id, LaunchState.Launching);

            try
            {
                string result = await account.JoinServer(placeId, jobId, followUser, joinVip);
                bool success = string.Equals(result, "Success", StringComparison.OrdinalIgnoreCase);
                LaunchState state = success ? LaunchState.Running : LaunchState.Failed;
                launchQueueService.Transition(request.Id, state, success ? null : "Launch failed");
                instanceManager.Transition(request.Id, state);
                return result;
            }
            catch (Exception exception)
            {
                Program.Logger.Error($"Tracked launch failed: {exception.Message}{exception.StackTrace}");
                launchQueueService.Transition(request.Id, LaunchState.Failed, "Launch failed");
                instanceManager.Transition(request.Id, LaunchState.Failed);
                throw;
            }
        }
    }
}
