using UnityEngine;
using System.Collections.Generic;
using System.Globalization;

namespace MobileOptimizer
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Diagnostics/Mobile Frame Probe")]
    public sealed class MobileFrameProbe : MonoBehaviour
    {
        [Range(15, 240)] public int targetFps = 60;
        [Range(0, 60)] public int warmupSeconds = 3;
        [Range(1, 120)] public int captureSeconds = 15;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private readonly List<double> frames = new List<double>();
        private readonly List<double> main = new List<double>();
        private readonly List<double> render = new List<double>();
        private readonly List<double> gpu = new List<double>();
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private double start;
        private ulong lastTimestamp;
        private bool skip;

        private void OnEnable() { Restart(); }
        private void OnApplicationPause(bool paused) { if (!paused && isActiveAndEnabled) Restart(); }
        private void OnApplicationFocus(bool focus) { if (focus && isActiveAndEnabled) Restart(); }

        private void Restart()
        {
            start = Time.realtimeSinceStartupAsDouble + warmupSeconds;
            skip = true;
            lastTimestamp = 0;
            foreach (var list in new[] { frames, main, render, gpu })
            {
                list.Clear();
                list.Capacity = System.Math.Max(list.Capacity, 240 * Mathf.Clamp(captureSeconds, 1, 120));
            }
        }

        private static void Add(List<double> values, double ms)
        {
            if (ms > 0 && !double.IsInfinity(ms)) values.Add(ms);
        }

        private static double P95(List<double> values)
        {
            return values.Count == 0 ? 0 : Metrics.Measure(values, 60).P95;
        }

        private static string Reading(List<double> list, double ms)
        {
            return list.Count == 0 ? "n/a" : ms.ToString("F2", CultureInfo.InvariantCulture) + " ms (n=" + list.Count + ")";
        }

        private void Update()
        {
            double elapsed = Time.realtimeSinceStartupAsDouble - start;
            if (elapsed < 0) return;
            FrameTimingManager.CaptureFrameTimings();
            if (skip) { skip = false; return; }
            Add(frames, Time.unscaledDeltaTime * 1000d);
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                FrameTiming f = timing[0];
                if (f.frameStartTimestamp > lastTimestamp)
                {
                    lastTimestamp = f.frameStartTimestamp;
                    Add(main, f.cpuMainThreadFrameTime - f.cpuMainThreadPresentWaitTime);
                    Add(render, f.cpuRenderThreadFrameTime);
                    Add(gpu, f.gpuFrameTime);
                }
            }
            if (elapsed < captureSeconds || frames.Count == 0) return;
            enabled = false;
            int target = Mathf.Clamp(targetFps, 15, 240);
            var r = Metrics.Measure(frames, target);
            double m = P95(main), t = P95(render), g = P95(gpu);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[MobileOptimizer] {0} | {1}x{2} | target {3} | {4} frames | {5:F1} FPS | " +
                "p95 {6:F2} ms | p99 {7:F2} ms | worst {8:F2} ms | above budget {9:P1}\n" +
                "Timing p95: main minus present {10}, render {11}, GPU {12}\n{13}",
                Application.platform, Screen.width, Screen.height, target, frames.Count, r.Fps,
                r.P95, r.P99, r.Worst, (double)r.OverBudget / frames.Count, Reading(main, m),
                Reading(render, t), Reading(gpu, g), Metrics.Hint(m, t, g, target)), this);
        }
#endif
    }
}
