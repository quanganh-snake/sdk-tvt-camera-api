# TVT Camera SDK Service - API Usage Guide

## Base URL

```
http://localhost:5220
```

## API Workflow

### 1. Login to Camera Device

```http
POST /sdk/login
Content-Type: application/json

{
  "ip": "192.168.1.100",
  "port": 8000,
  "username": "admin",
  "password": "your_password"
}
```

**Response:**

```json
{
  "ok": true,
  "userId": 1,
  "deviceInfo": {
    "deviceID": 12345,
    "devicePort": 8000,
    "deviceType": 3,
    "videoInputNum": 4
  }
}
```

### 2. Get Available Channels

```http
GET /sdk/channels?userId=1
```

**Response:**

```json
[
  {
    "chlNum": "0",
    "ip": "192.168.1.101",
    "name": "Camera 1"
  },
  {
    "chlNum": "1",
    "ip": "192.168.1.102",
    "name": "Camera 2"
  }
]
```

### 3. Start Live Streaming

```http
POST /sdk/live/start
Content-Type: application/json

{
  "userId": 1,
  "channel": 0,
  "streamType": 0
}
```

**Response:**

```json
{
  "ok": true,
  "liveHandle": 123456789,
  "framePullUrl": "/sdk/live/frame?liveHandle=123456789",
  "rtspUrl": "rtsp://admin:password@192.168.1.100:8000/ch00/main",
  "hlsUrl": "http://192.168.1.100:80/hls/ch00/main/stream.m3u8"
}
```

## Using the Streaming URLs

### RTSP URL (Real-Time Streaming Protocol)

The RTSP URL can be used with various media players and streaming applications:

**VLC Media Player:**

```bash
vlc rtsp://admin:password@192.168.1.100:8000/ch00/main
```

**FFmpeg (convert to other formats):**

```bash
ffmpeg -i "rtsp://admin:password@192.168.1.100:8000/ch00/main" -f mp4 output.mp4
```

**Python (with OpenCV):**

```python
import cv2
cap = cv2.VideoCapture("rtsp://admin:password@192.168.1.100:8000/ch00/main")
```

### HLS URL (HTTP Live Streaming)

The HLS URL is ideal for web browsers and mobile devices:

**HTML5 Video Player:**

```html
<video controls>
  <source
    src="http://192.168.1.100:80/hls/ch00/main/stream.m3u8"
    type="application/x-mpegURL"
  />
</video>
```

**With Video.js:**

```html
<video id="my-video" class="video-js" controls>
  <source
    src="http://192.168.1.100:80/hls/ch00/main/stream.m3u8"
    type="application/x-mpegURL"
  />
</video>
<script src="https://vjs.zencdn.net/7.20.3/video.min.js"></script>
<script>
  var player = videojs("my-video");
</script>
```

### Frame Pull URL (Direct Frame Access)

For custom processing, you can pull individual frames:

```http
GET /sdk/live/frame?liveHandle=123456789
```

Returns raw frame data (H.264/H.265) as binary.

### 4. Stop Live Streaming

```http
POST /sdk/live/stop
Content-Type: application/json

{
  "liveHandle": 123456789
}
```

### 5. Logout

```http
POST /sdk/logout
Content-Type: application/json

{
  "userId": 1
}
```

## Stream Types

- **StreamType 0 (Main Stream)**: High quality, higher bandwidth
  - Typical resolution: 1080p, 720p
  - Use for: Recording, detailed monitoring
- **StreamType 1 (Sub Stream)**: Lower quality, reduced bandwidth
  - Typical resolution: D1, CIF
  - Use for: Preview, mobile viewing, multiple camera monitoring

## Important Notes

1. **RTSP URL Format Variations**:

   - Different camera manufacturers may use different RTSP URL formats
   - If the default format doesn't work, try alternative formats (commented in the code)

2. **HLS Support**:

   - Not all cameras support HLS natively
   - You may need to use a media server (like FFmpeg) to convert RTSP to HLS

3. **Port Configuration**:

   - Default RTSP port: Usually 554 or 8000
   - Default HTTP port: Usually 80 or same as device port

4. **Authentication**:
   - URLs include credentials in the format `username:password@host`
   - Use HTTPS/secure connections in production environments

## Troubleshooting

**RTSP not connecting:**

- Verify the camera supports RTSP
- Check firewall settings
- Try alternative RTSP URL formats

**HLS not playing:**

- Ensure the camera has HLS enabled
- Check if HTTP server is running on the camera
- Consider using RTSP-to-HLS transcoding with FFmpeg

**Frame data empty:**

- Ensure stream is started successfully
- Check if channel number is correct
- Verify user has proper permissions
