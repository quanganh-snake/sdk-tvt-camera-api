using DevSdkByCS;              // from SDK/DevSdkHelper.cs
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Xml;
using TvtSdkService.Interfaces;
using TvtSdkService.Models;   // DTOs

namespace TvtSdkService.Services
{
    public class SdkSessionManager

    {
        private volatile bool _inited = false;
        private readonly IDeviceSessionStore _sessionStore;
        private readonly ConcurrentDictionary<int, NET_SDK_DEVICEINFO> _devices = new();
        private readonly ConcurrentDictionary<long, GCHandle> _liveDelegates = new();

        // Cache khung hình mới nhất theo liveHandle
        private readonly ConcurrentDictionary<long, byte[]> _latestFrames = new();

        // Store device connection info for URL generation
        private readonly ConcurrentDictionary<int, DeviceConnectionInfo> _deviceConnections = new();

        // Store FFmpeg processes for cleanup
        private readonly ConcurrentDictionary<long, Process> _ffmpegProcesses = new();

        // Store cleanup tasks
        private readonly ConcurrentDictionary<long, System.Threading.CancellationTokenSource> _cleanupTokens = new();

        private class DeviceConnectionInfo
        {
            public string Ip { get; set; } = default!;
            public int Port { get; set; }
            public string Username { get; set; } = default!;
            public string Password { get; set; } = default!;
        }

        private int? _currentUserId = null; // Store the current userId for reuse

        public bool Init()
        {
            if (_inited) return true;
            var ok = DevSdkHelper.NET_SDK_Init();
            if (!ok) return false;

            DevSdkHelper.NET_SDK_SetConnectTime();
            DevSdkHelper.NET_SDK_SetReconnect();
            _inited = true;
            return true;
        }

