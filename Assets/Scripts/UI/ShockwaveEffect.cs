using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ColorFusion.UI
{
    /// <summary>
    /// Expanding radial shockwave ring for Supernova blasts and Master merges.
    /// </summary>
    public class ShockwaveEffect : MonoBehaviour
    {
        public Image RingImage;

        public void Play(Vector2 anchoredPos, Color color, float maxScale = 3.2f, float duration = 0.36f)
        {
            var rt = GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.localScale = Vector3.one * 0.4f;
            if (RingImage != null) RingImage.color = color;
            StartCoroutine(AnimateRoutine(color, maxScale, duration));
        }

        private IEnumerator AnimateRoutine(Color baseColor, float maxScale, float duration)
        {
            var rt = GetComponent<RectTransform>();
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                rt.localScale = Vector3.one * Mathf.Lerp(0.4f, maxScale, ease);

                if (RingImage != null)
                {
                    Color c = baseColor;
                    c.a = baseColor.a * (1f - t);
                    RingImage.color = c;
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
