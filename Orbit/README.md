# Orbit 0.3

Orbit is a Windows x64 desktop interface for Android apps. This unsigned portable Electron build was developed with help from ChatGPT and uses an Android runtime and library already present in the Windows profile.

## Getting started

Exit Orbit 0.1, Orbit 0.2 and ApkStart from the Windows notification area; closing a window may leave a tray process running. Extract the entire Windows package and open Orbit.exe. Check for 0.3 beside the blue Orbit logo. Keep the shared Android runtime and library and do not uninstall apps to update Orbit. Unpin stale shortcuts and pin the running copy if desired.

## Controls

With an app focused, place the pointer inside its content and scroll with two fingers. Orbit translates Windows wheel events to vertical and horizontal swipes. Some TV apps require directional keys; choose Native in mouse wheel settings for apps with native scrolling. Game priority can disable the input helper.

The circular arrow beside the pin restarts only the Android app after confirmation. Save first. Rotate restarts Android and may interrupt other apps. Size and edge dragging resize the desktop window. For NetMirrorTV, Orbit starts a fresh activity from a closed window; unsaved work in an old background TV session may be lost.

English is the default Orbit and Android language. A cold Android restart may be needed for a previously saved Chinese session; advanced settings, third-party apps and diagnostics may use their own languages.

## Verification and limitations

The supplied build notes report Android runtime and English verification and NetMirrorTV input through the packaged Android bridge. A live resolution change caused a restoration crash during diagnosis; the final test used the original 1280 x 720 screen. Software graphics may still cause slow frames. The packaged Electron process could not run in the restricted build session. Physical trackpad, taskbar pinning and third-party app combinations remain unverified.

## Source and licensing

Source and Node tests are supplied from resources/app. Orbit is based on ApkStart 0.6.4, with the MIT license in LICENSE. Electron licenses are included in the Windows package.
