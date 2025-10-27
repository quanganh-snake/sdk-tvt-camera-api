using DevSdkByCS;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace TvtSdkService.Services
{
    public class SdkFaceGroupService
    {
        private const int GroupMaxNum = 16;
        private readonly Dictionary<int, NET_SDK_FACE_INFO_GROUP_ITEM> m_groupList = new();

        private static void CopyToFixed(byte[] target, byte[] source)
        {
            Array.Clear(target, 0, target.Length);
            Array.Copy(source, 0, target, 0, Math.Min(target.Length, source.Length));
        }

        #region 0. Query Face Info Group (NVR)
        public List<NET_SDK_FACE_INFO_GROUP_ITEM> GetFaceInfoGroupListNvr(int userId)
        {
            var result = new List<NET_SDK_FACE_INFO_GROUP_ITEM>();
            IntPtr intPtrGroupItem = IntPtr.Zero;
            try
            {
                uint lpBytesReturned = 0;
                int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_GET_FACE_INFO_GROUP_LIST;

                var groupItem = new NET_SDK_FACE_INFO_GROUP_ITEM();
                int itemSize = Marshal.SizeOf(groupItem);

                intPtrGroupItem = Marshal.AllocHGlobal(itemSize * GroupMaxNum);
                bool ok = DevSdkHelper.NET_SDK_FaceMatchOperate(
                    userId,
                    dwCommand,
                    IntPtr.Zero,
                    0,
                    intPtrGroupItem,
                    (uint)(itemSize * GroupMaxNum),
                    ref lpBytesReturned
                );

                if (!ok || lpBytesReturned == 0)
                {
                    return result;
                }

                int count = (int)(lpBytesReturned / itemSize);
                m_groupList.Clear();
                for (int i = 0; i < count; i++)
                {
                    var item = Marshal.PtrToStructure<NET_SDK_FACE_INFO_GROUP_ITEM>(IntPtr.Add(intPtrGroupItem, i * itemSize));
                    result.Add(item);
                    m_groupList[i + 1] = item; // 1-based, để tương thích code WinForm cũ
                }

                return result;
            }
            finally
            {
                if (intPtrGroupItem != IntPtr.Zero) Marshal.FreeHGlobal(intPtrGroupItem);
            }
        }
        #endregion

        #region 1. Create Face Info Group
        public bool CreateFaceInfoGroup(int userId, string groupName, NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE property)
        {
            IntPtr intPtrGroupAdd = IntPtr.Zero;
            try
            {
                uint lpBytesReturned = 0;
                int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_ADD_FACE_INFO_GROUP;

                NET_SDK_FACE_INFO_GROUP_ADD groupAdd = new NET_SDK_FACE_INFO_GROUP_ADD
                {
                    name = new byte[64],
                    // Ưu tiên property truyền vào API
                    property = (uint)property
                };

                var nameBytes = Encoding.UTF8.GetBytes(groupName ?? string.Empty);
                CopyToFixed(groupAdd.name, nameBytes);

                int nSizeOfGroupAdd = Marshal.SizeOf(groupAdd);
                intPtrGroupAdd = Marshal.AllocHGlobal(nSizeOfGroupAdd);
                Marshal.StructureToPtr(groupAdd, intPtrGroupAdd, false);

                bool bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(
                    userId,
                    dwCommand,
                    intPtrGroupAdd,
                    (uint)nSizeOfGroupAdd,
                    IntPtr.Zero,
                    0,
                    ref lpBytesReturned
                );

                return bResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Service] - CreateFaceInfoGroup Exception: " + ex.Message);
                return false;
            }
            finally
            {
                if (intPtrGroupAdd != IntPtr.Zero) Marshal.FreeHGlobal(intPtrGroupAdd);
            }
        }
        #endregion

        #region 2. Edit Face Info Group (by groupId)
        public bool EditFaceInfoGroup(int userId, uint groupId, string groupName, NET_SDK_FACE_INFO_GROUP_PROPERTY_TYPE property)
        {
            IntPtr intPtrGroupSet = IntPtr.Zero;
            try
            {
                // Lấy danh sách group hiện tại để tìm đúng item theo groupId
                var list = GetFaceInfoGroupListNvr(userId);
                var found = list.Find(g => g.groupId == groupId);
                if (found.groupId == 0)
                {
                    Console.WriteLine("[Service] - EditFaceInfoGroup: groupId not found");
                    return false;
                }

                // Cập nhật tên (và property nếu struct hỗ trợ)
                found.name ??= new byte[64];
                var nameBytes = Encoding.UTF8.GetBytes(groupName ?? string.Empty);
                CopyToFixed(found.name, nameBytes);
                // Nếu struct có trường property thì có thể set:
                // found.property = (uint)property;

                uint lpBytesReturned = 0;
                int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_SET_FACE_INFO_GROUP;

                int nSizeOfGroupSet = Marshal.SizeOf(found);
                intPtrGroupSet = Marshal.AllocHGlobal(nSizeOfGroupSet);
                Marshal.StructureToPtr(found, intPtrGroupSet, false);

                bool bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(
                    userId,
                    dwCommand,
                    intPtrGroupSet,
                    (uint)nSizeOfGroupSet,
                    IntPtr.Zero,
                    0,
                    ref lpBytesReturned
                );

                return bResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Service] - EditFaceInfoGroup Exception: " + ex.Message);
                return false;
            }
            finally
            {
                if (intPtrGroupSet != IntPtr.Zero) Marshal.FreeHGlobal(intPtrGroupSet);
            }
        }
        #endregion

        #region 3. Delete Face Info Group (by groupId)
        public bool DeleteFaceInfoGroup(int userId, uint groupId)
        {
            IntPtr intPtrGroupDel = IntPtr.Zero;
            try
            {
                // Lấy danh sách group hiện tại để tìm đúng item theo groupId
                var list = GetFaceInfoGroupListNvr(userId);
                var found = list.Find(g => g.groupId == groupId);
                if (found.groupId == 0)
                {
                    Console.WriteLine("[Service] - DeleteFaceInfoGroup: groupId not found");
                    return false;
                }

                NET_SDK_FACE_INFO_GROUP_DEL itemToBeDel = new NET_SDK_FACE_INFO_GROUP_DEL
                {
                    guid = found.guid
                };

                int nSizeOfGroupDel = Marshal.SizeOf(itemToBeDel);
                intPtrGroupDel = Marshal.AllocHGlobal(nSizeOfGroupDel);
                Marshal.StructureToPtr(itemToBeDel, intPtrGroupDel, false);

                uint lpBytesReturned = 0;
                int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_DEL_FACE_INFO_GROUP;

                bool bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(
                    userId,
                    dwCommand,
                    intPtrGroupDel,
                    (uint)nSizeOfGroupDel,
                    IntPtr.Zero,
                    0,
                    ref lpBytesReturned
                );

                return bResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Service] - DeleteFaceInfoGroup Exception: " + ex.Message);
                return false;
            }
            finally
            {
                if (intPtrGroupDel != IntPtr.Zero) Marshal.FreeHGlobal(intPtrGroupDel);
            }
        }
        #endregion

        public string[] ChangeToItems(NET_SDK_FACE_INFO_GROUP_ITEM file, int index)
        {
            string strIndex = index.ToString();
            string id = file.groupId.ToString();
            string strGuid = Encoding.Default.GetString(file.guid ?? Array.Empty<byte>()).TrimEnd('\0');
            string strName = Encoding.UTF8.GetString(file.name ?? Array.Empty<byte>()).TrimEnd('\0');

            string[] tempStrings = { strIndex, id, strGuid, strName };
            return tempStrings;
        }
    }
}