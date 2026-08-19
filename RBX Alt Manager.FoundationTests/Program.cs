using RBX_Alt_Manager.Api;
using RBX_Alt_Manager.Models;
using RBX_Alt_Manager.Services;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace RBX_Alt_Manager.FoundationTests
{
    internal static class Program
    {
        private static int assertions;

        private static int Main()
        {
            try
            {
                RunAsync().GetAwaiter().GetResult();
                Console.WriteLine($"Foundation tests passed ({assertions} assertions).");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static async Task RunAsync()
        {
            await ProcessesLaunchesSequentially();
            await RetriesRetryableFailures();
            await CancelsBeforeExecution();
            SerializesOnlyPublicSafeApiData();
            TracksInstanceStateAndProcessId();
            AcceptsLegacySuccessfulLaunchResponses();
            AcceptsProtocolLaunchWithoutProcessHandle();
        }

        private static async Task ProcessesLaunchesSequentially()
        {
            LaunchQueueService queue = new LaunchQueueService();
            InstanceManager instances = new InstanceManager();
            List<long> order = new List<long>();
            int active = 0;
            int maxActive = 0;

            using (LaunchQueueProcessor processor = new LaunchQueueProcessor(queue, instances, async (request, token) =>
            {
                int current = Interlocked.Increment(ref active);
                maxActive = Math.Max(maxActive, current);
                lock (order) order.Add(request.UserId);
                await Task.Delay(20, token);
                Interlocked.Decrement(ref active);
                return new LaunchResult(request.Id, LaunchState.Running, "Running", false, (int)request.UserId);
            }, FastOptions()))
            {
                List<Task<LaunchResult>> tasks = new List<Task<LaunchResult>>();
                for (int i = 1; i <= 3; i++)
                {
                    LaunchRequest request = queue.Enqueue(i, $"user{i}", 100, string.Empty, false, false);
                    instances.Register(request);
                    tasks.Add(processor.EnqueueAsync(request));
                }

                LaunchResult[] results = await Task.WhenAll(tasks);
                Assert(maxActive == 1, "Queue must execute only one launch at a time.");
                Assert(string.Join(",", order) == "1,2,3", "Queue must preserve FIFO order.");
                Assert(Array.TrueForAll(results, x => x.State == LaunchState.Running), "Successful launches must become Running.");
            }
        }

        private static async Task RetriesRetryableFailures()
        {
            LaunchQueueService queue = new LaunchQueueService();
            InstanceManager instances = new InstanceManager();
            int calls = 0;

            using (LaunchQueueProcessor processor = new LaunchQueueProcessor(queue, instances, (request, token) =>
            {
                calls++;
                return Task.FromResult(calls == 1
                    ? new LaunchResult(request.Id, LaunchState.Failed, "Rate limited", true)
                    : new LaunchResult(request.Id, LaunchState.Running, "Running"));
            }, FastOptions()))
            {
                LaunchRequest request = queue.Enqueue(10, "retry-user", 100, string.Empty, false, false);
                instances.Register(request);
                LaunchResult result = await processor.EnqueueAsync(request);
                Assert(result.State == LaunchState.Running, "A later successful retry must complete the launch.");
                Assert(calls == 2 && request.Attempt == 2, "Retryable failures must be attempted again.");
            }
        }

        private static async Task CancelsBeforeExecution()
        {
            LaunchQueueService queue = new LaunchQueueService();
            InstanceManager instances = new InstanceManager();
            bool executed = false;
            using (LaunchQueueProcessor processor = new LaunchQueueProcessor(queue, instances, (request, token) =>
            {
                executed = true;
                return Task.FromResult(new LaunchResult(request.Id, LaunchState.Running, "Running"));
            }, FastOptions()))
            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                cancellation.Cancel();
                LaunchRequest request = queue.Enqueue(20, "cancel-user", 100, string.Empty, false, false);
                instances.Register(request);
                LaunchResult result = await processor.EnqueueAsync(request, cancellation.Token);
                Assert(result.State == LaunchState.Cancelled, "A pre-cancelled launch must become Cancelled.");
                Assert(!executed, "A pre-cancelled launch must not invoke the executor.");
            }
        }

        private static void SerializesOnlyPublicSafeApiData()
        {
            LaunchQueueService queue = new LaunchQueueService();
            InstanceManager instances = new InstanceManager();
            const string privateJobValue = "private-server-value-must-not-leak";
            LaunchRequest request = queue.Enqueue(30, "safe-user", 100, privateJobValue, false, true);
            instances.Register(request);
            LocalApiRouter router = new LocalApiRouter(queue, instances, DateTimeOffset.UtcNow);

            ApiRouteResult result = router.Handle("/api/v1/queue", "GET");
            Assert(result.StatusCode == 200, "Queue API route must return 200.");
            Assert(!result.Body.Contains(privateJobValue), "Private server/job values must not be serialized.");
            Assert(router.Handle("/api/v1/status", "POST").StatusCode == 405, "Foundation API must remain read-only.");
        }

        private static void TracksInstanceStateAndProcessId()
        {
            LaunchQueueService queue = new LaunchQueueService();
            InstanceManager instances = new InstanceManager();
            LaunchRequest request = queue.Enqueue(40, "process-user", 100, string.Empty, false, false);
            instances.Register(request);
            instances.Transition(request.Id, LaunchState.Running, 4242);
            ManagedInstance instance = System.Linq.Enumerable.Single(instances.Snapshot());
            Assert(instance.State == LaunchState.Running && instance.ProcessId == 4242, "Instance state must retain the associated process ID.");
        }

        private static void AcceptsLegacySuccessfulLaunchResponses()
        {
            Assert(AccountManager.IsSuccessfulLaunchResult("Success"), "The standard legacy success response must be accepted.");
            Assert(AccountManager.IsSuccessfulLaunchResult("  Launch Success\r\n"), "Extended legacy success responses must be accepted.");
            Assert(!AccountManager.IsSuccessfulLaunchResult("ERROR: launch rejected"), "Explicit legacy errors must not be accepted.");
            Assert(AccountManager.IsSuccessfulLaunchOutcome("ERROR: launcher returned an unexpected status", true), "A detected Roblox process must override an inaccurate legacy status.");
        }

        private static void AcceptsProtocolLaunchWithoutProcessHandle()
        {
            Account.WaitForLauncherExit(null);
            Assert(true, "A successful shell protocol launch may return no process handle.");
        }

        private static LaunchQueueOptions FastOptions()
        {
            return new LaunchQueueOptions
            {
                MaxAttempts = 3,
                RetryBaseDelay = TimeSpan.FromMilliseconds(1),
                InterLaunchDelay = TimeSpan.Zero
            };
        }

        private static void Assert(bool condition, string message)
        {
            assertions++;
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
