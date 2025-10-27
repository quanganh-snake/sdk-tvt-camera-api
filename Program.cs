using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using System.IO;
using TvtSdkService.Interfaces;
using TvtSdkService.Middlewares;
using TvtSdkService.Services;

var builder = WebApplication.CreateBuilder(args);
// Controllers & Swagger 
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// CORS (tuỳ chọn) 
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
// DI: SdkSessionManager
builder.Services.AddSingleton<SdkSessionManager>();
builder.Services.AddScoped<SdkFaceGroupService>();

// NEW: register session store + device context
builder.Services.AddSingleton<IDeviceSessionStore, InMemoryDeviceSessionStore>();
builder.Services.AddScoped<IDeviceContext, DeviceContext>();

var app = builder.Build();

// Initialize SDK on startup
var sdkManager = app.Services.GetRequiredService<SdkSessionManager>();
if (!sdkManager.Init())
{
    throw new Exception("Failed to initialize TVT SDK");
}
// Register cleanup on shutdown
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStopping.Register(() => { sdkManager.Cleanup(); });
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors(policy =>
{
    policy.AllowAnyOrigin()
          .AllowAnyMethod()
          .AllowAnyHeader();
});

// Configure static files for HLS streaming
var cameraStreamPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "camera-stream");
if (!Directory.Exists(cameraStreamPath))
{
    Directory.CreateDirectory(cameraStreamPath);
    Console.WriteLine($"Created camera-stream directory at: {cameraStreamPath}");
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(cameraStreamPath),
    RequestPath = "/camera-stream",
    ServeUnknownFileTypes = true,
    DefaultContentType = "application/octet-stream",
    OnPrepareResponse = ctx =>
    {
        // Set appropriate headers for HLS streaming
        if (ctx.File.Name.EndsWith(".m3u8"))
        {
            ctx.Context.Response.Headers["Content-Type"] = "application/vnd.apple.mpegurl";
            ctx.Context.Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
        }
        else if (ctx.File.Name.EndsWith(".ts"))
        {
            ctx.Context.Response.Headers["Content-Type"] = "video/MP2T";
            ctx.Context.Response.Headers["Cache-Control"] = "public, max-age=31536000";
        }
        // Enable CORS for HLS files
        ctx.Context.Response.Headers["Access-Control-Allow-Origin"] = "*";
    }
});

Console.WriteLine($"Static files configured. HLS files will be served from: {cameraStreamPath}");
app.UseMiddleware<DeviceSessionMiddleware>();
app.MapControllers();
app.Run();