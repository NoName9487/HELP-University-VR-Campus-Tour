<div align="center">

# Virtual Campus Tour — HELP University

**Standalone 360° VR Campus Exploration for Meta Quest 3**  
*BCS304 Final Year Project · Official Title: Virtual Campus Tour using VR Technology*

![Status](https://img.shields.io/badge/Status-Completed-0F766E?style=flat-square)
![Unity 6](https://img.shields.io/badge/Unity-6-0F2744?style=flat-square&logo=unity&logoColor=white)
![Meta Quest 3](https://img.shields.io/badge/Meta%20Quest-3-0467DF?style=flat-square&logo=meta&logoColor=white)
![C#](https://img.shields.io/badge/Logic-C%23-239120?style=flat-square)
![ShaderLab](https://img.shields.io/badge/Shader-ShaderLab-2563EB?style=flat-square)
![Insta360 X5](https://img.shields.io/badge/Capture-Insta360%20X5-1E3A5F?style=flat-square)
![HELP University](https://img.shields.io/badge/HELP%20University-BCS304%20FYP-0F2744?style=flat-square)

An interactive **360° VR campus tour** of **HELP University (Subang 2 Campus)** built in **Unity 6** with **C#**, **ShaderLab**, and **Insta360 X5** footage—engineered for zero-buffer, offline standalone playback on **Meta Quest 3**.

[Preview](#preview) · [Overview](#overview--objectives) · [Features](#key-features) · [Tech Stack](#tech-stack) · [Structure](#repository-structure) · [Setup](#getting-started) · [Team](#team)
</div>


## Preview



## Overview & Objectives

Navigating a multi-building university campus for the first time can be disorienting for prospective students, parents, and international visitors who cannot attend an in-person tour. **Virtual Campus Tour** turns real-world 360° campus capture into a lightweight, self-contained **Meta Quest 3** experience designed to work reliably in any event venue or orientation booth.

| Coverage | Engine | Capture | Deployment |
| :---: | :---: | :---: | :---: |
| **Full University Campus** | **Unity 6** | **Insta360 X5** | **Offline Standalone APK** |

**Core Objectives**

- **Accessible Exploration:** Deliver realistic, on-location 360° visuals of **HELP University** buildings, floors, classrooms, offices, and common facilities directly inside VR without requiring a physical walkthrough.
- **Standalone Offline Reliability:** Load and play campus video assets locally on **Meta Quest 3** from `Assets/StreamingAssets/`—eliminating reliance on venue Wi-Fi, external servers, or streaming latency.
- **Frictionless Onboarding:** Keep interaction to a **3-step flow** designed for first-time VR users—put on the headset, pick a destination, and explore immediately with clear spatial guidance.
  


## Key Features

- **Real-World 360° Campus Capture** — High-resolution spherical scenes shot on location across **HELP University's** buildings, floors, classrooms, offices, and common areas using the **Insta360 X5**, preserving authentic lighting, signage, and spatial layout.
- **Interactive Spatial Navigation** — Gaze and controller-ready UI hotspots that smoothly transition users between buildings, floors, classrooms, offices, and common spaces without breaking immersion.
- **Floor Map Overlay & Orientation Cues** — Dedicated in-VR floor map UI and clear location labels that anchor users across multi-building and multi-floor transitions and reduce disorientation for first-time visitors.
- **Custom Spherical Rendering (`ShaderLab`)** — Tailored **Unity 6** equirectangular video projection shaders and materials designed for clean, comfortable stereoscopic playback inside the headset.
- **Offline Local Media Pipeline** — Reads `.mp4` tour scenes directly from `Assets/StreamingAssets/`, guaranteeing zero-buffer playback during campus open days and external showcase events.
- **First-Time User Friendly Flow** — Minimalist **3-step onboarding** (*wear → select → explore*) so booths and orientation staff can rotate visitors smoothly with minimal setup time.

## Tech Stack

| Layer | Technology | Role |
| --- | --- | --- |
| **Game Engine** | Unity 6 | Scene composition, UI layout, XR integration, and Quest build pipeline |
| **Target Hardware** | Meta Quest 3 | Standalone offline VR deployment with no PC tether or Wi-Fi required |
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
├── ProjectSettings/         # Project, graphics, XR, input, and Meta Quest 3 build settings
├── SourceFootage/           # Original Insta360 capture files (local only, excluded via .gitignore)
├── .gitignore               # Excludes local videos, Unity cache folders, and private build artifacts
└── README.md                # Project documentation and setup guide
```

## Getting Started

### Prerequisites

- **Unity 6** (with **Android Build Support**, including OpenJDK, SDK, and NDK, if deploying to **Meta Quest 3**)
- **Git**
- Local copies of the **processed tour `.mp4` files** and **original Insta360 footage** (distributed separately outside Git)
- **Meta Quest 3** headset with Developer Mode enabled *(optional; required only for on-device deployment)*

### Local Setup

1. **Clone the repository**
   ```bash
   git clone [https://github.com/NoName9487/HELP-University-VR-Campus-Tour.git](https://github.com/NoName9487/HELP-University-VR-Campus-Tour.git)
   cd HELP-University-VR-Campus-Tour
   ```

2. **Add local video assets**  
   High-resolution video files are intentionally excluded from Git to keep cloning fast and stay within GitHub's file-size and storage limits. Before opening or building the project, copy the files into their local folders:
   - Place the processed **360° tour `.mp4` files** in `Assets/StreamingAssets/`
   - Place the matching **original Insta360 footage** in `SourceFootage/`

3. **Open in Unity 6**  
   Launch **Unity Hub** → click **Add** → select the cloned repository folder and open it with **Unity 6**. Wait for Unity to import `Packages/` and `ProjectSettings/` and finish compiling shaders.

4. **Test or deploy to Meta Quest 3**
   - **Editor preview:** Press **Play** in the Unity Editor to test 360° scenes, hotspot transitions, and UI navigation.
   - **Standalone headset build:** Switch the target platform to **Android**, enable **Developer Mode** on your Meta Quest 3, connect via USB, and run **Build and Run** for offline standalone playback.

## Future Enhancements

The core VR campus tour is complete and runs fully offline on **Meta Quest 3**. Potential post-project extensions include:

- **Cloud / CDN Asset Delivery:** Optional remote delivery or adaptive compressed video streaming to reduce the local storage footprint on headset builds.
- **Additional Orientation & Accessibility Cues:** Expanded guided markers, multi-language interface labels, and optional comfort/caption toggles to further assist first-time and international visitors.

## Team

**HELP University** — Bachelor of Computer Science (*Final Year Project*)

| Contributor | Role |
| --- | --- |
| **Chai Wei Sheng** ([@Cwei12345](https://github.com/Cwei12345)) | Project Co-Author & Developer |
| **Lim Ye Zu** | Project Co-Author & Developer |
