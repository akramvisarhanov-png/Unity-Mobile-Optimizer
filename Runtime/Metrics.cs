using System;
using System.Collections.Generic;
using System.Globalization;

namespace MobileOptimizer
{
    // Pure calculations, shared with the stand-alone regression checks.
    public static class Metrics
    {
        public struct Result
        {
            public double Fps, P95, P99, Worst;
            public int OverBudget, OverDoubleBudget, WorstFrame;
        }

        public static Result Measure(List<double> samples, int target)
        {
            if (target <= 0) throw new ArgumentOutOfRangeException(nameof(target));
            if (samples == null || samples.Count == 0) throw new ArgumentException("No frames");
            var copy = samples.ToArray();
            double total = 0;
            int slow = 0, severe = 0, worstIndex = 0, index = 0;
            double budget = 1000d / target;
            foreach (double ms in copy)
            {
                if (!(ms > 0) || double.IsInfinity(ms)) throw new ArgumentException("Invalid frame");
                total += ms;
                // Ignore float noise from Unity unscaledDeltaTime (seconds → ms).
                if (ms > budget + 0.00001d) slow++;
                if (ms > 2 * budget + 0.00001d) severe++;
                if (ms > copy[worstIndex]) worstIndex = index;
                index++;
            }
            Array.Sort(copy);
            int n = copy.Length;
            return new Result {
                Fps = n * 1000d / total, P95 = copy[(int)Math.Ceiling(n * .95) - 1],
                P99 = copy[(int)Math.Ceiling(n * .99) - 1], Worst = copy[n - 1],
                OverBudget = slow, OverDoubleBudget = severe, WorstFrame = worstIndex + 1
            };
        }

        public static bool HasCoverage(int valid, int total)
        {
            // An advisory rule, not a significance test.
            return valid >= 20 && total > 0 && valid >= total * .5;
        }

        public static string Hint(double main, double render, double gpu, int target)
        {
            if (target <= 0) throw new ArgumentOutOfRangeException(nameof(target));
            double budget = 1000d / target;
            var flags = new List<string>();
            if (main > budget) flags.Add("Main thread: profile scripts, physics and GC");
            if (render > budget) flags.Add("Render thread: inspect draw calls and batching");
            if (gpu > budget) flags.Add("GPU: compare render scale, shadows and overdraw");
            if (flags.Count == 0) flags.Add("Inspect pacing, sync waits and individual spikes in Unity Profiler");
            return string.Join(" | ", flags);
        }

        // Ideal aspect-preserving resize. Does not simulate platform-specific rounding.
        public static long RgbaBytes(int width, int height, int cap, bool mipmaps)
        {
            return BlockBytes(width, height, cap, mipmaps, 1, 4);
        }

        public static long BlockBytes(int width, int height, int cap, bool mipmaps, int block, int bytes)
        {
            if (block < 1 || bytes < 1) throw new ArgumentException("Invalid block layout");
            if (width <= 0 || height <= 0 || cap <= 0) throw new ArgumentException("Invalid size");
            double scale = Math.Min(1d, (double)cap / Math.Max(width, height));
            int w = Math.Max(1, (int)Math.Round(width * scale));
            int h = Math.Max(1, (int)Math.Round(height * scale));
            long sum = 0;
            while (true)
            {
                long columns = 1L + (w - 1) / block;
                long rows = 1L + (h - 1) / block;
                sum = checked(sum + columns * rows * bytes);
                if (!mipmaps || (w == 1 && h == 1)) return sum;
                w = Math.Max(1, w / 2);
                h = Math.Max(1, h / 2);
            }
        }

        public static string MiB(long bytes)
        {
            return (bytes / 1048576d).ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static string Csv(string value)
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
