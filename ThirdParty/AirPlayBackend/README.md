# UxPlay backend

KenoraCast uses the mature open-source **UxPlay** AirPlay receiver as a subprocess. It does not implement the proprietary AirPlay protocol.

1. Obtain a Windows build of UxPlay from its upstream project and review its licence.
2. Place the `uxplay-windows.exe` executable and its complete extracted folder contents in `ThirdParty/AirPlayBackend/` beside the app output during packaging.
3. Include all DLLs required by that UxPlay build (Bonjour/mDNS and its FFmpeg/GStreamer dependencies).

The adapter currently passes the advertised receiver name with `-n`. Keep backend upgrades behind this folder boundary and verify iOS discovery, mirroring and audio before release.
