using System.Collections;
using UnityEngine;
using TMPro;

namespace ColorFusion.UI
{
    public class ExitToast : MonoBehaviour
    {
        public static ExitToast Instance { get; private set; }

        public CanvasGroup CanvasGroup;
        public TextMeshProUGUI MessageText;

        private Coroutine _routine;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (CanvasGroup == null) CanvasGroup = GetComponent<CanvasGroup>();
            if (CanvasGroup != null)
            {
                CanvasGroup.alpha = 0f;
                CanvasGroup.interactable = false;
                CanvasGroup.blocksRaycasts = false;
            }
        }

        public void Show(string message = "Press BACK again to exit", float duration = 2.0f)
        {
            if (MessageText != null) MessageText.text = message;
            if (!gameObject.activeInHierarchy)
            {
                if (CanvasGroup != null) CanvasGroup.alpha = 0f;
                return;
            }
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(ToastRoutine(duration));
        }

        private IEnumerator ToastRoutine(float duration)
        {
            if (CanvasGroup == null) yield break;

            float t = 0f;
            while (t < 0.15f)
            {
                t += Time.unscaledDeltaTime;
                CanvasGroup.alpha = Mathf.Clamp01(t / 0.15f);
                yield return null;
            }
            CanvasGroup.alpha = 1f;

            yield return new WaitForSecondsRealtime(duration);

            t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                CanvasGroup.alpha = 1f - Mathf.Clamp01(t / 0.25f);
                yield return null;
            }
            CanvasGroup.alpha = 0f;
            _routine = null;
        }
    }
}
