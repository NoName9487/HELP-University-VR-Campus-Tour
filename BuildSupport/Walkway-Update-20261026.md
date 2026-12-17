# Walkway replacement — 26 October 2026

Main editable project: `D:\FLH27\FLH27-Unity`, Unity 6000.3.10f1.

## Scope

- Replaced Floor 1 and Floor 2 walkway recordings with the new files from `C:\Users\ASUS\Downloads\fyp video`.
- Added Floor 3, with its walkway only, as confirmed by the owner. No Floor 3 room interiors or room links were invented.
- Kept Floor 4 and the Human Resources link unchanged.
- Kept the original flat menu, navigation, controller mappings, headset-following, room interiors and other tours unchanged.
- No APK was built or installed. The existing Quest app and APK do not include this source update.

## Media

Original forward recordings are exact copies of the supplied files: 3840×1920, HEVC, 120000/1001 fps. Full-resolution posters and matching thumbnails come from the new footage.

Compatible forward recordings are 3840×1920 H.264 at 30 fps. Both source sets have matching, continuously played reverse videos; backward movement does not repeatedly seek the forward recording.

| Walkway | New duration | Forward original SHA-256 |
|---|---:|---|
| Floor 1 | 63.605 s | `95351C0E5A62CC5B6CF65036E212EA79E6F74567C1D5E2A5AF47CBA464408C7B` |
| Floor 2 | 82.649 s | `5E5FFA86C20DCAC5467C7D42678B67F2FE3843710BBB7C9615BC0CB6C91FFDEE` |
| Floor 3 | 70.629 s | `AEF658166E83AA1109FBFF6FBEBDDD12FD1C08F3061DAA92E653C4A0716B7E3F` |

Stable filenames remain `f1-walkway`, `f2-walkway`; Floor 3 uses `f3-walkway`. Native videos are in `SourceFootage`; compatible videos are in `Assets/StreamingAssets`. Existing asset metadata/GUIDs were retained.

## Room approaches in the new recordings

The two recordings pass rooms twice. Each approach has its own timing and panorama direction. Exiting prefers the approach actually used, preserving the exact recorded entry time. Direct menu entry uses the first linked approach as a fallback.

| Floor | Room | First approach | Return approach |
|---|---|---|---|
| 1 | Department of Education Office | 0–2.3 s | 62–end |
| 1 | FSR 1.2 | 24.8–27.8 s | 36.8–39.6 s |
| 1 | FSR 1.1 | 28.5–31.8 s | 32.8–35.8 s |
| 2 | FLH 2.7 / P. Ramlee Lecture Hall | 10.7–14.8 s | 70.8–74.8 s |
| 2 | Corporate Information Centre | 40.5–45.6 s | 45.6–50.2 s |

Inside exit timings for the existing classrooms, Education office and HR office were retained. The Corporate Information Centre's real double exit door is visible throughout its existing interior recording, so its exit button is available from the start through the end.

## Recovery and verification

Previous Floor 1/2 walkway videos and previews were moved out of the active project into `D:\FLH27\Replaced-Walkways-20261026`, with matching relative paths. Small source/configuration backups are in its `Before-Changes` folder. These are recoverable copies, not active Unity assets. Downloads were not deleted or changed.

All staged and promoted assets were checked by SHA-256. Floor 4's catalog and HR doorway configuration were compared with the pre-change copies and are identical. All forward/reverse frame counts were checked. Removed only the 273 generated reverse encoding chunks (5,578,632,852 bytes), after final files had been promoted and verified.

Unity menu: `FLH 2.7 > Test updated walkways and all door links`.

The completed Play Mode run passed native/compatible 4K forward and continuous reverse playback for all three walkways; all 11 entrance approaches in both source modes; room information/button targets; menu blocking; exact entry-position returns; single-frame destination presentation; direct menu entry exits; and Floor 4 regression. Rendered door previews were inspected outside the project. Physical Quest validation remains pending a separately requested build/install.

The separate restored-flat-menu regression also passed with four floor cards: original positions/proportions/background opacity, mouse and simulated VR ray targets, headset follow, page memory, logo/Controls retention, facilities, and classroom navigation. The rendered four-floor page was visually inspected. No production menu styling was changed.

## Historical follow-up: missing CIC panel in the normal walking view (superseded below)

The owner supplied a screenshot showing the CIC sign while no information panel was visible. The live Unity view matched it. The entrance panel was authored 90 degrees to the side of the normal forward view; the previous test explicitly aimed the camera at the panel and therefore did not catch discoverability. The CIC approaches also had a 0.8-second inactive gap during the recorded turn.

That intermediate version chose a visible pose when first triggered (at most 22 degrees to either side and 12 degrees vertically from the current view), then stayed in that initial direction. The owner subsequently rejected this placement because the real door moved elsewhere as the recorded camera turned. It has been replaced by the doorway tracking described below. CIC's adjacent time windows still cover its visible approach and turn continuously, as shown above.

The enhanced full Play Mode regression passed again: all three walkway playback pairs and all 11 room approaches in native/compatible modes, now also requiring the whole entrance panel to be inside the natural forward camera viewport before any test camera aiming. The dedicated CIC checks sampled 40.6–50.1 seconds, including the former gap, verified that the panel does not jump or follow head turns, checked PC graphic-ray selection and controller collision-ray selection, entered the real office, and exited to the remembered position. The rendered normal-view result was inspected. No APK was built or installed.

