# AR Museum (Unity, ARCore)

MM 806 Virtual Reality and Tele-Presence, Assignment 3, by Rachita Dewanjee.

An Android augmented reality museum. Two laser-scanned artefacts, a Moche stirrup-spout
ceramic vessel and a Tolima gold bird figure, can be placed on real surfaces, explored by
walking around them, or held in front of the camera like an object in your hand. Each
artefact has a title, a written description and a spoken narration.

## How it works
- **Scan:** move the phone over a table or floor until white dots appear (detected surface)
- **Place:** tap the dots; the artefact stands on the surface, turned towards you
- **Hold in hand:** the artefact follows the phone; pinch to zoom, **Place** puts it down
- **Switch:** **Previous / Next** go back to scanning, then tap to place the next artefact
- **Gestures:** drag to rotate, pinch to resize (placed) or zoom (held)

## Display speed optimization
- **Scene graph:** XR Origin → Camera Offset → Main Camera → HoldPoint → Artefacts → Pot / Tolima.
  Only the selected artefact is active; the other one is not rendered at all.
- **LOD Groups:** three levels per artefact, chosen by height on screen (LOD0 > 20%, LOD1 8–20%,
  LOD2 1–8%, culled below 1%)

| Artefact | LOD 0 | LOD 1 | LOD 2 |
|---|---|---|---|
| Moche vessel | 110,288 triangles | 30,000 | 7,998 |
| Tolima figure (1,034,847 in the original scan) | 199,997 | 49,997 | 11,997 |

- **On-screen counter:** frame rate and the LOD level being drawn, with its triangle count.
  Runs at a steady 30 FPS on a Google Pixel 11 Pro.

## Scripts
| Script | What it does |
|---|---|
| `Assets/Scripts/ArtefactViewer.cs` | Scanning, tap-to-place, hold in hand, gestures, switching, text and narration |
| `Assets/Scripts/FPSCounter.cs` | Frame-rate display |
| `Assets/Scripts/LODDisplay.cs` | Shows the LOD level being drawn and its triangle count |
| `Assets/Editor/ARMuseumSetup.cs` | Menu **AR Museum → Setup Scene**: builds materials, LOD Groups, UI and button wiring |
| `Assets/Editor/ARMuseumAutoBuild.cs` | Menu **AR Museum → Fix Rotations and Build**: runs the setup, then Build And Run on the phone |
| `Assets/Editor/ARMuseumModelImport.cs` | Import settings for the scanned models (baked smooth normals) |

## Open and build
1. Install **Unity 6000.3.22f1** (Unity 6) with **Android Build Support** in Unity Hub.
2. Unity Hub → **Add project from disk** → select this folder.
3. Open `Assets/Scenes/Museum.unity`.
4. Connect an ARCore-supported Android phone with USB debugging on.
5. **AR Museum → Fix Rotations and Build** (or **File → Build Profiles → Android → Build And Run**).

Unity rebuilds the `Library` folder on first open, so the first load takes a few minutes.

## Built with
Unity 6000.3.22f1, Universal Render Pipeline (URP), AR Foundation and Google ARCore XR Plug-in 6.7,
TextMesh Pro. Android build: IL2CPP, ARM64, OpenGL ES 3.
