# Network module

Network discovery and RTSP/RTP are intentionally delegated to the packaged UxPlay backend. This boundary prevents protocol logic from leaking into UI code and makes backend upgrades independently auditable.
