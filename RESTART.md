# Cách Restart TvtSdkService

## Vấn đề
Service đang chạy nên không thể build lại. Cần stop service trước, rồi build và chạy lại.

## Các bước thực hiện

### Cách 1: Dùng Task Manager (Windows)
1. Mở Task Manager (Ctrl + Shift + Esc)
2. Tìm process "TvtSdkService" hoặc "dotnet"
3. Click chuột phải và chọn "End Task"
4. Sau đó chạy lại:
```bash
cd TvtSdkService
dotnet run
```

### Cách 2: Dùng Terminal
1. Tìm process ID:
```bash
tasklist | findstr TvtSdkService
```

2. Kill process (thay 34708 bằng PID thực tế):
```bash
taskkill /F /PID 34708
```

3. Build và chạy lại:
```bash
cd TvtSdkService
dotnet build
dotnet run
```

### Cách 3: Dùng dotnet watch (Khuyến nghị cho development)
Thay vì `dotnet run`, sử dụng `dotnet watch` để tự động reload khi có thay đổi:
```bash
cd TvtSdkService
dotnet watch run
```

## Sau khi restart

Service sẽ chạy tại:
- HTTPS: https://localhost:7083
- HTTP: http://localhost:5220

Static files (HLS) có thể truy cập tại:
- https://localhost:7083/camera-stream/[camera-hash]/stream.m3u8
- http://localhost:5220/camera-stream/[camera-hash]/stream.m3u8

## Kiểm tra service đã chạy chưa

Mở trình duyệt và truy cập:
- https://localhost:7083/swagger - Xem API documentation
- https://localhost:7083/camera-stream/ - Nên báo 404 hoặc hiển thị empty directory

## Note về HTTPS
Nếu gặp lỗi certificate khi dùng HTTPS:
```bash
dotnet dev-certs https --trust
```
