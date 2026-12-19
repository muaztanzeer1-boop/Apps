# Sideglass 4

Sideglass extends a Windows x64 desktop to a phone or tablet browser over a trusted private Wi-Fi network or USB tethering. No phone app is required. This version was developed with help from ChatGPT.

## Getting started

Exit older versions, keep the existing virtual display driver, and open Sideglass.exe. Choose Extend in Windows, refresh Sideglass, and select the extended desktop. Connect both devices to a trusted private network or use supported USB tethering. Start sharing and scan the new QR code or enter the displayed address and code in the device browser.

See [START-HERE.txt](START-HERE.txt) for detailed setup, controls, display sizing, troubleshooting, and the optional ADB method.

## Controls and limitations

The browser view supports touch and drag, zoom and fit modes. Lossless / Native sends original desktop pixels; Sharp or Light may suit motion. The session is unencrypted: use only a trusted network, keep the QR code private, and stop sharing when finished. There is no audio or mobile keyboard forwarding. This is an unsigned build.

## Source

The Source folder contains C# and XAML desktop code, browser client and test scripts. Source/compile.cmd rebuilds with Windows .NET Framework 4.x. Source/verify.py contains local tests; see START-HERE.txt for dependencies and instructions.
