using System.Collections;
using UnityEngine;
using TMPro;

namespace ColorFusion.Gameplay
{
    /// <summary>
    /// Floating score & combo popup that drifts upward and fades out.
    /// </summary>
    public class FloatingPopup : MonoBehaviour
    {
        public TextMeshProUGUI PopupText;
        public CanvasGroup CanvasGroup;

        public void Show(string text, Color color, Vector2 startAnchoredPos, float scale = 1f)
        {
            var rect = GetComponent<RectTransform>();
            rect.anchoredPosition = startAnchoredPos;
            rect.localScale = Vector3.one * scale;

            if (PopupText != null)
            {
                PopupText.text = text;
                PopupText.color = color;
            }

            if (CanvasGroup != null)
            {
                CanvasGroup.alpha = 1f;
            }

            StartCoroutine(AnimateRoutine(startAnchoredPos, scale));
        }

        private IEnumerator AnimateRoutine(Vector2 startPos, float baseScale)
        {
            var rect = GetComponent<RectTransform>();
            float duration = 0.85f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);

                rect.anchoredPosition = startPos + new Vector2(0f, 36f * ease);
                float pop = t < 0.2f ? Mathf.Lerp(0.6f, 1.15f, t / 0.2f) : Mathf.Lerp(1.15f, 1f, (t - 0.2f) / 0.8f);
                rect.localScale = Vector3.one * (baseScale * pop);

                if (CanvasGroup != null && t > 0.45f)
                {
                    CanvasGroup.alpha = 1f - ((t - 0.45f) / 0.55f);
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
