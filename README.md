<div align="center">

# Virtual Campus Tour — HELP University

**360° VR Campus Exploration for Meta Quest 3 (PCVR via USB-C)**  
*BCS304 Final Year Project · Official Title: Virtual Campus Tour using VR Technology*

![Status](https://img.shields.io/badge/Status-Completed-0F766E?style=flat-square)
![Unity 6](https://img.shields.io/badge/Unity-6-0F2744?style=flat-square&logo=unity&logoColor=white)
![Meta Quest 3](https://img.shields.io/badge/Meta%20Quest-3-0467DF?style=flat-square&logo=meta&logoColor=white)
![Connection](https://img.shields.io/badge/Link-USB--C%20Quest%20Link-1E3A5F?style=flat-square)
![C#](https://img.shields.io/badge/Logic-C%23-239120?style=flat-square)
![ShaderLab](https://img.shields.io/badge/Shader-ShaderLab-2563EB?style=flat-square)
![Insta360 X5](https://img.shields.io/badge/Capture-Insta360%20X5-1E3A5F?style=flat-square)
![HELP University](https://img.shields.io/badge/HELP%20University-BCS304%20FYP-0F2744?style=flat-square)

An interactive **360° VR campus tour** of **HELP University (Subang 2 Campus)** built in **Unity 6** with **C#**, **ShaderLab**, and **Insta360 X5** footage—running locally on a laptop and streamed live to **Meta Quest 3** via **USB-C (Meta Quest Link)** with zero Wi-Fi required.

[Preview](#preview) · [What's New](#whats-new) · [Overview](#overview--objectives) · [Features](#key-features) · [Tech Stack](#tech-stack) · [Structure](#repository-structure) · [Setup](#getting-started) · [Team](#team)

</div>


## Preview
<img width="100%" alt="Welcome screen with the HELP University Subang 2 campus" src="docs/images/01-welcome.jpg" />
<img width="100%" alt="Campus map with a curved wall of block cards" src="docs/images/02-campus-map.jpg" />
<img width="100%" alt="Block F floor selection with curved cards" src="docs/images/05-block-f-floors.jpg" />
<img width="100%" alt="Places to explore on Block F Floor 4" src="docs/images/04-block-f-places.jpg" />
<img width="100%" alt="360 tour inside the FLH 2.7 lecture room in Block F" src="docs/images/09-classroom-flh27.jpg" />
<img width="100%" alt="Facilities menu with a wide Gym Room photo, its location and eight small photos" src="docs/images/06-facilities.jpg" />
<img width="100%" alt="360 tour of the Block A rooftop garden with floor map" src="docs/images/08-tour-rooftop.jpg" />

## What's New

**28 December 2026**

- **One design for the whole tour:** The opening screen, menus, door pop-ups and floor maps now share the same colours, fonts and shapes.
- **Curved wall of cards:** The block, floor and place pages show a large card in the middle and turned cards at the sides. Round buttons below move left and right.
- **Menu that stays still in VR:** The menu stands in front of visitors, so they can look along the curved wall. It follows when they turn far away or walk away.
- **New Facilities menu:** One wide photo with eight small photos below. It also shows where the facility is, when the location is known.
- **Library stairs:** In Block A, visitors can go between Library Floor 1 and Library Floor 2 from inside the tour.
- **Sharper floor maps:** Room names on the small map are easier to read.
- **Student Lounge tour:** The Student Lounge facility now opens a 360° tour. It uses the Student Lounge Walkway video for now.
- **Real Room menu background (optional, off by default):** Shows the user's real surroundings behind the menu in the headset.

> The new design has been checked on a computer. It has not been tested on a real Meta Quest 3 yet.

**Coming next:** 360° videos for the Sports Facility, Swimming Pool, Field and Block D, and a new video for the Student Lounge.

## Overview & Objectives

Navigating a multi-building university campus for the first time can be disorienting for prospective students, parents, and international visitors who cannot attend an in-person tour. **Virtual Campus Tour** turns real-world 360° campus capture into a local **Unity 6** VR experience displayed on **Meta Quest 3** over a wired **USB-C (Meta Quest Link)** connection—reliable in any event venue or orientation booth without depending on internet access.

| Coverage | Engine | Capture | Deployment |
| :---: | :---: | :---: | :---: |
| **Blocks A, B, F and H** (Block D coming next) | **Unity 6** | **Insta360 X5** | **Local PCVR (USB-C / Quest Link)** |

**Core Objectives**

- **Accessible Exploration:** Deliver realistic, on-location 360° visuals of **HELP University** buildings, floors, classrooms, offices, and common facilities directly inside VR without requiring a physical walkthrough.
- **Offline Local Reliability:** Load and play campus video assets from the host laptop's `Assets/StreamingAssets/` folder and stream directly to **Meta Quest 3** over **USB-C**—eliminating reliance on venue Wi-Fi, external servers, or internet streaming latency.
- **Frictionless Onboarding:** Keep interaction to a **3-step flow** designed for first-time VR users—put on the headset, pick a destination, and explore immediately with clear spatial guidance.
  


## Key Features

- **Real-World 360° Campus Capture** — High-resolution spherical scenes shot on location across **HELP University's** buildings, floors, classrooms, offices, and common areas using the **Insta360 X5**, preserving authentic lighting, signage, and spatial layout.
- **Interactive Spatial Navigation** — Gaze and controller-ready UI hotspots that smoothly transition users between buildings, floors, classrooms, offices, and common spaces without breaking immersion.
- **Doors and Stairs** — Pop-ups at doors and at the Block A library stairs show room details. Where a 360° video is available, they also let visitors go in and come back out.
- **Floor Map Overlay & Orientation Cues** — Dedicated in-VR floor map UI and clear location labels that anchor users across multi-building and multi-floor transitions and reduce disorientation for first-time visitors.
- **Custom Spherical Rendering (`ShaderLab`)** — Tailored **Unity 6** equirectangular video projection shaders and materials designed for clean, comfortable stereoscopic playback inside the headset.
- **Offline Local Media Pipeline** — Reads `.mp4` tour scenes directly from `Assets/StreamingAssets/`, guaranteeing zero-buffer playback during campus open days and external showcase events.
- **First-Time User Friendly Flow** — Minimalist **3-step onboarding** (*wear → select → explore*) so booths and orientation staff can rotate visitors smoothly with minimal setup time.

## Tech Stack

| Layer | Technology | Role |
| --- | --- | --- |
| **Game Engine** | Unity 6 | Scene composition, UI layout, XR integration, and live VR playback |
| **Target Hardware** | Meta Quest 3 | Head-tracked VR headset connected to a host laptop via USB-C |
| **VR Connection** | Meta Quest Link (USB-C) | Wired link streaming the live Unity 6 view to the headset with no Wi-Fi required |
| **Languages & Shaders** | C#, ShaderLab | Hotspot navigation, playback control, and custom 360° spherical rendering |
| **Media Capture** | Insta360 X5 | On-location equirectangular 360° campus video footage (`.mp4`) |
| **Development IDE** | Visual Studio | C# scripting, debugging, and Unity project workflows |
| **Version Control** | Git & GitHub | Source tracking, collaboration, and repository hosting |



## Repository Structure

```text
HELP-University-VR-Campus-Tour/
├── Assets/                  # Unity scenes, C# scripts, ShaderLab shaders, UI, and project resources
│   └── StreamingAssets/     # Local 360° .mp4 tour videos (excluded from Git via .gitignore)
├── BuildSupport/            # Build configuration and supporting assets
├── Packages/                # Unity Package Manager manifest and package dependencies
├── docs/images/             # Pictures used in this README
├── ProjectSettings/         # Project, graphics, XR, input, and Meta Quest 3 build settings
├── SourceFootage/           # Original Insta360 capture files (local only, excluded via .gitignore)
├── .gitignore               # Excludes local videos, Unity cache folders, and private build artifacts
└── README.md                # Project documentation and setup guide
```

## Getting Started

### Prerequisites

- **Windows laptop / PC** capable of running Unity 6 and Meta Quest Link
- **Unity 6** matching the exact editor version in `ProjectSettings/ProjectVersion.txt`
- **Meta Quest 3** headset and a **data-capable USB-C cable** *(charge-only cables will not work for Quest Link)*
- **Meta Quest Link PC app** installed on the laptop
- **Git**
- **Processed 360° tour `.mp4` files** *(distributed separately outside Git)*
- **Original Insta360 footage** *(optional — only needed if re-editing or re-exporting scenes)*
- **Visual Studio** *(optional — recommended if editing C# scripts)*

### Local Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/NoName9487/HELP-University-VR-Campus-Tour.git
   cd HELP-University-VR-Campus-Tour
   ```

2. **Add local video assets**  
   High-resolution video files are excluded from Git to keep cloning fast and stay within GitHub storage limits.
   - **Required to run:** Copy the processed 360° tour `.mp4` files into `Assets/StreamingAssets/` *(keeping the original filenames expected by the project)*.
   - **Optional (editing only):** Place the matching original Insta360 footage in `SourceFootage/`.

3. **Open in Unity 6**  
   Launch **Unity Hub** → **Add** → **Add project from disk** → select the cloned folder, then open it with the matching **Unity 6** version. Wait for Unity to import `Packages/` and `ProjectSettings/` and finish compiling shaders.

4. **Connect Meta Quest 3 via USB-C**  
   1. Plug the **Meta Quest 3** into the laptop using a **data-capable USB-C cable**.
   2. Open the **Meta Quest Link** app on the laptop.
   3. Put on the headset, approve the USB connection prompt if shown, and launch **Quest Link** so the headset connects to the laptop.

5. **Run the tour from Unity**  
   Open the main/entry scene inside `Assets/`, then press **Play** in the Unity Editor. The 360° campus tour will render live inside the **Meta Quest 3** with head and controller tracking—no Wi-Fi required.

## Future Enhancements

The core VR campus tour is complete and runs locally from **Unity 6** to **Meta Quest 3** via **USB-C** with no Wi-Fi required. Potential post-project extensions include:

- **Standalone On-Device Build:** Package and optimize scenes and `.mp4` assets as a standalone Quest 3 APK so the tour can run untethered without a host laptop.
- **Cloud / CDN Asset Delivery:** Optional remote delivery or adaptive compressed video streaming to reduce the local storage footprint.
- **Additional Orientation & Accessibility Cues:** Expanded guided markers, multi-language interface labels, and optional comfort/caption toggles to further assist first-time and international visitors.

## Team

**HELP University** — Bachelor of Computer Science (*Final Year Project*)

| Contributor | Role |
| --- | --- |
| **Chai Wei Sheng** ([@Cwei12345](https://github.com/Cwei12345)) | Project Co-Author & Developer |
| **Lim Ye Zu** ([@NoName9487](https://github.com/NoName9487)) | Project Co-Author & Developer |
