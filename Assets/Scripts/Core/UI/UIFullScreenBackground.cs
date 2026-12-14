using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>Keep the mask on the full canvas while its sibling controls inherit the safe area.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class UIFullScreenBackground : MonoBehaviour
    {
        [SerializeField] private Vector2 cropAnchor = new Vector2(.5f, .5f);
        public Vector2 CropAnchor { get => cropAnchor; set => cropAnchor = value; }
        private Image _image;
        private RectTransform _rect;

        private void OnEnable()
        {
            Canvas.willRenderCanvases += Refresh;
            Refresh();
        }

        private void OnDisable() { Canvas.willRenderCanvases -= Refresh; }

        public void Refresh()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            if (!_image) _image = GetComponent<Image>();
            CanvasArtwork.Fit(_rect, _image ? _image.sprite : null, cropAnchor);
        }
    }
}
