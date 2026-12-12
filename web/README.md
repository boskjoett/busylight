# Kuando Busylight Studio

A standalone WebHID showcase for compatible Kuando USB Busylights. The original demo.html and webhid.js are preserved.

## Run locally

Open index.html directly from File Explorer in desktop Chrome or Edge. Classic JavaScript loading avoids the local ES module CORS restriction. WebHID availability depends on browser security policies; if it is unavailable, use localhost instead.

To serve the application locally, from the repository root, run:

```sh
python -m http.server 8000
```

Open http://localhost:8000/web/ in desktop Chrome or Edge. HTTPS hosting also works. Close kuandoHUB and other device controllers, connect the USB light, and click Connect device.

## Features

- Presence presets, custom RGB colors, brightness, and all off.
- Device-timed blinking with adjustable on/off durations.
- Browser-driven pulse and rainbow effects.
- Nine ringtone choices, volume control, and combined light/sound alerts.
- USB identifiers, output report log, periodic keep-alive, and disconnect handling.

Sound requires a compatible speaker-equipped device. Browser-driven effects may slow down in background tabs. Use Disconnect before closing the page.

## Implementation

- index.html: responsive showcase and user interface.
- kuando.js: reusable controller, report encoding, checksum, serialized writes, and connection lifecycle.
- demo.html and webhid.js: unchanged original examples.

WebHID passes report ID zero separately from the 64-byte payload. Color reports follow the original demo's step layout, percentage intensity, timing, four trailing 0xFF bytes, and big-endian checksum. The keep-alive command follows the existing .NET implementation's command byte; its footer follows the web demo convention. Audio values are cross-checked against the public [Python implementation](https://github.com/mccarthyryanc/busylight).

See the [repository protocol reference](../doc/Busylight_API_v_2.2_documentation%20-%20rev_5.pdf) and [manufacturer development resources](https://www.plenom.com/support/development/).

## Validation status

Experimental: physical hardware, browser integration, ringtone behavior, keep-alive framing, and compatibility across device revisions still require validation. This is a feature showcase, not a complete implementation of every low-level API command. The UI reports successful USB writes, not confirmed physical device state. No firmware or persistent configuration is modified.

Use US English for UI text, code comments, identifiers, and documentation.
