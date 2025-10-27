using DevSdkByCS;
using System;
using System.Runtime.InteropServices;
using System.Text;
using TvtSdkService.Models;

namespace TvtSdkService.Services
{
    public class SdkFaceGroupService
    {
        private Dictionary<int, NET_SDK_FACE_INFO_GROUP_ITEM> m_groupList = new Dictionary<int, NET_SDK_FACE_INFO_GROUP_ITEM>();

        #region 1. Create Face Info Group
        public bool CreateFaceInfoGroup(int userId, string groupName, NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE property)
        {
            try
            {
                uint lpBytesReturned = 0;
                int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_ADD_FACE_INFO_GROUP;
                NET_SDK_FACE_INFO_GROUP_ADD Group_Add = new NET_SDK_FACE_INFO_GROUP_ADD();
                Group_Add.name = new byte[64];
                byte[] buffer = Encoding.UTF8.GetBytes(groupName.ToString());
                Group_Add.property = (UInt32)NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE.NET_SDK_FACE_INFO_GROUP_PROPERTY_ALLOW;
                int nSizeOfGroupAdd = Marshal.SizeOf(Group_Add);
                IntPtr intPtrGroupAdd = Marshal.AllocHGlobal(nSizeOfGroupAdd);
                Marshal.StructureToPtr(Group_Add, intPtrGroupAdd, true);
                bool bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(userId, dwCommand, intPtrGroupAdd, (UInt32)nSizeOfGroupAdd, IntPtr.Zero, 0, ref lpBytesReturned);
                return bResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Service] - CreateFaceInfoGroup Exception: " + ex.Message);
                return false;
            }
        }
        #endregion

        #region 2. Edit Face Info Group
        public bool EditFaceInfoGroup(int userId, string groupName, NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE property, int groupIndex)
        {
            try
            {
                uint lpBytesReturned = 0;
                int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_SET_FACE_INFO_GROUP;
                NET_SDK_FACE_INFO_GROUP_ITEM Group_Set = new NET_SDK_FACE_INFO_GROUP_ITEM();
                Group_Set = m_groupList[groupIndex + 1];
                Group_Set.name = new byte[64];
                byte[] buffer = Encoding.UTF8.GetBytes(groupName.ToString());
                Array.Copy(buffer, Group_Set.name, buffer.Length);
                int nSizeOfGroupSet = Marshal.SizeOf(Group_Set);
                IntPtr intPtrGroupSet = Marshal.AllocHGlobal(nSizeOfGroupSet);
                Marshal.StructureToPtr(Group_Set, intPtrGroupSet, true);
                bool bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(userId, dwCommand, intPtrGroupSet, (UInt32)nSizeOfGroupSet, IntPtr.Zero, 0, ref lpBytesReturned);
                return bResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Service] - EditFaceInfoGroup Exception: " + ex.Message);
                return false;
            }
        }
        #endregion

        #region 3. Delete Face Info Group
        public bool DeleteFaceInfoGroup(int userId, string groupName, NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE property, int groupIndex)
        {
            try
            {
                NET_SDK_FACE_INFO_GROUP_ITEM temp = m_groupList[groupIndex + 1];
                NET_SDK_FACE_INFO_GROUP_DEL itemToBeDel = new NET_SDK_FACE_INFO_GROUP_DEL();
                itemToBeDel.guid = temp.guid;
                int nSizeOfGroupDel = Marshal.SizeOf(itemToBeDel);
                IntPtr intPtrGroupDel = Marshal.AllocHGlobal(nSizeOfGroupDel);
                Marshal.StructureToPtr(itemToBeDel, intPtrGroupDel, true);
                uint lpBytesReturned = 0;
                int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_DEL_FACE_INFO_GROUP;

                bool bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(userId, dwCommand, intPtrGroupDel, (UInt32)nSizeOfGroupDel, IntPtr.Zero, 0, ref lpBytesReturned);
                return bResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Service] - EditFaceInfoGroup Exception: " + ex.Message);
                return false;
            }
        }
        #endregion

        public string[] ChangeToItems(NET_SDK_FACE_INFO_GROUP_ITEM file, int index)
        {
            string strIndex = index.ToString();
            string id = file.groupId.ToString();
            string strGuid = Encoding.Default.GetString(file.guid);
            string strName = Encoding.UTF8.GetString(file.name);

            string[] tempStrings = { strIndex, id, strGuid, strName };
            return tempStrings;
        }
    }
}
