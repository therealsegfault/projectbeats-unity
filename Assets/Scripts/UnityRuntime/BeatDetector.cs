// Assets/Scripts/UnityRuntime/BeatDetector.cs
// Runtime beat detection (energy peaks) roughly matching your JS prepareAutoChart().
// JS anchor: prepareAutoChart() energy RMS with frame=1024 hop=512, threshold=mean*1.25, minGap=0.23.
//
// Before-playback analysis (requested) with progress callbacks for a loading bar.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace ProjectBeats.UnityRuntime
{
    public sealed class BeatDetector : MonoBehaviour
    {
        [Header("Analysis Settings (match JS defaults)")]
        public int frameSize = 1024;
        public int hopSize = 512;
        public float thresholdMultiplier = 1.25f;
        public float minGapSeconds = 0.23f;

        [Header("Web request")]
        public int timeoutSeconds = 30;

        public IEnumerator LoadAndAnalyze(
            string url,
            float bpm,
            Action<float>? onProgress,
            Action<AudioClip, List<double>> onDone,
            Action<string> onError)
        {
            if (bpm <= 0f)
            {
                onError("No BPM available for chart engine");
                yield break;
            }

            using var req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.UNKNOWN);
            req.timeout = timeoutSeconds;

            var op = req.SendWebRequest();
            while (!op.isDone)
            {
                onProgress?.Invoke(Mathf.Clamp01(op.progress * 0.6f));
                yield return null;
            }

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError($"Audio load failed: {req.error}");
                yield break;
            }

            var clip = DownloadHandlerAudioClip.GetContent(req);
            if (clip == null || clip.samples <= 0)
            {
                onError("Audio load failed: empty clip");
                yield break;
            }

            yield return AnalyzeClip(clip, bpm, p => onProgress?.Invoke(0.6f + p * 0.4f), onDone, onError);
        }

        private IEnumerator AnalyzeClip(
            AudioClip clip,
            float bpm,
            Action<float>? onProgress,
            Action<AudioClip, List<double>> onDone,
            Action<string> onError)
        {
            try
            {
                int channels = clip.channels;
                int totalSamples = clip.samples;

                const int chunk = 4096;
                var mono = new float[totalSamples];
                var buf = new float[chunk * channels];

                int pos = 0;
                while (pos < totalSamples)
                {
                    int take = Mathf.Min(chunk, totalSamples - pos);
                    if (buf.Length < take * channels) buf = new float[take * channels];

                    if (!clip.GetData(buf, pos))
                    {
                        onError("Audio analysis failed: GetData returned false");
                        yield break;
                    }

                    for (int i = 0; i < take; i++)
                    {
                        float sum = 0f;
                        int baseIdx = i * channels;
                        for (int c = 0; c < channels; c++) sum += buf[baseIdx + c];
                        mono[pos + i] = sum / channels;
                    }

                    pos += take;

                    if ((pos & 0x7FFF) == 0)
                    {
                        onProgress?.Invoke(Mathf.Clamp01((float)pos / totalSamples) * 0.25f);
                        yield return null;
                    }
                }

                int sr = clip.frequency;

                var energies = new List<float>(Mathf.Max(1, (totalSamples - frameSize) / Mathf.Max(1, hopSize)));
                for (int i = 0; i + frameSize < mono.Length; i += hopSize)
                {
                    double sumSq = 0;
                    for (int j = 0; j < frameSize; j++)
                    {
                        float v = mono[i + j];
                        sumSq += v * v;
                    }
                    float rms = (float)Math.Sqrt(sumSq / frameSize);
                    energies.Add(rms);

                    if ((energies.Count & 0x3FF) == 0)
                    {
                        onProgress?.Invoke(0.25f + Mathf.Clamp01((float)i / mono.Length) * 0.55f);
                        yield return null;
                    }
                }

                if (energies.Count < 3)
                {
                    onError("Audio analysis failed: too few frames");
                    yield break;
                }

                double mean = 0;
                for (int i = 0; i < energies.Count; i++) mean += energies[i];
                mean /= energies.Count;

                double threshold = mean * thresholdMultiplier;

                var beatTimes = new List<double>(256);
                double lastBeat = -999;
                for (int i = 1; i < energies.Count - 1; i++)
                {
                    float e = energies[i];
                    if (e > threshold && e > energies[i - 1] && e > energies[i + 1])
                    {
                        double t = (double)(i * hopSize) / sr;
                        if (t - lastBeat >= minGapSeconds)
                        {
                            beatTimes.Add(t);
                            lastBeat = t;
                        }
                    }

                    if ((i & 0x7FF) == 0)
                    {
                        onProgress?.Invoke(0.8f + Mathf.Clamp01((float)i / energies.Count) * 0.2f);
                        yield return null;
                    }
                }

                if (beatTimes.Count < 8)
                {
                    beatTimes.Clear();
                    float beat = 60f / bpm;
                    double dur = clip.length;
                    for (double t = 0; t < dur; t += beat) beatTimes.Add(t);
                }

                beatTimes.Sort();
                onProgress?.Invoke(1f);
                onDone(clip, beatTimes);
            }
            catch (Exception ex)
            {
                onError("Audio analysis exception: " + ex.Message);
            }
        }
    }
}
