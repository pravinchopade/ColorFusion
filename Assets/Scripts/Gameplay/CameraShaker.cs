using System.Collections;
using UnityEngine;

namespace ColorFusion.Gameplay
{
    public class CameraShaker : MonoBehaviour
    {
        private RectTransform _target;
        private Vector2 _originalPos;
        private Coroutine _shakeRoutine;

        public void SetTarget(RectTransform target)
        {
            _target = target;
            _originalPos = target != null ? target.anchoredPosition : Vector2.zero;
        }

        public void Shake(float intensity = 14f, float duration = 0.25f)
        {
            if (_target == null) return;
            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ShakeCoroutine(intensity, duration));
        }

        private IEnumerator ShakeCoroutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float decay = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 offset = Random.insideUnitCircle * (intensity * decay);
                _target.anchoredPosition = _originalPos + offset;
                yield return null;
            }
            _target.anchoredPosition = _originalPos;
            _shakeRoutine = null;
        }
    }
}
