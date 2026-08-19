using System;

namespace RBX_Alt_Manager.Api
{
    public static class FoundationVersion
    {
        public const string Product = "RobloxBotManager";
        public const string Current = "3.6.1-dev.1";
        public const string Api = "v1";
    }

    public sealed class ApiEnvelope
    {
        public bool Success { get; set; }
        public object Data { get; set; }
        public ApiError Error { get; set; }
    }

    public sealed class ApiError
    {
        public string Code { get; set; }
        public string Message { get; set; }
    }

    public sealed class ApiRouteResult
    {
        public int StatusCode { get; }
        public string Body { get; }

        public ApiRouteResult(int statusCode, string body)
        {
            StatusCode = statusCode;
            Body = body;
        }
    }
}
