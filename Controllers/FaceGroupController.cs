using DevSdkByCS;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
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

        private const int DefaultPageSize = 10;

        public FaceGroupController(SdkFaceGroupService sdkFaceGroupService, IDeviceContext deviceContext)
        {
            _sdkFaceGroupService = sdkFaceGroupService;
            _deviceContext = deviceContext;
        }

        /// <summary>
        /// Lấy danh sách nhóm/album khuôn mặt
        /// IPC: NET_SDK_GET_FACE_IPC_LIST (album)
        /// NVR: NET_SDK_GET_FACE_INFO_GROUP_LIST (group)
        /// </summary>
        [HttpGet("")]
        public ActionResult<SdkResponse> GetFaceInfoGroups(
            [FromQuery] int userId,
            [FromQuery] int deviceType,
            [FromQuery] int pageNum = 0,
            [FromQuery] int pageSize = DefaultPageSize)
        {
            // Ưu tiên userId từ DeviceContext (đã login), fallback query param
            int effectiveUserId = _deviceContext.CurrentUserId ?? userId;

            IntPtr inBuf = IntPtr.Zero;
            IntPtr outBuf = IntPtr.Zero;
            IntPtr sp = IntPtr.Zero;

            try
            {
                // 0) Kiểm tra hỗ trợ FaceMatch trước (cho cả IPC và NVR)
                uint supportLen = 0;
                sp = Marshal.AllocHGlobal(sizeof(int));
                bool supportOk = DevSdkHelper.NET_SDK_FaceMatchOperate(
                    effectiveUserId,
                    (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_GET_FACE_MATCH_SUPPORT,
                    IntPtr.Zero,
                    0,
                    sp,
                    sizeof(int),
                    ref supportLen
                );
                int iSupport = supportOk ? Marshal.ReadInt32(sp) : 0;
                Marshal.FreeHGlobal(sp);
                sp = IntPtr.Zero;

                if (!supportOk || iSupport != 1)
                {
                    return BadRequest(new SdkResponse
                    {
                        status = false,
                        message = "Thiết bị không hỗ trợ FaceMatch hoặc phiên không hợp lệ",
                        data = new { userId = effectiveUserId, deviceType }
                    });
                }

                if (deviceType == 2) // IPC - lấy danh sách album
                {
                    // 1) Chuẩn bị input
                    var albumInfo = new NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_INFO
                    {
                        iPageNum = pageNum,
                        iPageSize = pageSize,
                        bUseTypeFilter = true,
                        iType = 1
                    };

                    int inSize = Marshal.SizeOf(albumInfo);
                    inBuf = Marshal.AllocHGlobal(inSize);
                    Marshal.StructureToPtr(albumInfo, inBuf, false);

                    // 2) Out buffer
                    int outSize = 1024 * 1024; // 1MB
                    outBuf = Marshal.AllocHGlobal(outSize);

                    uint retLen = 0;
                    int dwCommand = (int)NET_SDK_FACE_MATCH_OPERATE_TYPE.NET_SDK_GET_FACE_IPC_LIST;

                    bool ok = DevSdkHelper.NET_SDK_FaceMatchOperate(
                        effectiveUserId,
                        dwCommand,
                        inBuf,
                        (uint)inSize,
                        outBuf,
                        (uint)outSize,
                        ref retLen
                    );

                    if (!ok)
                    {
                        uint sdkErr = DevSdkHelper.NET_SDK_GetLastError();
                        return StatusCode(StatusCodes.Status502BadGateway, new SdkResponse
                        {
                            status = false,
                            message = $"SDK FaceMatchOperate(GET_FACE_IPC_LIST) failed, error={sdkErr}",
                            data = new { userId = effectiveUserId, deviceType }
                        });
                    }

                    if (retLen == 0)
                    {
                        return Ok(new SdkResponse
                        {
                            status = true,
                            message = "Không có dữ liệu",
                            data = new { total = 0, count = 0, items = Array.Empty<object>() }
                        });
                    }

                    // 3) Parse
                    IntPtr p = outBuf;

                    int totalNum = Marshal.ReadInt32(p);
                    p = IntPtr.Add(p, sizeof(int));

                    int currentPageNum = Marshal.ReadInt32(p);
                    p = IntPtr.Add(p, sizeof(int));

                    var items = new List<object>(Math.Max(0, currentPageNum));

                    for (int i = 0; i < currentPageNum; i++)
                    {
                        var reply = Marshal.PtrToStructure<NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO>(p);
                        p = IntPtr.Add(p, Marshal.SizeOf<NET_SDK_IVE_FACE_MATCH_QUERY_ALBUM_REPLY_INFO>());

                        // Bỏ qua dữ liệu ảnh nếu có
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

                    return Ok(new SdkResponse
                    {
                        status = true,
                        message = "Lấy danh sách album (IPC) thành công",
                        data = new { total = totalNum, count = currentPageNum, items }
                    });
                }
                else if (deviceType == 3) // NVR - lấy danh sách group
                {
                    var groups = _sdkFaceGroupService.GetFaceInfoGroupListNvr(effectiveUserId);
                    var items = new List<object>(groups.Count);

                    for (int i = 0; i < groups.Count; i++)
                    {
                        var g = groups[i];
                        string guidStr = System.Text.Encoding.Default.GetString(g.guid ?? Array.Empty<byte>()).TrimEnd('\0');
                        string nameStr = System.Text.Encoding.UTF8.GetString(g.name ?? Array.Empty<byte>()).TrimEnd('\0');

                        items.Add(new
                        {
                            id = g.groupId,
                            guid = guidStr,
                            name = nameStr
                        });
                    }

                    return Ok(new SdkResponse
                    {
                        status = true,
                        message = "Lấy danh sách nhóm (NVR) thành công",
                        data = new { total = items.Count, count = items.Count, items }
                    });
                }
                else
                {
                    return BadRequest(new SdkResponse
                    {
                        status = false,
                        message = "Thiết bị hiện tại không phải IPC hoặc NVR",
                        data = new { userId = effectiveUserId, deviceType }
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new SdkResponse
                {
                    status = false,
                    message = $"Lỗi khi lấy danh sách nhóm/album khuôn mặt: {ex.Message}",
                    data = null
                });
            }
            finally
            {
                if (sp != IntPtr.Zero) Marshal.FreeHGlobal(sp);
                if (inBuf != IntPtr.Zero) Marshal.FreeHGlobal(inBuf);
                if (outBuf != IntPtr.Zero) Marshal.FreeHGlobal(outBuf);
            }
        }

        /// <summary>
        /// Tạo nhóm khuôn mặt (NVR)
        /// </summary>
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

            int effectiveUserId = _deviceContext.CurrentUserId ?? req.userId;
            bool created = _sdkFaceGroupService.CreateFaceInfoGroup(effectiveUserId, req.groupName, req.property);

            if (created)
            {
                return StatusCode(StatusCodes.Status201Created, new SdkResponse
                {
                    status = true,
                    message = "Tạo nhóm khuôn mặt thành công",
                    data = new { userId = effectiveUserId, req.groupName, req.property }
                });
            }

            uint sdkErr = DevSdkHelper.NET_SDK_GetLastError();
            return BadRequest(new SdkResponse
            {
                status = false,
                message = $"Tạo nhóm khuôn mặt thất bại, error={sdkErr}",
                data = null
            });
        }

        /// <summary>
        /// Cập nhật tên/thuộc tính nhóm khuôn mặt (NVR)
        /// </summary>
        [HttpPut("")]
        public ActionResult<SdkResponse> EditFaceInfoGroup([FromBody] FaceGroupEditDto req)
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

            int effectiveUserId = _deviceContext.CurrentUserId ?? req.userId;
            bool ok = _sdkFaceGroupService.EditFaceInfoGroup(effectiveUserId, req.groupId, req.groupName, req.property);
            if (!ok)
            {
                uint sdkErr = DevSdkHelper.NET_SDK_GetLastError();
                return BadRequest(new SdkResponse
                {
                    status = false,
                    message = $"Cập nhật nhóm khuôn mặt thất bại, error={sdkErr}",
                    data = null
                });
            }

            return Ok(new SdkResponse
            {
                status = true,
                message = "Cập nhật nhóm khuôn mặt thành công",
                data = new { userId = effectiveUserId, req.groupId, req.groupName, req.property }
            });
        }

        /// <summary>
        /// Xóa nhóm khuôn mặt (NVR)
        /// </summary>
        [HttpDelete("")]
        public ActionResult<SdkResponse> DeleteFaceInfoGroup([FromBody] FaceGroupDeleteDto req)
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

            int effectiveUserId = _deviceContext.CurrentUserId ?? req.userId;
            bool ok = _sdkFaceGroupService.DeleteFaceInfoGroup(effectiveUserId, req.groupId);
            if (!ok)
            {
                uint sdkErr = DevSdkHelper.NET_SDK_GetLastError();
                return BadRequest(new SdkResponse
                {
                    status = false,
                    message = $"Xóa nhóm khuôn mặt thất bại, error={sdkErr}",
                    data = null
                });
            }

            return Ok(new SdkResponse
            {
                status = true,
                message = "Xóa nhóm khuôn mặt thành công",
                data = new { userId = effectiveUserId, req.groupId }
            });
        }
    }
}