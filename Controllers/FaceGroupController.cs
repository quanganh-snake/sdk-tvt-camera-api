using DevSdkByCS;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Runtime.InteropServices;
using TvtSdkService.Interfaces;
using TvtSdkService.Models;
using TvtSdkService.Services;

namespace TvtSdkService.Controllers
{
    [ApiController]
    [Route("sdk/face-group")]
    public class FaceGroupController : ControllerBase
    {
        private readonly SdkFaceGroupService _sdkFaceGroupService;
        private readonly IDeviceContext _deviceContext;

        private NET_SDK_DEVICEINFO oNET_SDK_DEVICEINFO;
        private Dictionary<int, NET_SDK_FACE_INFO_GROUP_ITEM> m_groupList = new Dictionary<int, NET_SDK_FACE_INFO_GROUP_ITEM>();
        private Dictionary<int, NET_SDK_FACE_INFO_LIST_ITEM> m_faceInfoList = new Dictionary<int, NET_SDK_FACE_INFO_LIST_ITEM>();
        private Dictionary<int, NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO> m_ipcFaceInfoList = new Dictionary<int, NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO>();
        private Dictionary<int, NET_SDK_FACE_IMG_INFO_CH> m_chSnapFaceList = new Dictionary<int, NET_SDK_FACE_IMG_INFO_CH>();
        private Dictionary<int, NET_SDK_SEARCH_IMAGE_ITEM> m_searchImgList = new Dictionary<int, NET_SDK_SEARCH_IMAGE_ITEM>();
        private Dictionary<int, NET_SDK_FACE_MATCH_ALARM_TRIGGER> m_faceMatchAlarmList = new Dictionary<int, NET_SDK_FACE_MATCH_ALARM_TRIGGER>();
        private Dictionary<int, Searched_IPC_FACE_INFO> m_searchedIpcFaceList = new Dictionary<int, Searched_IPC_FACE_INFO>();
        public const int groupMaxNum = 16;
        private UInt32 similarity;
        private UInt32 faceFeatureGroupsNum;
        private UInt32[] enableCH;


        public FaceGroupController(SdkFaceGroupService sdkFaceGroupService, IDeviceContext deviceContext)
        {
            _sdkFaceGroupService = sdkFaceGroupService;
            _deviceContext = deviceContext;
        }

