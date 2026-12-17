# Forward / backward controls fix — 12 October 2026

Main project: `D:\FLH27\FLH27-Unity`, Unity 6000.3.10f1.

The original left-stick handling only implemented upward movement. Desktop input also used a maximum with zero, discarding negative controller values. Both paths now handle backward movement.

- Quest left stick: hold up to move forward; hold down to rewind along the recorded route; release to stop.
- Computer: hold Up Arrow to move forward; hold Down Arrow to rewind; release to stop. The Unity Game view must receive keyboard input.
- Left / right seeking, the existing -2 sec / +2 sec buttons, right-stick view controls, menu, and classroom doorway entry are preserved.
- Backward movement stops at the beginning of the recording and does not wrap. Opening the menu pauses it. New locations require the stick to return to neutral before walking again.

Backward motion uses small, serial backward seeks in the existing full-resolution video. It may look more stepped than ordinary forward playback; it is not free 3D movement. No video was recompressed or replaced.

## Validation

Unity configuration and project integrity checks passed. Software Play Mode tests passed on the real classroom and walkway videos using simulated signed-axis and Up / Down inputs through the shared movement path: forward, backward, release-to-stop, start boundary, direction changes, menu blocking and doorway visibility. Classroom reverse test: approximately 13.196 seconds to 11.345 seconds in two seconds of held backward input.

The first virtual-Gamepad test setup failed with an input-layout error in the Editor. The completed tests used shared-path software simulation instead, without changing input-device layout registrations. Physical Quest controller testing has not been performed. The current Unity preview also displayed active backward movement while the user was testing.

## Quest APK

The source change is saved; the updated APK has NOT been built or installed yet. Existing Door / Sharp APKs do not contain this control change and remain untouched.

When finished testing, stop Unity Play Mode and choose `FLH 2.7 > Build backward controls Quest APK`.

Target: `D:\FLH27\FLH27-Quest3-Backwards.apk`, version 1.0.5 / version code 6. This is a future build target, not a completed file. Use an update installation after the build; do not uninstall the existing Quest app or remove its original video files.

The back-door exit destination and requested panel redesign are still pending confirmation of whether “street” means the existing Floor 2 Walkway or a separate outdoor video.
