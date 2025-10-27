namespace TvtSdkService.Models
{
    public class StreamInfoDto
    {
        public string DeviceId { get; set; } = default!;
        public string RtspUrl { get; set; } = default!;
        public string OutputFolder { get; set; } = default!;
        public string PlaylistPath => Path.Combine(OutputFolder, $"{DeviceId}.m3u8");
    }
}
