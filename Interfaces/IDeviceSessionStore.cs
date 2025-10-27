using System.Collections.Generic;
using TvtSdkService.Models;

namespace TvtSdkService.Interfaces
{
    public interface IDeviceSessionStore
    {
        void AddOrUpdate(DeviceSessionDto session);
        bool TryGet(int userId, out DeviceSessionDto session);
        bool Remove(int userId);
        IReadOnlyCollection<DeviceSessionDto> GetAll();
    }
}
