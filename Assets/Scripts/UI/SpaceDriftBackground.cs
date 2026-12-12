using UnityEngine;

namespace ColorFusion.UI
{
    /// <summary>
    /// Animates subtle vertical drift across two tiled star/bokeh layers.
    /// </summary>
    public class SpaceDriftBackground : MonoBehaviour
    {
        public float DriftSpeed = 12f;
        public RectTransform StarsLayer1;
        public RectTransform StarsLayer2;
        public float LayerHeight = 1920f;

        private void Update()
        {
            float delta = DriftSpeed * Time.unscaledDeltaTime;

            if (StarsLayer1 != null)
            {
                Vector2 pos = StarsLayer1.anchoredPosition;
                pos.y -= delta;
                if (pos.y <= -LayerHeight) pos.y += LayerHeight * 2f;
                StarsLayer1.anchoredPosition = pos;
            }

            if (StarsLayer2 != null)
            {
                Vector2 pos = StarsLayer2.anchoredPosition;
                pos.y -= delta;
                if (pos.y <= -LayerHeight) pos.y += LayerHeight * 2f;
                StarsLayer2.anchoredPosition = pos;
            }
        }
    }
}
