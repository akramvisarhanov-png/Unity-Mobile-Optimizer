# Verification for 0.2.0

## What has been checked

- 54 standalone C# assertions passed, including a sweep of 6,144 ASTC mip-chain combinations (1–32 pixels on each axis, six block sizes). The checks were compiled and executed directly with Roslyn. The SDK project also provides a .NET 8 entry point.
- A separate local simulation with test doubles passed 16 assertions, including two-platform CSV export, returning from pause, unavailable timings and duplicate timestamps. The simulation provided mocked Unity interfaces. It cannot certify compatibility with the actual engine.
- The editor package, device performance and Windows launcher have not yet been verified in a real Unity installation. No device performance claims are made.

## Repeat the standalone checks

From the repository root, run `dotnet run --project Checks~/Checks.csproj` with the .NET 8 SDK. Expected final line: `54 checks passed`.

## Windows batch smoke test

Run `Checks~\Run-Unity-Check.cmd` from the extracted source tree. The default executable is Unity Hub's standard 6000.7.1f1 path. To override it, drag a Unity 6 Unity.exe onto the script. A licensed editor and free space for a new project are required. The script starts Unity twice in batch mode. It first creates a disposable blank project and then embeds the production code and a test-only script. The test script is ignored by Unity in a normal package installation.

A successful run requires a clean exit and a pass marker in the test log. It checks import of a synthetic 128 × 64 PNG, an Android ETC2 override, the default cap for iOS, the CPU readability flag, a comma in the asset path, encoded byte counts and unchanged importer metadata after the scan. Platform import settings are checked in the editor. No phone build is created. The printed temporary project folder and adjacent logs are retained for diagnosis. Avoid sharing logs containing private paths.

## Manual verification checklist

Record editor version, platform, render pipeline and graphics API for each run. These are expected results, not a record of completed Unity tests.

- [ ] Import into an empty Unity 6 project. Console has no compile errors. Open Tools → Mobile Optimizer → Texture Audit.
- [ ] Scan a 2048 × 1024 PNG, default max 2048, mipmaps off. At test cap 1024 expect 8.00 → 2.00 MiB.
- [ ] Set an Android-only override of 512 in the test project. Expect 0.50 → 0.50 MiB on Android with the review filter off. iOS should still use default settings.
- [ ] Enable Read/Write on the fixture and verify a review suggestion on both platforms. Check that running the scan leaves importer files unchanged.
- [ ] Search for a missing name, clear the search, export all matching pages, and compare the CSV row count with the filtered count. Test a filename containing a comma.
- [ ] For an explicit ASTC 6×6 override, compare the non-mipmapped fixture against the table in the README. Test a format outside the model. Check n/a and empty encoded CSV fields for that row.
- [ ] Filter the list and check the encoded subtotal updates with it.
- [ ] Cancel a rescan with unchanged options. Expect the previous results and no stuck progress bar.
- [ ] Add Mobile Frame Probe in a test scene. Run Play Mode with the default settings. Expect a single report after about 18 seconds and automatic deactivation. Check restart on re-enable.
- [ ] Repeat on an Android and an iOS Development Build. Record samples and unavailable counters separately. Compare against a profiler capture. Verify a non-development build produces no probe log.
