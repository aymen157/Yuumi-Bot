# YuumiBot (Legacy)

C# automation toolkit originally built for experimenting with computer vision, screen capture, and input simulation. It was used in a League of Legends context (orb walking, farming, UI detection), but the project is now deprecated due to modern anti-cheat kernel-level protections introduced in later years.

This repository is shared as a learning / research artifact, not for competitive or live-game use.

## What it does
- Captures screen regions
- Converts frames between ImageSharp and OpenCV
- Runs template matching / simple image search
- Detects text (OpenCV CNN)
- Simulates mouse input
- Includes Windows process/window helpers

## Structure
- `DebugUtils` → logging + benchmarking helpers  
- `ImageUtils` → capture, conversion, image processing, template matching  
- `InputUtils` → mouse movement helpers  
- `WindowsUtils` → process/window/screen utilities  

## Notes
Project is deprecated due to modern anti-cheat (Vanguard-era changes).  
Shared for educational purposes (computer vision + automation experiments).

## Idea
Capture screen → detect UI elements → act via mouse/input simulation