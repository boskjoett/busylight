# EPOS UI 20 BL USB Busylight

Experimental WebHID controller for VID 0x1395, PID 0x0074.

Open index.html in Chrome or Edge from File Explorer. If WebHID is unavailable, serve the repository with `python -m http.server 8000` and open http://localhost:8000/web/EPOS/. Close EPOS Connect first.

Features: presence presets, RGB, brightness, browser-driven blink/pulse/rainbow, experimental speaker trigger, connection management, and output report logging.

## Protocol

Based on the publicly documented reverse-engineered commands in [EthyMoney/Sennheiser-EPOS-USB-BusyLight-Control](https://github.com/EthyMoney/Sennheiser-EPOS-USB-BusyLight-Control). WebHID sends report ID 1 separately; payload length is obtained from the HID descriptor. The RGB command starts with 0x12, 0x02, followed by two identical RGB triplets and an enable byte. The speaker test uses the documented high-volume setting and trigger. No audio stop command, other volume settings, or native effects are assumed.

Hardware and browser testing are pending. The speaker test may be loud and its duration is not verified. Light off and disconnect do not guarantee that sound stops. No Kuando keep-alive or checksum is used. The existing Kuando and original demo files are unchanged.

All application text and comments use US English.
