# Description

This repository contains examples of how to interact with USB connected busylights.

<img src="doc/kuando-busylight.jpeg" alt="Kuando Busylight Alpha USB status light" width="300">
<img src="doc/EPOS.jpeg" alt="EPOS 20 BL" width="180">

Busylights are USB HID devices that can light up and blink in different colors to indicate your 
availability to your colleagues. It can also play ringtones.

The `web` folder contains an example of how to control the busylight from a web page.

The `dotnet`folder contains a .NET program that can control the busylight.

The `health-monitor` folder contains a .NET Framework 4.8 application that controls the busylight 
indication based on the value of a Prometheus gauge that is polled periodically.
