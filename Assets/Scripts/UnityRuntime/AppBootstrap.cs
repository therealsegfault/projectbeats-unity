// Assets/Scripts/UnityRuntime/AppBootstrap.cs
// Auto-creates a minimal UI + controller objects at runtime if the scene is empty.
// This keeps the repo usable even if Unity regenerates scene YAML across versions.

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectBeats.UnityRuntime
{
    public sealed class AppBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureScene()
        {
            if (Object.FindAnyObjectByType<GameController>() != null) return;

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var app = new GameObject("App");
            var detector = app.AddComponent<BeatDetector>();
            var ctrl = app.AddComponent<GameController>();

            var audio = app.AddComponent<AudioSource>();
            ctrl.audioSource = audio;
            ctrl.beatDetector = detector;

            var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            // Loading panel
            var loadingPanel = CreatePanel(canvasGO.transform, "LoadingPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 180));
            var cg = loadingPanel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var sliderGO = new GameObject("LoadingSlider", typeof(Slider));
            sliderGO.transform.SetParent(loadingPanel.transform, false);
            var slider = sliderGO.GetComponent<Slider>();
            var rtS = sliderGO.GetComponent<RectTransform>();
            rtS.anchorMin = new Vector2(0.1f, 0.3f);
            rtS.anchorMax = new Vector2(0.9f, 0.5f);
            rtS.offsetMin = rtS.offsetMax = Vector2.zero;

            var status = CreateTMP(loadingPanel.transform, "LoadingText", "Idle", 28);
            var rtT = status.GetComponent<RectTransform>();
            rtT.anchorMin = new Vector2(0.1f, 0.55f);
            rtT.anchorMax = new Vector2(0.9f, 0.9f);
            rtT.offsetMin = rtT.offsetMax = Vector2.zero;

            var loadingUI = loadingPanel.AddComponent<LoadingUI>();
            loadingUI.group = cg;
            loadingUI.slider = slider;
            loadingUI.status = status;

            ctrl.loadingUI = loadingUI;

            // HUD
            var hud = CreatePanel(canvasGO.transform, "HUD", new Vector2(0, 1), new Vector2(0, 1), new Vector2(420, 160));
            hud.GetComponent<Image>().color = new Color(0,0,0,0.3f);

            var scoreText = CreateTMP(hud.transform, "ScoreText", "Score: 0", 30);
            scoreText.rectTransform.anchorMin = new Vector2(0.05f, 0.55f);
            scoreText.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            scoreText.rectTransform.offsetMin = scoreText.rectTransform.offsetMax = Vector2.zero;

            var comboText = CreateTMP(hud.transform, "ComboText", "Combo: 0", 30);
            comboText.rectTransform.anchorMin = new Vector2(0.05f, 0.25f);
            comboText.rectTransform.anchorMax = new Vector2(0.95f, 0.55f);
            comboText.rectTransform.offsetMin = comboText.rectTransform.offsetMax = Vector2.zero;

            var judgeText = CreateTMP(hud.transform, "JudgeText", "Judge:", 30);
            judgeText.rectTransform.anchorMin = new Vector2(0.05f, 0.0f);
            judgeText.rectTransform.anchorMax = new Vector2(0.95f, 0.25f);
            judgeText.rectTransform.offsetMin = judgeText.rectTransform.offsetMax = Vector2.zero;

            ctrl.scoreText = scoreText;
            ctrl.comboText = comboText;
            ctrl.judgeText = judgeText;

            // Input panel
            var input = CreatePanel(canvasGO.transform, "InputPanel", new Vector2(1, 0), new Vector2(1, 0), new Vector2(620, 220));
            input.GetComponent<Image>().color = new Color(0,0,0,0.35f);

            var urlLabel = CreateTMP(input.transform, "UrlLabel", "Audio URL:", 24);
            urlLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.70f);
            urlLabel.rectTransform.anchorMax = new Vector2(0.25f, 0.92f);
            urlLabel.rectTransform.offsetMin = urlLabel.rectTransform.offsetMax = Vector2.zero;

            var urlField = CreateTMPInput(input.transform, "UrlField");
            urlField.text = "";
            urlField.textComponent.enableWordWrapping = false;
            urlField.GetComponent<RectTransform>().anchorMin = new Vector2(0.25f, 0.72f);
            urlField.GetComponent<RectTransform>().anchorMax = new Vector2(0.95f, 0.90f);
            urlField.GetComponent<RectTransform>().offsetMin = urlField.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var bpmLabel = CreateTMP(input.transform, "BpmLabel", "BPM:", 24);
            bpmLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.40f);
            bpmLabel.rectTransform.anchorMax = new Vector2(0.25f, 0.62f);
            bpmLabel.rectTransform.offsetMin = bpmLabel.rectTransform.offsetMax = Vector2.zero;

            var bpmField = CreateTMPInput(input.transform, "BpmField");
            bpmField.text = "120";
            bpmField.textComponent.enableWordWrapping = false;
            bpmField.GetComponent<RectTransform>().anchorMin = new Vector2(0.25f, 0.42f);
            bpmField.GetComponent<RectTransform>().anchorMax = new Vector2(0.45f, 0.60f);
            bpmField.GetComponent<RectTransform>().offsetMin = bpmField.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var startBtn = CreateButton(input.transform, "StartButton", "Start");
            var rtB = startBtn.GetComponent<RectTransform>();
            rtB.anchorMin = new Vector2(0.55f, 0.15f);
            rtB.anchorMax = new Vector2(0.95f, 0.35f);
            rtB.offsetMin = rtB.offsetMax = Vector2.zero;

            startBtn.onClick.AddListener(ctrl.StartFromUI);

            ctrl.urlField = urlField;
            ctrl.bpmField = bpmField;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(0,0,0,0.25f);
            return go;
        }

        private static TMP_Text CreateTMP(Transform parent, string name, string text, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Left;
            return tmp;
        }

        private static TMP_InputField CreateTMPInput(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(1,1,1,0.08f);

            var input = go.AddComponent<TMP_InputField>();

            var textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(go.transform, false);
            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 24;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.text = "";

            var rtT = textGO.GetComponent<RectTransform>();
            rtT.anchorMin = new Vector2(0.03f, 0.15f);
            rtT.anchorMax = new Vector2(0.97f, 0.85f);
            rtT.offsetMin = rtT.offsetMax = Vector2.zero;

            input.textComponent = tmp;

            return input;
        }

        private static Button CreateButton(Transform parent, string name, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.15f,0.45f,0.95f,0.6f);
            var btn = go.GetComponent<Button>();

            var text = CreateTMP(go.transform, "Label", label, 28);
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.anchorMin = new Vector2(0,0);
            text.rectTransform.anchorMax = new Vector2(1,1);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;

            return btn;
        }
    }
}
