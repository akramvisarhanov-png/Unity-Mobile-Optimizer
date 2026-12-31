using MobileOptimizer.Editor;
using System;
using System.Collections.Generic;
using MobileOptimizer;
class Checks
{
    static int count;
    static void Check(bool success, string label)
    {
        if (!success) throw new Exception(label);
        Console.WriteLine("PASS  " + label);
        count++;
    }
    static bool Reject(Action action)
    {
        try { action(); return false; } catch (ArgumentException) { return true; }
    }
    static void Main()
    {
        Check(Metrics.RgbaBytes(4096, 2048, 1024, false) == 2097152, "aspect and size cap");
        Check(Metrics.RgbaBytes(2, 2, 8192, true) == 20, "no upscale, final mip");
        Check(Metrics.RgbaBytes(1, 8, 8, true) == 60, "thin texture");
        Check(Metrics.RgbaBytes(1, 5000, 512, false) == 2048, "one pixel minimum");
        Check(Metrics.RgbaBytes(32768, 32768, 32768, false) == 4294967296L, "64-bit accounting");
        Check(Reject(() => Metrics.RgbaBytes(0, 1, 1, true)), "invalid dimensions");
        var samples = new List<double> { 30, 10 };
        var s = Metrics.Measure(samples, 50);
        Check(s.Fps == 50 && s.OverBudget == 1, "time-weighted FPS and budget");
        Check(samples[0] == 30, "input order preserved");
        Check(Metrics.Measure(new List<double> { 20 }, 50).OverBudget == 0, "exact budget");
        Check(Metrics.Measure(new List<double> { (1f / 60f) * 1000d }, 60).OverBudget == 0, "Unity float precision at 60 FPS");
        Check(Metrics.Measure(new List<double> { 16.668 }, 60).OverBudget == 1, "real overrun at 60 FPS");
        samples.Clear();
        for (int i = 1; i <= 100; ++i) samples.Add(i);
        s = Metrics.Measure(samples, 60);
        Check(s.P95 == 95 && s.P99 == 99 && s.Worst == 100, "nearest-rank percentiles");
        Check(Reject(() => Metrics.Measure(new List<double>(), 60)), "empty capture");
        Check(Reject(() => Metrics.Measure(new List<double> { double.NaN }, 60)), "NaN");
        Check(Reject(() => Metrics.Measure(samples, 0)), "invalid FPS target");
        Check(Metrics.Hint(5, 6, 25, 60).StartsWith("GPU"), "GPU hint");
        Check(Metrics.Hint(18, 19, 0, 60).Contains("Render thread"), "render hint");
        Check(!Metrics.Hint(0, 0, 0, 30).Contains("GPU"), "missing timings");
        Check(Metrics.Csv("a,\"b") == "\"a,\"\"b\"", "CSV escaping");
        Check(Metrics.MiB(1572864) == "1.50", "invariant MiB");
        ExtendedCases();
        CheckTextureGrid();
        Console.WriteLine(count + " checks passed");
    }
    static void ExtendedCases()
    {
        foreach (int block in new[] { 4, 5, 6, 8, 10, 12 })
        {
            string tag = block + "x" + block;
            Check(TextureEstimate.Bytes("ASTC_" + tag, block + 1, block, 256, false) == 32, "ASTC edge " + tag);
            Check(TextureEstimate.Bytes("ASTC_HDR_" + tag, block, block, 256, false) == 16, "ASTC HDR " + tag);
        }
        Check(TextureEstimate.Bytes("ASTC_6x6", 2048, 1024, 2048, false) == 935712, "ASTC 6x6 rectangular");
        Check(TextureEstimate.Bytes("ASTC_6x6", 2048, 1024, 1024, false) == 235296, "ASTC 6x6 downsample");
        Check(TextureEstimate.Bytes("ASTC_4x4", 8, 8, 256, true) == 112, "mip block minimum");
        Check(TextureEstimate.Bytes("ETC2_RGB4", 8, 8, 256, false) == 32, "ETC2 RGB");
        Check(TextureEstimate.Bytes("ETC2_RGBA8", 8, 8, 256, false) == 64, "ETC2 RGBA");
        Check(TextureEstimate.Bytes("ETC2_RGBA8Crunched", 1, 1, 256, false) == 16, "Crunch runtime block");
        Check(TextureEstimate.Bytes("ETC_RGB4", 9, 1, 256, true) == 48, "thin ETC chain");
        Check(TextureEstimate.Bytes("ETC2_RGB4_PUNCHTHROUGH_ALPHA", 5, 5, 256, false) == 32, "one-bit alpha");
        Check(TextureEstimate.Bytes("Automatic", 32, 32, 256, false) == null, "unresolved automatic");
        Check(TextureEstimate.Bytes("ASTC_9x9", 32, 32, 256, false) == null, "unrecognized block");
        Check(TextureEstimate.Bytes("RGBAHalf", 8, 4, 8, true) == 344, "half-float chain");
        Check(TextureEstimate.Bytes("R8", 32, 32, 16, false) == 256, "single channel");
        Check(TextureEstimate.Bytes("RGBA32", 11, 23, 16, true) == Metrics.RgbaBytes(11, 23, 16, true), "baseline parity");
        Check(Reject(() => Metrics.BlockBytes(32, 2, 4, true, 0, 4)), "block dimension guard");
        var r = Metrics.Measure(new List<double> { 10, 42, 42, 40, 20 }, 50);
        Check(r.WorstFrame == 2 && r.Worst == 42, "first worst sample in capture order");
        Check(r.OverDoubleBudget == 2 && r.OverBudget == 3, "double budget excludes equality");
        Check(!Metrics.HasCoverage(19, 20), "reject short timing series");
        Check(!Metrics.HasCoverage(49, 100), "reject sparse timing series");
        Check(Metrics.HasCoverage(50, 100), "accept sufficient timing series");
        Check(Reject(() => Metrics.Measure(new List<double> { double.PositiveInfinity }, 60)), "infinite interval");
        Check(Reject(() => Metrics.Measure(new List<double> { -1 }, 60)), "negative interval");
    }

    // Compare integer block rounding with an independent ceiling-based calculation.
    static void CheckTextureGrid()
    {
        int cases = 0;
        foreach (int block in new[] { 4, 5, 6, 8, 10, 12 })
        {
            string name = "ASTC_" + block + "x" + block;
            for (int w = 1; w <= 32; w++)
            for (int h = 1; h <= 32; h++)
            {
                long reference = 0;
                for (int div = 1; div <= Math.Max(w, h); div *= 2)
                {
                    long columns = (long)Math.Ceiling(Math.Max(1, w / div) / (double)block);
                    long rows = (long)Math.Ceiling(Math.Max(1, h / div) / (double)block);
                    reference += columns * rows * 16;
                }
                if (TextureEstimate.Bytes(name, w, h, 32, true) != reference)
                    throw new Exception(name + " mip chain " + w + "x" + h);
                cases++;
            }
        }
        Check(cases == 6144, "ASTC mip grid: " + cases + " size/format combinations");
    }
}
