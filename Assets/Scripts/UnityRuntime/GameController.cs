// Assets/Scripts/UnityRuntime/GameController.cs
// Minimal playable controller:
// - URL + BPM input (placeholder "YT stream import")
// - loading bar while downloading + analyzing (before playback)
// - DSP time base (stable timing)
// - Keyboard WASD + touch/mouse

using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

using ProjectBeats.Core;

namespace ProjectBeats.UnityRuntime
{
    public sealed class GameController : MonoBehaviour
    {
        [Header("References")]
        public BeatDetector beatDetector;
        public LoadingUI loadingUI;

        [Header("Audio")]
        public AudioSource audioSource;

        [Header("HUD")]
        public TMP_Text scoreText;
        public TMP_Text comboText;
        public TMP_Text judgeText;

        [Header("Song Input (placeholder 'YT stream import')")]
        public TMP_InputField urlField;
        public TMP_InputField bpmField;

        [Header("Difficulty")]
        public Difficulty difficulty = Difficulty.Normal;

        private EngineCore _engine = new EngineCore(laneCount: 4);
        private double _dspStart;
        private bool _isPlaying;

        private void Awake()
        {
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();

            _engine.SetDifficulty(difficulty);
            _engine.OnJudge += HandleJudge;

            UpdateHud(0, 0, "");
        }

        public void StartFromUI()
        {
            if (_isPlaying) return;

            string url = urlField ? (urlField.text ?? "").Trim() : "";
            float bpm = ParseBpm();

            if (string.IsNullOrWhiteSpace(url))
            {
                SetJudge("No URL");
                return;
            }

            StartCoroutine(LoadAnalyzeAndStart(url, bpm));
        }

        private float ParseBpm()
        {
            if (!bpmField) return 0f;
            if (float.TryParse(bpmField.text, out var bpm)) return bpm;
            return 0f;
        }

        private IEnumerator LoadAnalyzeAndStart(string url, float bpm)
        {
            if (!beatDetector)
            {
                SetJudge("BeatDetector missing");
                yield break;
            }

            loadingUI?.Show("Loading audio…");

            yield return beatDetector.LoadAndAnalyze(
                url,
                bpm,
                onProgress: p => loadingUI?.SetProgress(p),
                onDone: (clip, beatTimes) =>
                {
                    loadingUI?.SetStatus("Building chart…");
                    BuildAndStart(clip, bpm, beatTimes);
                },
                onError: err =>
                {
                    loadingUI?.SetStatus(err);
                    SetJudge(err);
                    Invoke(nameof(HideLoader), 1.2f);
                }
            );
        }

        private void HideLoader()
        {
            loadingUI?.Hide();
        }

        private void BuildAndStart(AudioClip clip, float bpm, List<double> beatTimes)
        {
            if (bpm <= 0f)
            {
                SetJudge("No BPM available for chart engine");
                HideLoader();
                return;
            }

            var cfg = new EngineConfig
            {
                LaneCount = 4,
                Difficulty = difficulty,
                Seed = StableSeedFromUrl(urlField ? urlField.text : "song"),
                Bpm = bpm
            };

            Chart chart = AutoChartGenerator.GenerateFromBeatTimes(beatTimes, cfg);
            _engine.LoadChart(chart);

            audioSource.Stop();
            audioSource.clip = clip;
            audioSource.Play();

            _dspStart = AudioSettings.dspTime;
            _isPlaying = true;

            loadingUI?.Hide();
            SetJudge("GO");
        }

        private static int StableSeedFromUrl(string? url)
        {
            unchecked
            {
                int h = 23;
                if (string.IsNullOrEmpty(url)) return 1337;
                for (int i = 0; i < url.Length; i++) h = h * 31 + url[i];
                return h;
            }
        }

        private double NowSongTime()
        {
            return AudioSettings.dspTime - _dspStart;
        }

        private void Update()
        {
            if (!_isPlaying) return;

            double t = NowSongTime();
            _engine.Update(t);

            if (Input.GetKeyDown(KeyCode.W)) _engine.TryJudgeLane(0, t);
            if (Input.GetKeyDown(KeyCode.A)) _engine.TryJudgeLane(1, t);
            if (Input.GetKeyDown(KeyCode.S)) _engine.TryJudgeLane(2, t);
            if (Input.GetKeyDown(KeyCode.D)) _engine.TryJudgeLane(3, t);

            if (Input.GetMouseButtonDown(0))
            {
                if (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject())
                    _engine.TryJudgeNearest(t);
            }

            if (audioSource.clip && !audioSource.isPlaying && t > audioSource.clip.length - 0.05f)
            {
                _isPlaying = false;
                SetJudge("END");
            }
        }

        private void HandleJudge(JudgementLabel label, int lane, int deltaScore, int combo)
        {
            UpdateHud(_engine.Score, _engine.Combo, label.ToString());
        }

        private void UpdateHud(int score, int combo, string judge)
        {
            if (scoreText) scoreText.text = $"Score: {score}";
            if (comboText) comboText.text = $"Combo: {combo}";
            if (judgeText) judgeText.text = $"Judge: {judge}";
        }

        private void SetJudge(string msg)
        {
            if (judgeText) judgeText.text = $"Judge: {msg}";
        }
    }
}