        /// <summary>
        /// Lấy danh sách nhóm khuôn mặt của
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        [HttpGet("")]
        public ActionResult<SdkResponse> GetFaceInfoGroups([FromQuery] int userId, int deviceType)
        {
            var effectiveUserId = _deviceContext.CurrentUserId;
            Console.WriteLine($"Effective UserId from DeviceContext: {effectiveUserId}");
            Console.WriteLine($"DeviceContext: {_deviceContext.Current}");

            IntPtr inBuf = IntPtr.Zero;
            IntPtr outBuf = IntPtr.Zero;
            // Chuẩn bị input
            var albumInfo = new NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_INFO
            {
                iPageNum = 0,        // TODO: Có thể đưa vào query string nếu cần phân trang
                iPageSize = 10,      // TODO: Có thể đưa vào query string nếu cần phân trang
                bUseTypeFilter = true,
                iType = 1            // 1: nhóm? (giữ nguyên theo code gốc)
            };

            int inSize = Marshal.SizeOf(albumInfo);
            inBuf = Marshal.AllocHGlobal(inSize);
            Marshal.StructureToPtr(albumInfo, inBuf, false);

            // Chuẩn bị output buffer
            int outSize = 1024 * 1024; // 1MB
            outBuf = Marshal.AllocHGlobal(outSize);

            try
            {
                if (deviceType == 2) // Camera IPC
                {
                        uint retLen = 0;
                        int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_GET_FACE_IPC_LIST;

                        bool ok = DevSdkHelper.NET_SDK_FaceMatchOperate(
                            userId,
                            dwCommand,
                            inBuf,
                            (uint)inSize,
                            outBuf,
                            (uint)outSize,
                            ref retLen
                        );

                        if (!ok)
                        {
                            return StatusCode(StatusCodes.Status502BadGateway, new SdkResponse
                            {
                                status = false,
                                message = "Gọi SDK thất bại khi lấy danh sách nhóm khuôn mặt",
                                data = null
                            });
                        }

                        if (retLen == 0)
                        {
                            return Ok(new SdkResponse
                            {
                                status = true,
                                message = "Không có dữ liệu nhóm khuôn mặt",
                                data = new
                                {
                                    total = 0,
                                    count = 0,
                                    items = Array.Empty<object>()
                                }
                            });
                        }

                        // Parse dữ liệu trả về
                        IntPtr p = outBuf;

                        int totalNum = Marshal.ReadInt32(p);                 // Tổng số lượng
                        p = IntPtr.Add(p, sizeof(int));

                        int currentPageNum = Marshal.ReadInt32(p);           // Số lượng trên trang hiện tại
                        p = IntPtr.Add(p, sizeof(int));

                        var items = new List<object>(Math.Max(0, currentPageNum));

                        for (int i = 0; i < currentPageNum; i++)
                        {
                            var reply = Marshal.PtrToStructure<NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO>(p);
                            p = IntPtr.Add(p, Marshal.SizeOf<NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO>());

                            // Bỏ qua bytes ảnh (nếu có)
                            if (reply.stBaseInfo.iPicSize > 0)
                            {
                                p = IntPtr.Add(p, reply.stBaseInfo.iPicSize);
                            }

                            string name = DevSdkHelper.ByteToStr(reply.stBaseInfo.szName);

                            items.Add(new
                            {
                                key = reply.iKey,
                                name
                            });
                        }

                        var groups = new
                        {
                            total = totalNum,
                            count = currentPageNum,
                            items
                        };

                        return Ok(new SdkResponse
                        {
                            status = true,
                            message = "Lấy danh sách nhóm khuôn mặt thành công",
                            data = groups
                        });


            }
                else if (deviceType == 3) // Camera NVR
                {
                    uint lpBytesReturned = 0;
                    IntPtr sp = Marshal.AllocHGlobal(sizeof(int));
                    int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_GET_FACE_INFO_GROUP_LIST;
                    bool bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(userId, 1, IntPtr.Zero, 0, sp, sizeof(int), ref lpBytesReturned);
                    int iSupport = (int)Marshal.PtrToStructure(sp, typeof(int));

                    if (iSupport != 1)
                    {
                        return BadRequest(new SdkResponse
                        {
                            status = false,
                            message = "Thiết bị hiện tại không phải NVR, không hỗ trợ API này",
                            data = null
                        });
                    }

                    Marshal.FreeHGlobal(sp);

                    NET_SDK_FACE_INFO_GROUP_ITEM[] g_Group_Item = new NET_SDK_FACE_INFO_GROUP_ITEM[groupMaxNum];
                    int g_GroupNum = 0;
                    lpBytesReturned = 0;
                    NET_SDK_FACE_INFO_GROUP_ITEM Group_Item = new NET_SDK_FACE_INFO_GROUP_ITEM();
                    int nSizeOfGroupItem = Marshal.SizeOf(Group_Item);
                    IntPtr intPtrGroupItem = Marshal.AllocHGlobal(nSizeOfGroupItem * 16);
                    bResult = DevSdkHelper.NET_SDK_FaceMatchOperate(userId, dwCommand, IntPtr.Zero, 0, intPtrGroupItem, (UInt32)nSizeOfGroupItem * 16, ref lpBytesReturned);

                    // Parse dữ liệu trả về
                    IntPtr p = outBuf;

                    int totalNum = Marshal.ReadInt32(p);                 // Tổng số lượng
                    p = IntPtr.Add(p, sizeof(int));

                    int currentPageNum = Marshal.ReadInt32(p);           // Số lượng trên trang hiện tại
                    p = IntPtr.Add(p, sizeof(int));
                    var items = new List<object>(Math.Max(0, currentPageNum));

                    if (bResult)
                    {
                        for (int i = 0; i < lpBytesReturned / nSizeOfGroupItem; ++i, ++g_GroupNum)
                        {
                            g_Group_Item[i] = (NET_SDK_FACE_INFO_GROUP_ITEM)Marshal.PtrToStructure(intPtrGroupItem + nSizeOfGroupItem * i, typeof(NET_SDK_FACE_INFO_GROUP_ITEM));

                            var reply = Marshal.PtrToStructure<NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO>(p);
                            p = IntPtr.Add(p, Marshal.SizeOf<NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO>());

                            // Bỏ qua bytes ảnh (nếu có)
                            if (reply.stBaseInfo.iPicSize > 0)
                            {
                                p = IntPtr.Add(p, reply.stBaseInfo.iPicSize);
                            }

                            string name = DevSdkHelper.ByteToStr(reply.stBaseInfo.szName);

                            items.Add(new
                            {
                                key = reply.iKey,
                                name,
                                value = _sdkFaceGroupService.ChangeToItems(g_Group_Item[i], i + 1)
                            }); 
                        }
                    }
                    var groups = new
                    {
                        total = totalNum,
                        count = currentPageNum,
                        items
                    };

                    return Ok(new SdkResponse
                    {
                        status = true,
                        message = "Lấy danh sách nhóm khuôn mặt thành công",
                        data = groups
                    });
                }
                else
                {
                    return BadRequest(new SdkResponse
                    {
                        status = false,
                        message = "Thiết bị hiện tại không phải IPC hoặc NVR, không hỗ trợ API này",
                        data = null
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new SdkResponse
                {
                    status = false,
                    message = $"Lỗi khi lấy danh sách nhóm khuôn mặt: {ex.Message}",
                    data = null
                });
            }
            finally
            {
                if (inBuf != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(inBuf);
                }
                if (outBuf != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(outBuf);
                }
            }



        }

        /// <summary>
        /// Thêm mới nhóm khuôn mặt
        /// </summary>
        /// <param name="req"></param>
        /// <returns></returns>
        [HttpPost("")]
        public ActionResult<SdkResponse> CreateFaceInfoGroup([FromBody] FaceGroupAddDto req)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new SdkResponse
                {
                    status = false,
                    message = "Dữ liệu không hợp lệ",
                    data = ModelState
                });
            }

            bool created = _sdkFaceGroupService.CreateFaceInfoGroup(req.userId, req.groupName, req.property);

            if (created)
            {
                // Trả về 201 Created cùng response chuẩn
                return StatusCode(StatusCodes.Status201Created, new SdkResponse
                {
                    status = true,
                    message = "Tạo nhóm khuôn mặt thành công",
                    data = new
                    {
                        userId = req.userId,
                        groupName = req.groupName,
                        property = req.property
                    }
                });
            }

            return BadRequest(new SdkResponse
            {
                status = false,
                message = "Tạo nhóm khuôn mặt thất bại",
                data = null
            });
        }
    }
}