## Current follow-up: place the information panel on the actual door

Entrance panels now use measured doorway yaw/pitch keyframes in `CampusCatalog.json`, evaluated against `FLHViewer.TimeSeconds`. All 11 existing approaches have tracks, including both passes by the Floor 1/2 rooms and the Floor 4 HR doorway. CIC has denser keys around the recorded turn and matching endpoint bearings across its two adjacent approach records.

The panel centre follows its doorway in the panorama as the recording moves. Head rotation no longer chooses or changes its bearing; users look toward the real doorway to read/select the panel. Pausing holds its bearing; reverse playback and seeking evaluate the same recorded positions. This is an authored 360-video overlay, not a spatially scanned/occlusion-aware 3D door. The navy panel design, content, button sizes, selection methods, navigation, approach timings, inside exit positions, remembered return times, menu and video assets are unchanged.

Pre-change copies of the panel, catalog/model and validation are at `C:\Users\ASUS\Documents\Codex\2026-10-10\referenced-chatgpt-conversation-this-is-an\work\door-anchor-before-20261026`. Diagnostic frames and rendered previews remain outside Unity's Assets folder. No APK is built automatically.

Additional Unity menu: `FLH 2.7 > Test CIC door-anchored panel`. The full walkway check now tests doorway tracks rather than requiring side-door panels to stay in the forward camera view.

Verification completed: Unity compiled successfully and the full Play Mode check passed all 11 approaches in both native and compatible video modes (22 entry/exit cases), sampled each doorway track, verified all three walkway playback pairs, and checked direct-entry exit fallbacks, exact return points, controller targets, menu blocking and single-presentation transitions. CIC also passed video-time anchoring through the turn, head-independent placement while paused, continuous forward/reverse tracking, PC mouse and controller-ray selection, and exact office exit return. All 11 rendered entrance previews and CIC turn samples were visually inspected in `outputs/Door-Anchors-20261026` outside the project. A new endpoint-sampling test was clamped to the actual recording duration after its first run attempted to seek beyond Floor 1's final frame; production playback was not changed. Physical Quest testing is pending an explicitly requested build/install. The existing APK remains unchanged.

## Follow-up: anchor inside Exit Classroom / Exit Office buttons to their doors

The owner also reported the inside exit button floating on the wall beside the FLH 2.7 door. Added measured `exitTrack` bearings for all six existing room interiors: FLH 2.7, FSR 1.1, FSR 1.2, Department of Education Office, Corporate Information Centre and Human Resources Centre. All approach records for the same interior use the same exit track. `CampusDoor.ExitRotationAt` shares the existing shortest-angle interpolation with entrance tracks; `ClassroomDoorPanel` now positions the exit using the displayed recording time, not one static angle. The button stays at its recorded doorway through pause, forward, reverse and seeks, independent of head rotation, including across the panorama seam.

Only exit placement changed. Exit captions, navy styling, size, hitboxes, availability windows through the end, entry panels, menu/input controls, videos, transition handling and remembered walkway return points were retained. Still only one Exit button is shown inside, without a room-information panel. Backup sources/configuration are in `work/exit-anchor-before-20261026` in the Codex workspace, outside the Unity project; diagnostic footage frames are in `work/exit-door-anchors-20261026`.

Unity menu: `FLH 2.7 > Test door-anchored classroom and office exits`. The full walkway regression also includes the six-room exit-track checks in both video modes, head independence, forward/reverse playback, PC graphic rays, controller collision rays and menu blocking. Exit previews use the `Exit-` prefix in `outputs/Door-Anchors-20261026` outside the project. Build/install remains manual and requires an explicit owner request.

Verification: the complete updated Play Mode run passed. All six interiors passed native and compatible exit-anchor checks (12 combinations); all 11 walkway approaches also passed entry/exit/remembered-return checks in both modes (22 round trips), plus direct-menu-entry exit fallbacks and all three walkway playback pairs. Rendered exit previews for all six rooms were visually inspected, including early/mid/end samples of FLH 2.7 and HR. Source/config comparisons confirmed only exit tracks were added to the catalog and navigation/return methods were unchanged. No APK was built/installed, and physical Quest testing remains pending.

## Next Quest update — important

Do not install the existing APK and assume it contains these changes. Build/install only when explicitly requested by the owner.

The Quest's app-specific `SourceFootage` may still contain the previous Floor 1/2 recordings under the same names. On the next authorized update, replace and verify all six native walkway files for Floors 1,2,3 (forward and reverse). Merely checking that a filename exists is insufficient and can pair an old recording with new door timings. Verify device hashes against the current project.

Current native reverse SHA-256:

- Floor 1: `27B0D27A14FA8A4D8DE4773088B63DE0AE32691A2F6CA1AB4A076452BAC17D5F`
- Floor 2: `FBA300539D26E88FECC42D1BD4DA4063E12C58456A77A72AAB9B94B4D775FF54`
- Floor 3: `B287F9E72BF105983A9185B63472DF22371D08D61AD211A0711EA1F80836C566`

The compatible media directory now contains 4,411,256,655 bytes of MP4s before APK compression. Review packaging/storage during the next requested build rather than assuming the previous APK workflow and size still apply. No packaging or deployment changes were made in this update.
