using UnityEngine;

namespace ColorFusion.UI
{
    public class PulsingButton : MonoBehaviour
    {
        [SerializeField] private float _pulseSpeed = 2.4f;
        [SerializeField] private float _scaleAmount = 0.045f;

        private Vector3 _baseScale;

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (_baseScale == Vector3.zero) _baseScale = Vector3.one;
        }

        private void OnEnable()
        {
            if (_baseScale != Vector3.zero) transform.localScale = _baseScale;
        }

        private void Update()
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * _pulseSpeed) * _scaleAmount;
            transform.localScale = _baseScale * s;
        }
    }
}
