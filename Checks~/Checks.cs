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
        Console.WriteLine(count + " checks passed");
    }
}
