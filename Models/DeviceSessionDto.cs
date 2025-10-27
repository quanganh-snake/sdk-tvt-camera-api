using DevSdkByCS;

namespace TvtSdkService.Models
{
    public class DeviceSessionDto
    {
        public int UserId { get; set; }
        public NET_SDK_DEVICEINFO DeviceInfo { get; set; }
        public LoginRequest Connection { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastAccessAt { get; set; } = DateTime.UtcNow;

        public void Touch() => LastAccessAt = DateTime.UtcNow;
    }
}
