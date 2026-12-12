using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ColorFusion.UI
{
    /// <summary>
    /// Smoothly animates modal overlays open (fade + ease-out-back scale) and closed.
    /// Supports both component usage (Open/Close) and static ModalAnimator.Show/Hide.
    /// </summary>
    public class ModalAnimator : MonoBehaviour
    {
        public CanvasGroup OverlayGroup;
        public RectTransform CardTransform;
        public float OpenDuration = 0.20f;
        public float CloseDuration = 0.12f;

        private Coroutine _routine;
        private static readonly Dictionary<GameObject, Coroutine> ActiveCoroutines = new Dictionary<GameObject, Coroutine>();

        public static void Show(MonoBehaviour host, GameObject modal, string cardChildName = "Dialog")
        {
            if (modal == null) return;

            var comp = modal.GetComponent<ModalAnimator>();
            if (comp != null)
            {
                comp.Open();
                return;
            }

            modal.SetActive(true);
            if (host == null || !host.gameObject.activeInHierarchy) return;

            if (ActiveCoroutines.TryGetValue(modal, out Coroutine running) && running != null)
            {
                host.StopCoroutine(running);
            }

            Transform card = modal.transform.Find(cardChildName);
            ActiveCoroutines[modal] = host.StartCoroutine(AnimateShowRoutine(modal, card));
        }

        public static void Hide(MonoBehaviour host, GameObject modal, string cardChildName = "Dialog")
        {
            if (modal == null || !modal.activeSelf) return;

            var comp = modal.GetComponent<ModalAnimator>();
            if (comp != null)
            {
                comp.Close();
                return;
            }

            if (host == null || !host.gameObject.activeInHierarchy || !modal.activeInHierarchy)
            {
                modal.SetActive(false);
                return;
            }

            if (ActiveCoroutines.TryGetValue(modal, out Coroutine running) && running != null)
            {
                host.StopCoroutine(running);
            }

            Transform card = modal.transform.Find(cardChildName);
            ActiveCoroutines[modal] = host.StartCoroutine(AnimateHideRoutine(modal, card));
        }

        public void Open()
        {
            gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(OpenRoutine());
        }

        public void Close()
        {
            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(CloseRoutine());
        }

        private IEnumerator OpenRoutine()
        {
            if (OverlayGroup != null)
            {
                OverlayGroup.alpha = 0f;
                OverlayGroup.interactable = true;
                OverlayGroup.blocksRaycasts = true;
            }
            if (CardTransform != null) CardTransform.localScale = Vector3.one * 0.88f;

            float elapsed = 0f;
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;

            while (elapsed < OpenDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / OpenDuration);
                if (OverlayGroup != null) OverlayGroup.alpha = Mathf.Clamp01(t * 1.4f);

                if (CardTransform != null)
                {
                    float u = t - 1f;
                    float overshoot = 1f + c3 * u * u * u + c1 * u * u;
                    float s = Mathf.LerpUnclamped(0.88f, 1f, overshoot);
                    CardTransform.localScale = Vector3.one * s;
                }
                yield return null;
            }

            if (OverlayGroup != null) OverlayGroup.alpha = 1f;
            if (CardTransform != null) CardTransform.localScale = Vector3.one;
            _routine = null;
        }

        private IEnumerator CloseRoutine()
        {
            if (OverlayGroup != null)
            {
                OverlayGroup.interactable = false;
                OverlayGroup.blocksRaycasts = false;
            }

            float elapsed = 0f;
            while (elapsed < CloseDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / CloseDuration);
                if (OverlayGroup != null) OverlayGroup.alpha = 1f - t;
                if (CardTransform != null)
                    CardTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, t);
                yield return null;
            }

            if (OverlayGroup != null) OverlayGroup.alpha = 0f;
            gameObject.SetActive(false);
            _routine = null;
        }

        private static IEnumerator AnimateShowRoutine(GameObject modal, Transform card)
        {
            CanvasGroup cg = modal.GetComponent<CanvasGroup>();
            if (cg == null) cg = modal.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            if (card != null) card.localScale = new Vector3(0.88f, 0.88f, 1f);

            const float duration = 0.20f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (modal == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                cg.alpha = 1f - Mathf.Pow(1f - t, 2f);
                if (card != null)
                {
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    float tm1 = t - 1f;
                    float back = 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
                    float s = Mathf.LerpUnclamped(0.88f, 1.0f, back);
                    card.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            if (modal != null)
            {
                cg.alpha = 1f;
                if (card != null) card.localScale = Vector3.one;
                ActiveCoroutines.Remove(modal);
            }
        }

        private static IEnumerator AnimateHideRoutine(GameObject modal, Transform card)
        {
            CanvasGroup cg = modal.GetComponent<CanvasGroup>();
            if (cg == null) cg = modal.AddComponent<CanvasGroup>();
            const float duration = 0.12f;
            float elapsed = 0f;
            float startAlpha = cg.alpha;

            while (elapsed < duration)
            {
                if (modal == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                cg.alpha = Mathf.Lerp(startAlpha, 0f, t);
                if (card != null)
                {
                    float s = Mathf.Lerp(1f, 0.92f, t);
                    card.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            if (modal != null)
            {
                cg.alpha = 0f;
                modal.SetActive(false);
                ActiveCoroutines.Remove(modal);
            }
        }
    }
}
