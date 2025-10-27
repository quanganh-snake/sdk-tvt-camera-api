using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using TvtSdkService.Interfaces;

namespace TvtSdkService.Middlewares
{
    public class DeviceSessionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<DeviceSessionMiddleware> _logger;

        public DeviceSessionMiddleware(RequestDelegate next, ILogger<DeviceSessionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IDeviceSessionStore store, IDeviceContext deviceContext)
        {
            // Đơn giản: đọc userId từ header X-User-Id (hoặc query "userId")
            int userId = 0;
            if (context.Request.Headers.TryGetValue("X-User-Id", out var hdr) && int.TryParse(hdr, out var parsed))
            {
                userId = parsed;
            }
            else if (context.Request.Query.TryGetValue("userId", out var q) && int.TryParse(q, out parsed))
            {
                userId = parsed;
            }

            if (userId > 0 && store.TryGet(userId, out var session))
            {
                deviceContext.Set(session);
            }
            else if (userId > 0)
            {
                _logger.LogDebug("No DeviceSession found for userId={UserId}", userId);
            }

            await _next(context);
        }
    }
}