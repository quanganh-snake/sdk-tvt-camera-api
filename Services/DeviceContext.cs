using TvtSdkService.Models;
using TvtSdkService.Interfaces;

namespace TvtSdkService.Services
{
    public class DeviceContext : IDeviceContext
    {
        public DeviceSessionDto? Current { get; private set; }
        public int? CurrentUserId => Current?.UserId;

        public void Set(DeviceSessionDto session)
        {
            Current = session;
        }
    }
}