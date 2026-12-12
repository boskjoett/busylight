# Kuando Busylight Studio

A standalone WebHID showcase for compatible Kuando USB Busylights.

Open index.html directly from File Explorer in desktop Chrome or Edge.

## Features

- Presence presets, custom RGB colors, brightness, and all off.
- Device-timed blinking with adjustable on/off durations.
- Browser-driven pulse and rainbow effects.
- Nine ringtone choices, volume control, and combined light/sound alerts.
- USB identifiers, output report log, periodic keep-alive, and disconnect handling.

## Implementation

- index.html: responsive showcase and user interface.
- kuando.js: reusable controller, report encoding, checksum, serialized writes, and connection lifecycle.

WebHID passes report ID zero separately from the 64-byte payload. Color reports follow the original demo's step layout, percentage intensity, timing, four trailing 0xFF bytes, and big-endian checksum.
