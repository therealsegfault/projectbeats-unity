// Assets/Scripts/UnityRuntime/LoadingUI.cs
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectBeats.UnityRuntime
{
    public sealed class LoadingUI : MonoBehaviour
    {
        public CanvasGroup group;
        public Slider slider;
        public TMP_Text status;

        private void Reset()
        {
            group = GetComponentInChildren<CanvasGroup>();
            slider = GetComponentInChildren<Slider>();
            status = GetComponentInChildren<TMP_Text>();
        }

        public void Show(string message)
        {
            if (group) { group.alpha = 1f; group.blocksRaycasts = true; group.interactable = true; }
            if (status) status.text = message;
            SetProgress(0f);
        }

        public void Hide()
        {
            if (group) { group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false; }
        }

        public void SetProgress(float p)
        {
            if (slider) slider.value = Mathf.Clamp01(p);
        }

        public void SetStatus(string message)
        {
            if (status) status.text = message;
        }
    }
}
