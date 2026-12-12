using UnityEngine;
using UnityEngine.UI;

namespace ColorFusion.UI
{
    /// <summary>
    /// Automatically applies the active ColorFusionTheme color role to a Graphic or Camera
    /// at startup, on enable, and whenever the user switches System/Light/Dark theme.
    /// </summary>
    public class ThemedGraphic : MonoBehaviour
    {
        [SerializeField] private ThemeRole _role;
        private Graphic _graphic;
        private Camera _camera;

        public static void Attach(GameObject go, ThemeRole role)
        {
            if (go == null) return;
            var tg = go.GetComponent<ThemedGraphic>();
            if (tg == null) tg = go.AddComponent<ThemedGraphic>();
            tg._role = role;
        }

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            _camera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            ColorFusionTheme.OnThemeChanged += Apply;
            Apply();
        }

        private void OnDisable()
        {
            ColorFusionTheme.OnThemeChanged -= Apply;
        }

        public void Apply()
        {
            if (_graphic == null) _graphic = GetComponent<Graphic>();
            if (_camera == null) _camera = GetComponent<Camera>();
            Color c = ColorFusionTheme.GetColor(_role);
            if (_graphic != null)
            {
                c.a = _graphic.color.a > 0.01f && _role == ThemeRole.Scrim
                    ? c.a
                    : (_graphic.color.a < 0.99f && _role != ThemeRole.Scrim ? _graphic.color.a : c.a);
                _graphic.color = c;
            }
            if (_camera != null)
            {
                _camera.backgroundColor = c;
            }
        }
    }
}
