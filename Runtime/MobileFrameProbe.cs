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
        private bool skip, paused, unfocused, hasTimings;
        private int target, duration;

        private void OnEnable()
        {
            paused = false;
            unfocused = !Application.isFocused;
            Restart();
        }
        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (!paused && !unfocused && isActiveAndEnabled) Restart();
        }
        private void OnApplicationFocus(bool focus)
        {
            unfocused = !focus;
            if (focus && !paused && isActiveAndEnabled) Restart();
        }

        private void Restart()
        {
            target = Mathf.Clamp(targetFps, 15, 240);
            duration = Mathf.Clamp(captureSeconds, 1, 120);
            start = Time.realtimeSinceStartupAsDouble + Mathf.Clamp(warmupSeconds, 0, 60);
            hasTimings = FrameTimingManager.IsFeatureEnabled();
            skip = true;
            lastTimestamp = 0;
            foreach (var list in new[] { frames, main, render, gpu })
            {
                list.Clear();
                list.Capacity = System.Math.Max(list.Capacity, 240 * duration);
            }
        }

        private static void Add(List<double> values, double ms)
        {
            if (ms > 0 && !double.IsInfinity(ms)) values.Add(ms);
        }

        private double P95(List<double> values)
        {
            return values.Count == 0 ? 0 : Metrics.Measure(values, target).P95;
        }

        private static string Reading(List<double> list, double ms)
        {
            return list.Count == 0 ? "n/a" : ms.ToString("F2", CultureInfo.InvariantCulture) + " ms (n=" + list.Count + ")";
        }

        private void Update()
        {
            if (paused || unfocused) return;
            double elapsed = Time.realtimeSinceStartupAsDouble - start;
            if (elapsed < 0) return;
            if (hasTimings) FrameTimingManager.CaptureFrameTimings();
            if (skip) { skip = false; return; }
            Add(frames, Time.unscaledDeltaTime * 1000d);
            if (hasTimings && FrameTimingManager.GetLatestTimings(1, timing) > 0)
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
            if (elapsed < duration) return;
            if (frames.Count == 0)
            {
                enabled = false;
                Debug.LogWarning("[MobileOptimizer] No valid Update intervals. Repeat the capture.");
                return;
            }
            enabled = false;

            var r = Metrics.Measure(frames, target);
            double m = P95(main), t = P95(render), g = P95(gpu);
            bool mainOk = Metrics.HasCoverage(main.Count, frames.Count);
            bool renderOk = Metrics.HasCoverage(render.Count, frames.Count);
            bool gpuOk = Metrics.HasCoverage(gpu.Count, frames.Count);
            string hint = mainOk || renderOk || gpuOk
                ? Metrics.Hint(mainOk ? m : 0, renderOk ? t : 0, gpuOk ? g : 0, target)
                : "Too few CPU/GPU timings. Check Frame Timing Stats and profile on device.";
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[MobileOptimizer] {0} | {1}x{2} | target {3} | {4} frames | {5:F1} FPS | " +
                "p95 {6:F2} ms | p99 {7:F2} ms | worst {8:F2} ms (#{14}) | above budget {9:P1} | >2x budget {15}\n" +
                "Timing p95: main minus present {10}, render {11}, GPU {12}\n{13}",
                Application.platform, Screen.width, Screen.height, target, frames.Count, r.Fps,
                r.P95, r.P99, r.Worst, (double)r.OverBudget / frames.Count, Reading(main, m),
                Reading(render, t), Reading(gpu, g), hint, r.WorstFrame, r.OverDoubleBudget), this);
        }
#endif
    }
}
