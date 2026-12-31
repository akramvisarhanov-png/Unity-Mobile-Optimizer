# Unity Mobile Optimizer

[Инструкция на русском](Documentation~/Start-RU.md)

A small Unity 6 package for two questions: which texture imports deserve a closer look, and what happens to frame times during a repeatable play session? The audit reads import settings. A separate, optional component measures a short run. No remote services, package dependencies or automatic changes to project settings.

**0.2.0 · experimental.** The standalone calculations have regression checks. Editor integration and device measurements still need validation. Test in a disposable project first.

## Install locally

1. Extract the source archive outside your Unity project. Keep the extracted folder in place.
2. In a Unity 6 test project open **Window → Package Management → Package Manager**. Choose **+ → Install package from disk** and select the extracted **package.json**.
3. Wait for compilation. Check the Console before continuing.

## Audit Android and iOS

Open **Tools → Mobile Optimizer → Texture Audit**. Select a platform and a comparison cap, then **Scan Assets**. Click a filename to locate the asset. Hover for its path. Clear **Review items only** to include all supported textures. Search by path. **Export filtered CSV** writes every filtered row, including those on later pages, to a location you select. Rescan after editing imports. Cancel keeps the previous completed snapshot if the settings are unchanged.

The audit checks 2D textures under Assets with a TextureImporter. It reads the platform override or falls back to default settings. It flags large dimensions, CPU readability and automatic uncompressed imports. Check gameplay scripts before changing Read/Write. Compare a close-up and a distant view before reducing a texture size.

### How to read an estimate

**Encoded** uses a platform override or the format returned by Unity for automatic imports. It models full blocks for ASTC (including HDR), ETC/ETC2 and EAC, plus common uncompressed layouts. Crunch estimates use the underlying block format after decoding. Unknown formats show **n/a** and remain outside the encoded subtotal. The fraction next to the subtotal tells you how many filtered rows it covers. CSV columns give exact modeled bytes, including values too small to display in MiB.

**RGBA32** is a consistent reference of four bytes per pixel. Each line compares the current cap with a proposed lower cap, without changing your project. Example for one 2048 × 1024 image without mipmaps:

| Layout | Cap 2048 | Cap 1024 | Reduction |
| --- | ---: | ---: | ---: |
| RGBA32 | 8,388,608 B | 2,097,152 B | 6,291,456 B |
| ETC2 RGBA8 | 2,097,152 B | 524,288 B | 1,572,864 B |
| ASTC 6×6 | 935,712 B | 235,296 B | 700,416 B |

Each enabled mip level is rounded up to whole blocks independently. Estimates assume an aspect-preserving resize. Device fallback, platform padding, NPOT scaling, texture arrays, atlases, mip limits, streaming and CPU copies can change real costs. An asset may never ship or load. Measure actual memory on the device before changing production imports.

## Measure a run

In a temporary scene add **Mobile Frame Probe** to an active GameObject. Set the target FPS, warm-up and duration. The target only sets a comparison budget. Enter Play Mode or use a Development Build. For device tests enable Frame Timing Stats where supported. Repeat the same route at the same resolution and quality. Filter Unity Console or the device player log by **[MobileOptimizer]**.

After warm-up the probe samples unscaled Update intervals. It prints one line group and disables itself. Re-enable to repeat. Regaining focus or resuming restarts an active capture. Measurement code is excluded from non-development players. Remove the component from production scenes.

- FPS = frames / elapsed sample time. p95 and p99 use nearest rank. Above budget counts intervals longer than 1000 / target milliseconds with a 0.00001 ms tolerance for float conversion.
- **Worst (#)** gives the first occurrence of the longest valid interval, numbered from one within this capture. **>2x budget** counts intervals longer than twice the target budget. Measurement pauses in the background. Resuming discards the partial run and starts a fresh warm-up.
- If available, Unity FrameTiming supplies separate p95 readings for main thread minus present wait, render thread and GPU. Samples can arrive late. We skip missing, zero, duplicate-timestamp or invalid readings. Each series has its own sample count. **n/a** means no usable data.
- A timing series needs at least 20 usable samples covering at least half the recorded intervals to trigger its own hint. This threshold is a heuristic. Hints identify leads for investigation. Thread times can overlap. Do not add them or infer the cause of a specific spike from independent percentiles. Update frequency may differ from presented FPS. Confirm on a device with Unity Profiler and Memory Profiler.

## Verification and privacy

Run `dotnet run --project Checks~/Checks.csproj` with the .NET 8 SDK. Pure checks require no Unity license. On Windows with a licensed Unity 6 editor, extract the archive and run [Run-Unity-Check.cmd](Checks~/Run-Unity-Check.cmd) in the Checks~ folder. It creates a new temporary project and compiles a private test copy of the package. See [test plan and limitations](Documentation~/Verification.md) for setup and device checks.

The CSV includes asset paths. Keep reports out of public repositories. No telemetry or network requests are built in. This is an independent project. Unity is a trademark of its respective owner.

## Contributing

For a bug report, include the Unity version, build target, graphics API, expected and actual output, and a minimal reproducible example using synthetic assets. Remove private paths and proprietary content before posting. Include a regression check when changing the calculations.

MIT license. See [LICENSE](LICENSE).
