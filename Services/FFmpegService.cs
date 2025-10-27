using System.Diagnostics;
using TvtSdkService.Models;   // DTOs

namespace TvtSdkService.Services
{
    public class FFmpegService
    {
        private Process? _ffmpegProcess;
        private readonly object _lock = new();

        public bool IsRunning => _ffmpegProcess != null && !_ffmpegProcess.HasExited;

        public void Start(StreamInfoDto info)
        {
            lock (_lock)
            {
                Stop(); // đảm bảo dừng stream cũ trước khi start mới

                if (!Directory.Exists(info.OutputFolder))
                    Directory.CreateDirectory(info.OutputFolder);

                // Xoá file HLS cũ nếu tồn tại
                foreach (var file in Directory.GetFiles(info.OutputFolder, $"{info.DeviceId}*"))
                {
                    File.Delete(file);
                }

                var args =
                    $"-rtsp_transport tcp -i \"{info.RtspUrl}\" " +
                    "-c:v copy -c:a aac -ar 44100 -ac 2 " +
                    "-f hls -hls_time 2 -hls_list_size 5 -hls_flags delete_segments " +
                    $"\"{info.PlaylistPath}\"";

                _ffmpegProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = args,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    },
                    EnableRaisingEvents = true
                };

                _ffmpegProcess.Exited += (_, __) =>
                {
                    Console.WriteLine($"[FFmpeg] Stream for {info.DeviceId} stopped.");
                };

                _ffmpegProcess.Start();
                Console.WriteLine($"[FFmpeg] Started streaming {info.RtspUrl} → {info.PlaylistPath}");
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                if (_ffmpegProcess == null) return;

                try
                {
                    if (!_ffmpegProcess.HasExited)
                    {
                        _ffmpegProcess.Kill(true);
                        _ffmpegProcess.WaitForExit(2000);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FFmpeg] Stop error: {ex.Message}");
                }
                finally
                {
                    _ffmpegProcess?.Dispose();
                    _ffmpegProcess = null;
                }
            }
        }
    }
}
