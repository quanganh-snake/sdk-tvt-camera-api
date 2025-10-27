using DevSdkByCS;
using System.Text;

namespace TvtSdkService.Models
{

    #region 1. Create Face Info Group
    public class FaceGroupAddDto
    {
        public int userId { get; set; }
        public string groupName { get; set; } = default!;
        public NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE property { get; set; }
    }
    #endregion
}
