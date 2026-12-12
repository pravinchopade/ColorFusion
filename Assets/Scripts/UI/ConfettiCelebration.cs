using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ColorFusion.UI
{
    public class ConfettiCelebration : MonoBehaviour
    {
        public static ConfettiCelebration Instance { get; private set; }

        private readonly Color[] _confettiColors =
        {
            new Color(0.94f, 0.28f, 0.44f, 1f), // Red
            new Color(1.00f, 0.82f, 0.40f, 1f), // Yellow
            new Color(0.07f, 0.54f, 0.70f, 1f), // Blue
            new Color(0.97f, 0.50f, 0.00f, 1f), // Orange
            new Color(0.02f, 0.84f, 0.63f, 1f), // Green
            new Color(0.51f, 0.22f, 0.93f, 1f), // Purple
            new Color(1.00f, 0.72f, 0.01f, 1f), // Gold
        };

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); }
        }

        public void PlayCelebration(int count = 48)
        {
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(SpawnConfettiBurstOn(transform, count));
                return;
            }

            Canvas rootCanvas = GetComponentInParent<Canvas>(true);
            if (rootCanvas != null && rootCanvas.gameObject.activeInHierarchy)
            {
                foreach (var mb in rootCanvas.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.isActiveAndEnabled)
                    {
                        mb.StartCoroutine(SpawnConfettiBurstOn(rootCanvas.transform, count));
                        return;
                    }
                }
            }
        }

        private IEnumerator SpawnConfettiBurstOn(Transform targetParent, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (targetParent == null) yield break;
                SpawnPiece(targetParent);
                if (i % 8 == 0) yield return new WaitForSecondsRealtime(0.03f);
            }
        }

        private void SpawnPiece(Transform targetParent)
        {
            var go = new GameObject("ConfettiPiece");
            go.transform.SetParent(targetParent, false);
            go.transform.SetAsLastSibling();

            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(Random.Range(14f, 22f), Random.Range(10f, 18f));
            rect.anchoredPosition = new Vector2(Random.Range(-480f, 480f), Random.Range(600f, 950f));

            var img = go.AddComponent<Image>();
            img.color = _confettiColors[Random.Range(0, _confettiColors.Length)];
            img.raycastTarget = false;

            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(ConfettiFallRoutine(rect, img));
            }
            else if (targetParent != null)
            {
                foreach (var mb in targetParent.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.isActiveAndEnabled)
                    {
                        mb.StartCoroutine(ConfettiFallRoutine(rect, img));
                        return;
                    }
                }
                Destroy(go);
            }
        }

        private IEnumerator ConfettiFallRoutine(RectTransform rect, Image img)
        {
            float duration = Random.Range(1.6f, 2.4f);
            float elapsed = 0f;
            Vector2 startPos = rect.anchoredPosition;
            float fallDist = Random.Range(1400f, 1800f);
            float driftX = Random.Range(-120f, 120f);
            float spinSpeed = Random.Range(-360f, 360f);

            while (elapsed < duration)
            {
                if (rect == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;

                float currentY = startPos.y - fallDist * (t * (2f - t));
                float currentX = startPos.x + Mathf.Sin(t * Mathf.PI * 3f) * driftX;

                rect.anchoredPosition = new Vector2(currentX, currentY);
                rect.localRotation = Quaternion.Euler(0, 0, elapsed * spinSpeed);

                if (t >= 0.75f && img != null)
                {
                    Color c = img.color;
                    c.a = Mathf.Lerp(1f, 0f, (t - 0.75f) / 0.25f);
                    img.color = c;
                }

                yield return null;
            }

            if (rect != null) Destroy(rect.gameObject);
        }
    }
}
