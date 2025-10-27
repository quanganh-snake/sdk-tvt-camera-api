using Microsoft.AspNetCore.Mvc;
using TvtSdkService.Models;
using TvtSdkService.Services;

namespace TvtSdkService.Controllers;

[ApiController]
[Route("sdk")]
public class SdkController : ControllerBase
{
    private readonly SdkSessionManager _sdk;
    public SdkController(SdkSessionManager sdk) => _sdk = sdk;

    /// <summary>
    /// Khởi tạo init project
    /// </summary>
    /// <returns></returns>
    [HttpPost("init")]
    public IActionResult Init()
    {
        var ok = _sdk.Init();
        return Ok(new { ok });
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest req)
    {
        var res = _sdk.Login(req);
        return Ok(res);
    }

    [HttpPost("logout")]
    public IActionResult Logout([FromBody] LogoutRequest req)
    {
        var ok = _sdk.Logout(req.UserId);
        return Ok(new { ok });
    }

    [HttpGet("channels")]
    public IActionResult Channels([FromQuery] int userId)
    {
        var list = _sdk.GetChannels(userId);
        return Ok(list);
    }

    [HttpPost("live/start")]
    public IActionResult StartLive([FromBody] StartLiveRequest req)
    {
        var res = _sdk.StartLive(req);
        return Ok(res);
    }

    [HttpPost("live/stop")]
    public IActionResult StopLive([FromBody] StopLiveRequest req)
    {
        var ok = _sdk.StopLiveAsync(req.LiveHandle);
        return Ok(new { ok });
    }

    [HttpGet("live/frame")]
    public IActionResult GetLatestFrame([FromQuery] long liveHandle)
    {
        var (ok, frame, mime) = _sdk.TryGetLatestFrame(liveHandle);
        if (!ok) return NotFound();
        return File(frame, mime ?? "application/octet-stream");
    }
}