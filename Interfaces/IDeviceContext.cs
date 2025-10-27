using TvtSdkService.Models;

namespace TvtSdkService.Interfaces
{
    public interface IDeviceContext
    {
        DeviceSessionDto? Current { get; }
        void Set(DeviceSessionDto session);
        int? CurrentUserId { get; }
    }
}
