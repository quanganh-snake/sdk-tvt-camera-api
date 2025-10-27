using System.Collections.Concurrent;
using TvtSdkService.Interfaces;
using TvtSdkService.Models;

namespace TvtSdkService.Services
{
    public class InMemoryDeviceSessionStore : IDeviceSessionStore
    {
        private readonly ConcurrentDictionary<int, DeviceSessionDto> _sessions = new();

        public void AddOrUpdate(DeviceSessionDto session)
        {
            _sessions.AddOrUpdate(session.UserId, session, (_, __) => session);
        }

        public bool TryGet(int userId, out DeviceSessionDto session)
        {
            return _sessions.TryGetValue(userId, out session!);
        }

        public bool Remove(int userId)
        {
            return _sessions.TryRemove(userId, out _);
        }

        public IReadOnlyCollection<DeviceSessionDto> GetAll()
        {
            return (IReadOnlyCollection<DeviceSessionDto>)_sessions.Values;
        }
    }
}
