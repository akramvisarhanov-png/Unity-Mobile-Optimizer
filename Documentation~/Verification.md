# Manual verification checklist

Record editor version, platform, render pipeline and graphics API for each run. These are expected results, not a record of completed Unity tests.

- [ ] Import into an empty Unity 6 project. Console has no compile errors. Open Tools → Mobile Optimizer → Texture Audit.
- [ ] Scan a 2048 × 1024 PNG, default max 2048, mipmaps off. At test cap 1024 expect 8.00 → 2.00 MiB.
- [ ] Set an Android-only override of 512 in the test project. Expect 0.50 → 0.50 MiB on Android with the review filter off. iOS should still use default settings.
- [ ] Enable Read/Write on the fixture and verify a review suggestion on both platforms. Check that running the scan leaves importer files unchanged.
- [ ] Search for a missing name, clear the search, export all matching pages, and compare the CSV row count with the filtered count. Test a filename containing a comma.
- [ ] Cancel a rescan with unchanged options. Expect the previous results and no stuck progress bar.
- [ ] Add Mobile Frame Probe in a test scene. Run Play Mode with the default settings. Expect a single report after about 18 seconds and automatic deactivation. Check restart on re-enable.
- [ ] Repeat on an Android and an iOS Development Build. Record samples and unavailable counters separately. Compare against a profiler capture. Verify a non-development build produces no probe log.