        public void Cleanup()
        {
            // Stop cleanup tasks
            foreach (var cts in _cleanupTokens.Values)
            {
                try { cts.Cancel(); } catch { }
            }
            _cleanupTokens.Clear();

            // Stop FFmpeg processes
            foreach (var proc in _ffmpegProcesses.Values)
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        proc.Kill();
                        proc.WaitForExit(3000);
                    }
                    proc.Dispose();
                }
                catch { }
            }
            _ffmpegProcesses.Clear();

            // Stop live
            foreach (var handle in _liveDelegates.Keys)
            {
                try { DevSdkHelper.NET_SDK_StopLivePlay(handle); } catch { }
            }
            foreach (var gch in _liveDelegates.Values)
            {
                if (gch.IsAllocated) gch.Free();
            }
            _liveDelegates.Clear();
            _latestFrames.Clear();

            // Logout
            foreach (var uid in _devices.Keys)
            {
                try { DevSdkHelper.NET_SDK_Logout(uid); } catch { }
            }
            _devices.Clear();

            try { DevSdkHelper.NET_SDK_Cleanup(); } catch { }
            _inited = false;
        }

        public LoginResponse Login(LoginRequest req)
        {
            if (!_inited) throw new InvalidOperationException("SDK not initialized");

            var info = new NET_SDK_DEVICEINFO();
            var userId = DevSdkHelper.NET_SDK_LoginEx(
                req.Ip,
                (ushort)req.Port,
                req.Username,
                req.Password,
                ref info,
                req.ConnectType ?? NET_SDK_CONNECT_TYPE.NET_SDK_CONNECT_TCP,
                req.Serial ?? string.Empty
            );

            if (userId <= 0)
            {
                return new LoginResponse { Ok = false, UserId = userId, Error = "Login failed" };
            }

            _devices[userId] = info;

            var conn = new LoginRequest
            {
                Ip = req.Ip,
                Port = req.Port,
                Username = req.Username,
                Password = req.Password,
                Serial = req.Serial,
                ConnectType = req.ConnectType ?? NET_SDK_CONNECT_TYPE.NET_SDK_CONNECT_TCP
            };

            // Store connection info for later URL generation
            _deviceConnections[userId] = new DeviceConnectionInfo
            {
                Ip = req.Ip,
                Port = req.Port,
                Username = req.Username,
                Password = req.Password
            };

            // Set the current userId for reuse in other methods
            _currentUserId = userId;

            // Lưu session vào store để các request sau dùng
            //_sessionStore.AddOrUpdate(new DeviceSessionDto
            //{
            //    UserId = userId,
            //    DeviceInfo = info,
            //    Connection = conn
            //});

            return new LoginResponse
            {
                Ok = true,
                UserId = userId,
                DeviceInfo = new { info.deviceID, info.devicePort, info.deviceType, info.videoInputNum }
            };
        }

        // Update other methods to use _currentUserId if userId is not provided
        public bool Logout(int? userId = null)
        {
            userId ??= _currentUserId;
            if (userId == null) throw new InvalidOperationException("No userId available for logout");

            var ok = DevSdkHelper.NET_SDK_Logout(userId.Value);
            _devices.TryRemove(userId.Value, out _);
            _deviceConnections.TryRemove(userId.Value, out _);

            if (_currentUserId == userId) _currentUserId = null; // Clear current userId if it matches

            return ok;
        }

        public List<ChannelDto> GetChannels(int? userId = null)
        {
            userId ??= _currentUserId;
            if (userId == null) throw new InvalidOperationException("No userId available for GetChannels");

            var list = new List<ChannelDto>();
            var url = "queryDevList";
            var reqXml = @"<?xml version='1.0' encoding='utf-8'?>
<request version='1.0' systemType='NVMS-9000' clientType='WEB'>
  <requireField><ip/><chlNum/><name/></requireField>
</request>";
            int bytes = 0;
            var outPtr = Marshal.AllocHGlobal(1024 * 1024);
            try
            {
                var ok = DevSdkHelper.NET_SDK_TransparentConfig(userId.Value, reqXml, url, outPtr, 1024 * 1024, ref bytes);
                if (!ok || bytes <= 0) return list;

                var buf = new byte[bytes];
                Marshal.Copy(outPtr, buf, 0, bytes);
                var xml = DevSdkHelper.ByteToStr(buf);

                var xd = new XmlDocument();
                xd.LoadXml(xml);
                var items = xd.GetElementsByTagName("item");
                foreach (XmlNode item in items)
                {
                    string chlNum = "", ip = "", name = "";
                    foreach (XmlNode n in item.ChildNodes)
                    {
                        if (n.Name == "chlNum") chlNum = n.InnerText;
                        else if (n.Name == "ip") ip = n.InnerText;
                        else if (n.Name == "name") name = n.InnerText;
                    }
                    list.Add(new ChannelDto { ChlNum = chlNum, Ip = ip, Name = name });
                }
                return list;
            }
            finally
            {
                Marshal.FreeHGlobal(outPtr);
            }
        }

        public StartLiveResponse StartLive(StartLiveRequest req)
        {
            var client = new NET_SDK_CLIENTINFO
            {
                lChannel = req.Channel,
                streamType = req.StreamType,
                hPlayWnd = IntPtr.Zero, // headless
                bNoDecode = 1
            };

            LIVE_DATA_CALLBACK cb = (liveHandle, finfo, pBuffer, pUser) =>
            {
                try
                {
                    if (finfo.length > 0 && pBuffer != IntPtr.Zero)
                    {
                        int len = checked((int)finfo.length);
                        var data = new byte[len];
                        Marshal.Copy(pBuffer, data, 0, len);
                        _latestFrames[(long)liveHandle] = data;
                    }
                }
                catch
                {
                    // swallow to protect native call
                }
            };

            var handle = DevSdkHelper.NET_SDK_LivePlay((int)_currentUserId, ref client, cb, IntPtr.Zero);
            if (handle <= 0)
            {
                return new StartLiveResponse { Ok = false, Error = "LivePlay failed" };
            }

            var gch = GCHandle.Alloc(cb);
            _liveDelegates[(long)handle] = gch;

            string? rtspUrl = null;
            string? hlsUrl = null;

            if (_deviceConnections.TryGetValue((int)_currentUserId, out var connInfo))
            {
                var streamName = req.StreamType == 0 ? "main" : "substream";
                rtspUrl = $"rtsp://{connInfo.Username}:{connInfo.Password}@{connInfo.Ip}/chID={req.Channel}&streamType={streamName}&linkType=tcp";

                try
                {
                    // Generate MD5 hash of the camera's IP
                    string cameraHash;
                    using (var md5 = MD5.Create())
                    {
                        var hashBytes = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(connInfo.Ip));
                        cameraHash = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
                    }

                    // Create folder structure in the project directory
                    var projectDirectory = AppDomain.CurrentDomain.BaseDirectory;
                    var baseFolder = Path.Combine(projectDirectory, "camera-stream");
                    var cameraFolder = Path.Combine(baseFolder, cameraHash);

                    // Ensure the directory exists with full permissions
                    if (!Directory.Exists(cameraFolder))
                    {
                        Directory.CreateDirectory(cameraFolder);
                        Console.WriteLine($"Created directory: {cameraFolder}");
                    }
                    else
                    {
                        Console.WriteLine($"Directory already exists: {cameraFolder}");

                        // Clean up old HLS files to avoid conflicts
                        try
                        {
                            var oldFiles = Directory.GetFiles(cameraFolder, "stream*.ts");
                            foreach (var file in oldFiles)
                            {
                                try { File.Delete(file); } catch { }
                            }
                            var m3u8File = Path.Combine(cameraFolder, "stream.m3u8");
                            if (File.Exists(m3u8File))
                            {
                                try { File.Delete(m3u8File); }
                                catch { }
                                finally
                                {
                                    Console.WriteLine($"Deleted old file: {m3u8File}");
                                    // Create new empty m3u8 file to avoid FFmpeg issues
                                    File.WriteAllText(m3u8File, "#EXTM3U");
                                }
                            }
                            Console.WriteLine($"Cleaned up {oldFiles.Length} old segment files");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Warning: Could not clean old files: {ex.Message}");
                        }
                    }

                    // Path for HLS output (use absolute path)
                    var hlsOutputPath = Path.Combine(cameraFolder, "stream.m3u8");
                    var segmentPath = Path.Combine(cameraFolder, "stream%d.ts");

                    // Start FFmpeg process to convert RTSP to HLS
                    // Updated flags:
                    // - Remove delete_segments (causes issues on Windows)
                    // - Add independent_segments for better compatibility
                    // - Use hls_segment_type=mpegts explicitly
                    // - Add hls_allow_cache=0 to prevent caching issues
                    var ffmpegArgs =
                        $"-rtsp_transport tcp " +
                        $"-fflags +genpts+discardcorrupt -use_wallclock_as_timestamps 1 -avoid_negative_ts make_zero " +
                        $"-i \"{rtspUrl}\" " +
                        $"-c:v copy -tag:v hvc1 -c:a aac -b:a 64k -ar 8000 -ac 1 " +
                        $"-f hls -hls_time 2 -hls_list_size 5 " +
                        $"-hls_flags independent_segments " +
                        $"-hls_segment_type mpegts -hls_allow_cache 0 " +
                        $"-start_number 0 " +
                        $"-hls_segment_filename \"{segmentPath}\" " +
                        $"\"{hlsOutputPath}\"";

                    Console.WriteLine($"Starting FFmpeg with args: {ffmpegArgs}");

                    var ffmpegProcess = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "ffmpeg",
                            Arguments = ffmpegArgs,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            RedirectStandardInput = true,  // thêm dòng này
                            CreateNoWindow = true
                        }
                    };


                    // Log FFmpeg output
                    ffmpegProcess.OutputDataReceived += (sender, args) =>
                    {
                        if (!string.IsNullOrEmpty(args.Data))
                        {
                            Console.WriteLine($"FFmpeg Output: {args.Data}");
                        }
                    };

                    ffmpegProcess.ErrorDataReceived += (sender, args) =>
                    {
                        if (!string.IsNullOrEmpty(args.Data))
                        {
                            Console.WriteLine($"FFmpeg Error: {args.Data}");
                        }
                    };

                    ffmpegProcess.Start();
                    ffmpegProcess.BeginOutputReadLine();
                    ffmpegProcess.BeginErrorReadLine();

                    // Store the process for cleanup
                    _ffmpegProcesses[(long)handle] = ffmpegProcess;

                    // Start background task to cleanup old segment files
                    var cts = new System.Threading.CancellationTokenSource();
                    _cleanupTokens[(long)handle] = cts;

                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            while (!cts.Token.IsCancellationRequested)
                            {
                                await Task.Delay(5000, cts.Token); // Check every 5 seconds

                                try
                                {
                                    var allSegments = Directory.GetFiles(cameraFolder, "stream*.ts")
                                        .Select(f => new FileInfo(f))
                                        .OrderBy(f => f.CreationTime)
                                        .ToList();

                                    // Keep only the latest 10 segments (hls_list_size is 5, so keep double for safety)
                                    if (allSegments.Count > 10)
                                    {
                                        var toDelete = allSegments.Take(allSegments.Count - 10).ToList();
                                        foreach (var file in toDelete)
                                        {
                                            try
                                            {
                                                file.Delete();
                                                Console.WriteLine($"Cleaned up old segment: {file.Name}");
                                            }
                                            catch (Exception ex)
                                            {
                                                Console.WriteLine($"Could not delete {file.Name}: {ex.Message}");
                                            }
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Cleanup task error: {ex.Message}");
                                }
                            }
                        }
                        catch (TaskCanceledException)
                        {
                            Console.WriteLine($"Cleanup task cancelled for liveHandle {handle}");
                        }
                    }, cts.Token);

                    // Generate full HLS URL
                    //var baseUrl = "https://localhost:7083"; // Replace with your server's base URL
                    var baseUrl = "http://localhost:5220"; // Replace with your server's base URL
                    hlsUrl = $"{baseUrl}/camera-stream/{cameraHash}/stream.m3u8";

                    Console.WriteLine($"HLS URL: {hlsUrl}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error starting FFmpeg: {ex.Message}");
                    Console.WriteLine($"Stack trace: {ex.StackTrace}");
                }
            }

            return new StartLiveResponse
            {
                Ok = true,
                LiveHandle = (long)handle,
                FramePullUrl = $"/sdk/live/frame?liveHandle={(long)handle}",
                RtspUrl = rtspUrl,
                HlsUrl = hlsUrl
            };
        }

        public async Task<bool> StopLiveAsync(long liveHandle)
        {
            // Stop cleanup task
            if (_cleanupTokens.TryRemove(liveHandle, out var cts))
            {
                try
                {
                    cts.Cancel();
                    cts.Dispose();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error stopping cleanup task: {ex.Message}");
                }
            }

            // Stop FFmpeg process if exists
            if (_ffmpegProcesses.TryRemove(liveHandle, out var proc))
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        Console.WriteLine($"Gracefully stopping FFmpeg for liveHandle {liveHandle}");
                        try
                        {
                            await proc.StandardInput.WriteLineAsync("q"); // gửi tín hiệu dừng
                            await Task.Delay(1000);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Failed to send 'q': {ex.Message}");
                        }

                        if (!proc.WaitForExit(2000))
                        {
                            Console.WriteLine($"FFmpeg didn't exit, killing...");
                            proc.Kill();
                            proc.WaitForExit(2000);
                        }
                    }
                }
                finally
                {
                    proc.Dispose();
                }
            }


            var ok = DevSdkHelper.NET_SDK_StopLivePlay(liveHandle);
            if (_liveDelegates.TryRemove(liveHandle, out var gch) && gch.IsAllocated) gch.Free();
            _latestFrames.TryRemove(liveHandle, out _);
            return ok;
        }

        public (bool ok, byte[] frame, string? mime) TryGetLatestFrame(long liveHandle)
        {
            if (_latestFrames.TryGetValue(liveHandle, out var data))
            {
                return (true, data, "application/octet-stream");
            }
            return (false, Array.Empty<byte>(), null);
        }
    }
}
