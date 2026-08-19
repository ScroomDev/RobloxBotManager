using RBX_Alt_Manager.Models;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace RBX_Alt_Manager.Services
{
    public sealed class LaunchQueueProcessor : IDisposable
    {
        private sealed class QueueItem
        {
            public LaunchRequest Request { get; }
            public CancellationToken CancellationToken { get; }
            public TaskCompletionSource<LaunchResult> Completion { get; }

            public QueueItem(LaunchRequest request, CancellationToken cancellationToken)
            {
                Request = request;
                CancellationToken = cancellationToken;
                Completion = new TaskCompletionSource<LaunchResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }

        private readonly LaunchQueueService queueService;
        private readonly InstanceManager instanceManager;
        private readonly LaunchQueueOptions options;
        private readonly Func<LaunchRequest, CancellationToken, Task<LaunchResult>> executor;
        private readonly ConcurrentQueue<QueueItem> pending = new ConcurrentQueue<QueueItem>();
        private readonly SemaphoreSlim available = new SemaphoreSlim(0);
        private readonly CancellationTokenSource shutdown = new CancellationTokenSource();
        private readonly object cancellationLock = new object();
        private CancellationTokenSource currentCancellation;
        private readonly Task worker;
        private int disposed;

        public LaunchQueueProcessor(
            LaunchQueueService queueService,
            InstanceManager instanceManager,
            Func<LaunchRequest, CancellationToken, Task<LaunchResult>> executor,
            LaunchQueueOptions options = null)
        {
            this.queueService = queueService ?? throw new ArgumentNullException(nameof(queueService));
            this.instanceManager = instanceManager ?? throw new ArgumentNullException(nameof(instanceManager));
            this.executor = executor ?? throw new ArgumentNullException(nameof(executor));
            this.options = options ?? new LaunchQueueOptions();
            worker = Task.Run(ProcessLoopAsync);
        }

        public Task<LaunchResult> EnqueueAsync(LaunchRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (Volatile.Read(ref disposed) != 0) throw new ObjectDisposedException(nameof(LaunchQueueProcessor));

            QueueItem item = new QueueItem(request, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                CompleteCancelled(item);
                return item.Completion.Task;
            }

            pending.Enqueue(item);
            available.Release();
            return item.Completion.Task;
        }

        public void CancelAll()
        {
            lock (cancellationLock)
                currentCancellation?.Cancel();

            while (pending.TryDequeue(out QueueItem item))
                CompleteCancelled(item);
        }

        private async Task ProcessLoopAsync()
        {
            while (!shutdown.IsCancellationRequested)
            {
                try
                {
                    await available.WaitAsync(shutdown.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (!pending.TryDequeue(out QueueItem item)) continue;
                if (item.CancellationToken.IsCancellationRequested)
                {
                    CompleteCancelled(item);
                    continue;
                }

                using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token, item.CancellationToken))
                {
                    lock (cancellationLock) currentCancellation = linked;
                    await ProcessItemAsync(item, linked.Token);
                    lock (cancellationLock)
                        if (ReferenceEquals(currentCancellation, linked)) currentCancellation = null;
                }

                if (options.InterLaunchDelay > TimeSpan.Zero && !shutdown.IsCancellationRequested)
                    try { await Task.Delay(options.InterLaunchDelay, shutdown.Token); } catch (OperationCanceledException) { }
            }
        }

        private async Task ProcessItemAsync(QueueItem item, CancellationToken cancellationToken)
        {
            LaunchResult finalResult = null;

            for (int attempt = 1; attempt <= Math.Max(1, options.MaxAttempts); attempt++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    CompleteCancelled(item);
                    return;
                }

                item.Request.BeginAttempt();
                queueService.Transition(item.Request.Id, LaunchState.Preparing, attempt > 1 ? $"Retry {attempt} of {options.MaxAttempts}" : null);
                instanceManager.Transition(item.Request.Id, LaunchState.Launching);
                queueService.Transition(item.Request.Id, LaunchState.Launching);

                try
                {
                    finalResult = await executor(item.Request, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    CompleteCancelled(item);
                    return;
                }
                catch (Exception exception)
                {
                    finalResult = new LaunchResult(item.Request.Id, LaunchState.Failed, exception.Message, true);
                }

                if (finalResult.State == LaunchState.Running)
                {
                    queueService.Transition(item.Request.Id, LaunchState.Running);
                    instanceManager.Transition(item.Request.Id, LaunchState.Running, finalResult.ProcessId);
                    item.Completion.TrySetResult(finalResult);
                    return;
                }

                if (!finalResult.Retryable || attempt >= options.MaxAttempts) break;

                TimeSpan retryDelay = options.GetRetryDelay(attempt);
                queueService.Transition(item.Request.Id, LaunchState.Preparing, $"Retrying in {retryDelay.TotalSeconds:0.0}s");
                try { await Task.Delay(retryDelay, cancellationToken); }
                catch (OperationCanceledException)
                {
                    CompleteCancelled(item);
                    return;
                }
            }

            string message = string.IsNullOrWhiteSpace(finalResult?.Message) ? "Launch failed" : finalResult.Message;
            queueService.Transition(item.Request.Id, LaunchState.Failed, message);
            instanceManager.Transition(item.Request.Id, LaunchState.Failed);
            item.Completion.TrySetResult(finalResult ?? new LaunchResult(item.Request.Id, LaunchState.Failed, message));
        }

        private void CompleteCancelled(QueueItem item)
        {
            queueService.Transition(item.Request.Id, LaunchState.Cancelled, "Cancelled");
            instanceManager.Transition(item.Request.Id, LaunchState.Cancelled);
            item.Completion.TrySetResult(new LaunchResult(item.Request.Id, LaunchState.Cancelled, "Cancelled"));
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0) return;
            CancelAll();
            shutdown.Cancel();
        }
    }
}
