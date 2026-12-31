# Unity Mobile Optimizer

[Инструкция на русском](Documentation~/Start-RU.md)

A small Unity 6 package for two questions: which texture imports deserve a closer look, and what happens to frame times during a repeatable play session? The audit reads import settings. A separate, optional component measures a short run. No remote services, package dependencies or automatic changes to project settings.

**0.1.0 · experimental.** The standalone calculations have regression checks. Editor integration and device measurements still need validation. Test in a disposable project first.

## Install locally

1. Extract the source archive outside your Unity project. Keep the extracted folder in place.
2. In a Unity 6 test project open **Window → Package Management → Package Manager**. Choose **+ → Install package from disk** and select the extracted **package.json**.
3. Wait for compilation. Check the Console before continuing.

## Audit Android and iOS

Open **Tools → Mobile Optimizer → Texture Audit**. Select a platform and a comparison cap, then **Scan Assets**. Click a filename to locate the asset. Hover for its path. Clear **Review items only** to include all supported textures. Search by path. **Export filtered CSV** writes every filtered row, including those on later pages, to a location you select. Rescan after editing imports. Cancel keeps the previous completed snapshot if the settings are unchanged.

The audit checks 2D textures under Assets with a TextureImporter. It reads the platform override or falls back to default settings. It flags large dimensions, CPU readability and automatic uncompressed imports. Check gameplay scripts before changing Read/Write. Compare a close-up and a distant view before reducing a texture size.

The two numbers model **RGBA32** at the current cap and at the smaller of the two caps, using four bytes per pixel plus a full mip chain when enabled. For example, 2048 × 1024 without mipmaps at a 2048 cap gives 8 MiB. A 1024 cap gives 2 MiB. This makes relative comparisons possible across targets. Values are estimates, not measured GPU memory or guaranteed savings. ASTC, ETC, HDR, atlases, streaming, NPOT rounding, platform fallback, CPU copies and runtime residency can change real costs. An asset may never ship or load.

## Measure a run

In a temporary scene add **Mobile Frame Probe** to an active GameObject. Set the target FPS, warm-up and duration. The target only sets a comparison budget. Enter Play Mode or use a Development Build. For device tests enable Frame Timing Stats where supported. Repeat the same route at the same resolution and quality. Filter Unity Console or the device player log by **[MobileOptimizer]**.

After warm-up the probe samples unscaled Update intervals. It prints one line group and disables itself. Re-enable to repeat. Regaining focus or resuming restarts an active capture. Measurement code is excluded from non-development players. Remove the component from production scenes.

- FPS = frames / elapsed sample time. p95 and p99 use nearest rank. Above budget counts intervals longer than 1000 / target milliseconds with a 0.00001 ms tolerance for float conversion.
- If available, Unity FrameTiming supplies separate p95 readings for main thread minus present wait, render thread and GPU. Samples can arrive late. We skip missing, zero, duplicate-timestamp or invalid readings. Each series has its own sample count. **n/a** means no usable data.
- Hints identify leads for investigation. Thread times can overlap. Do not add them or infer the cause of a specific spike from independent percentiles. Update frequency may differ from presented FPS. Confirm on a device with Unity Profiler and Memory Profiler.

## Verification and privacy

Run `dotnet run --project Checks~/Checks.csproj` with the .NET 8 SDK. Pure checks require no Unity license. See [manual test plan](Documentation~/Verification.md) for engine tests.

The CSV includes asset paths. Keep reports out of public repositories. No telemetry or network requests are built in. This is an independent project. Unity is a trademark of its respective owner.

## Contributing

For a bug report, include the Unity version, build target, graphics API, expected and actual output, and a minimal reproducible example using synthetic assets. Remove private paths and proprietary content before posting. Include a regression check when changing the calculations.

MIT license. See [LICENSE](LICENSE).
