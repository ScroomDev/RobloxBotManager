using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using RBX_Alt_Manager.Services;
using System;

namespace RBX_Alt_Manager.Api
{
    /// <summary>
    /// Read-only v1 routes. The host must reject non-loopback callers before invoking this router.
    /// Only public-safe launch and instance models are serialized here.
    /// </summary>
    public sealed class LocalApiRouter
    {
        private readonly LaunchQueueService launchQueue;
        private readonly InstanceManager instanceManager;
        private readonly DateTimeOffset startedAtUtc;
        private readonly JsonSerializerSettings jsonSettings;

        public LocalApiRouter(LaunchQueueService launchQueue, InstanceManager instanceManager, DateTimeOffset startedAtUtc)
        {
            this.launchQueue = launchQueue ?? throw new ArgumentNullException(nameof(launchQueue));
            this.instanceManager = instanceManager ?? throw new ArgumentNullException(nameof(instanceManager));
            this.startedAtUtc = startedAtUtc;
            jsonSettings = new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                NullValueHandling = NullValueHandling.Ignore
            };
            jsonSettings.Converters.Add(new StringEnumConverter());
        }

        public ApiRouteResult Handle(string path, string httpMethod)
        {
            if (!string.Equals(httpMethod, "GET", StringComparison.OrdinalIgnoreCase))
                return Error(405, "method_not_allowed", "The foundation API is read-only.");

            switch ((path ?? string.Empty).TrimEnd('/').ToLowerInvariant())
            {
                case "/api/v1/status":
                    return Ok(new
                    {
                        product = FoundationVersion.Product,
                        version = FoundationVersion.Current,
                        apiVersion = FoundationVersion.Api,
                        startedAtUtc,
                        queueCount = launchQueue.QueuedCount,
                        activeInstanceCount = instanceManager.ActiveCount
                    });
                case "/api/v1/queue":
                    return Ok(launchQueue.Snapshot());
                case "/api/v1/instances":
                    return Ok(instanceManager.Snapshot());
                default:
                    return Error(404, "not_found", "No API route matches this path.");
            }
        }

        private ApiRouteResult Ok(object data)
        {
            return Serialize(200, new ApiEnvelope { Success = true, Data = data });
        }

        private ApiRouteResult Error(int statusCode, string code, string message)
        {
            return Serialize(statusCode, new ApiEnvelope
            {
                Success = false,
                Error = new ApiError { Code = code, Message = message }
            });
        }

        private ApiRouteResult Serialize(int statusCode, ApiEnvelope envelope)
        {
            return new ApiRouteResult(statusCode, JsonConvert.SerializeObject(envelope, jsonSettings));
        }
    }
}
