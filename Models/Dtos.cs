namespace TvtSdkService.Models;

using DevSdkByCS;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

public class SdkResponse
{
    public bool status { get; set; }
    public string message { get; set; } = default!;
    public object? data { get; set; }
}

public class LoginRequest
{
    [Required(ErrorMessage = "Địa chỉ IP đầu ghi là bắt buộc.")]
    [DefaultValue("172.31.126.3")]
    public string Ip { get; set; } = default!;

    [Required(ErrorMessage = "Cổng (PORT) đầu ghi là bắt buộc.")]
    [DefaultValue(6036)]
    public int Port { get; set; } = default!;

    [Required(ErrorMessage = "Username là bắt buộc.")]
    [DefaultValue("admin")]
    public string Username { get; set; } = default!;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [DefaultValue("123456@Abc")] 
    public string Password { get; set; } = default!;
    /// <summary>
    /// NET_SDK_CONNECT_TCP = 0,   // TCP方式登陆, 
    /// NET_SDK_CONNECT_NAT = 1,   // NAT方式登陆, 
    /// NET_SDK_CONNECT_NAT20 = 2, // 
    /// NAT2方式登陆 NET_SDK_CONNECT_END // 结束标识
    /// </summary>
    [DefaultValue(0)]
    public NET_SDK_CONNECT_TYPE? ConnectType { get; set; }
    public string? Serial { get; set; } = string.Empty;
}

public class LoginResponse
{
    public bool Ok { get; set; }
    public int UserId { get; set; }
    public object? DeviceInfo { get; set; }
    public string? Error { get; set; }
}

public class LogoutRequest
{
    public int UserId { get; set; }
}

public class ChannelDto
{
    public string ChlNum { get; set; } = default!;
    public string Ip { get; set; } = default!;
    public string Name { get; set; } = default!;
}

/// <summary>
/// Request to start live streaming from a camera channel
/// </summary>
public class StartLiveRequest
{
    /// <summary>User ID from successful login</summary>
    //public int UserId { get; set; }

    /// <summary>Camera channel number (0-based)</summary>
    public int Channel { get; set; }

    /// <summary>Stream type: 0=Main stream (high quality), 1=Sub stream (lower quality)</summary>
    public int StreamType { get; set; } = 0; // NET_SDK_STREAM_TYPE
}

/// <summary>
/// Response containing multiple URLs for accessing the live stream
/// </summary>
public class StartLiveResponse
{
    public bool Ok { get; set; }
    public long LiveHandle { get; set; }

    /// <summary>Internal frame pull endpoint (for custom processing)</summary>
    public string? FramePullUrl { get; set; }

    /// <summary>RTSP URL for direct streaming (use with VLC, FFmpeg, etc.)</summary>
    public string? RtspUrl { get; set; }

    /// <summary>HLS URL for web/mobile playback (m3u8 playlist)</summary>
    public string? HlsUrl { get; set; }

    public string? Error { get; set; }
}

public class StopLiveRequest
{
    public long LiveHandle { get; set; }
}