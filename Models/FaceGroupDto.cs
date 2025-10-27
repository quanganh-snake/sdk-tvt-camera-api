using DevSdkByCS;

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

    #region 2. Edit Face Info Group
    public class FaceGroupEditDto
    {
        public int userId { get; set; }
        public uint groupId { get; set; }
        public string groupName { get; set; } = default!;
        public NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE property { get; set; }
    }
    #endregion

    #region 3. Delete Face Info Group
    public class FaceGroupDeleteDto
    {
        public int userId { get; set; }
        public uint groupId { get; set; }
    }
    #endregion
}