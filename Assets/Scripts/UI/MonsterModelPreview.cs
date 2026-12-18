using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>One isolated model. Only rigged entries need a continuous camera pass.</summary>
    internal sealed class MonsterModelPreview : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        const int PreviewLayer = 30;
        static readonly Vector3 Origin = new Vector3(-512,0,0);
        RawImage _screen;
        Image _portrait;
        RenderTexture _texture;
        Camera _camera;
        BattleModel _model;
        Vector3 _pivot;
        float _yaw;
        BattleMotion.Action _action;
        float _elapsed;
        string _wanted, _bundle;
        int _session;
        bool _waiting, _dirty;

        internal static MonsterModelPreview Create(Image portrait)
        {
            var garden = portrait.transform.parent.Find("Garden");
            var go = new GameObject("MonsterPreview",typeof(RectTransform),typeof(RawImage));
            go.layer = garden.gameObject.layer;
            go.transform.SetParent(garden,false);
            var preview = go.AddComponent<MonsterModelPreview>();
            preview._portrait = portrait;
            var screen = preview._screen = go.GetComponent<RawImage>();
            screen.enabled = false;
            screen.raycastTarget = true;
            screen.rectTransform.sizeDelta = new Vector2(432,360);
            // Keep the bottom 5% margin below the garden's stone ledge.
            screen.rectTransform.anchoredPosition = new Vector2(0,3.5f);
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(.16f,.055f,.012f,.28f);
            shadow.effectDistance = new Vector2(0,-4);
            return preview;
        }

        internal void Show(string resource)
        {
            string key = BattleModelCatalog.Key(resource);
            if (_wanted == key && _model)
            {
                _portrait.enabled = !_screen.enabled && _portrait.sprite != null;
                return;
            }
            ClearModel();
            _wanted = key;
            Request();
        }

        // Coalesce fast taps. A pending family load may finish after a new selection
        // or after the panel has closed. Only the latest selection may create a model.
        void Request()
        {
            if (_waiting || !ResTable.TryGet(_wanted,out var address) || !address.IsValid) return;
            try
            {
                if (_bundle == address.Bundle)
                {
                    LoadModel();
                    return;
                }
                int session = _session;
                _waiting = true;
                ResLoader.Instance.Preload(new[]{_wanted},() =>
                {
                    if (!this || session != _session || !isActiveAndEnabled)
                    {
                        ResLoader.Instance.ReleaseBundle(address.Bundle);
                        return;
                    }
                    _waiting = false;
                    if (_bundle != null) ResLoader.Instance.ReleaseBundle(_bundle);
                    _bundle = address.Bundle;
                    Request();
                });
            }
            catch (Exception ex) { Failed(ex); }
        }

        void LoadModel()
        {
            var prefab = ResLoader.Instance.Load<GameObject>(_wanted);
            if (!prefab || !prefab.TryGetComponent<BattleModel>(out var source) || source.Parts.Length == 0)
                throw new InvalidOperationException("Missing model " + _wanted);
            if (!_camera) CreateCamera();
            _model = Instantiate(source,Vector3.zero,Quaternion.identity);
            foreach (var part in _model.Parts)
            {
                if (!part || !part.sharedMaterial || !part.sharedMaterial.shader || !part.sharedMaterial.shader.isSupported)
                    throw new InvalidOperationException("Missing preview material for " + _wanted);
                part.gameObject.layer = PreviewLayer;
            }
            // Match the initial facing used to bake the card portraits.
            _yaw = _model.LeftWing && !_model.LeftLeg ? 147 : !_model.Head && _model.Segments.Length == 0 ? 151 : 126;
            _action = BattleMotion.Action.Run;
            _elapsed = 0;
            FrameModel();
            if (!_model.Motion) _model.gameObject.SetActive(false);
            else _model.transform.position = Origin;
            _dirty = true;
        }

        void CreateCamera()
        {
            var descriptor = new RenderTextureDescriptor(576,480,RenderTextureFormat.ARGB32,24)
                { msaaSamples = 4, useMipMap = false };
            descriptor.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
            _texture = new RenderTexture(descriptor) { name = "Monster codex", filterMode = FilterMode.Bilinear };
            _screen.texture = _texture;
            _camera = new GameObject("Monster codex camera").AddComponent<Camera>();
            _camera.enabled = false;
            _camera.targetTexture = _texture;
            _camera.orthographic = true;
            _camera.aspect = (float)_texture.width/_texture.height;
            _camera.nearClipPlane = .01f;
            _camera.farClipPlane = 20;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << PreviewLayer;
            _camera.allowHDR = false;
            _camera.useOcclusionCulling = false;
            _camera.transform.rotation = Quaternion.Euler(15,0,0);
        }

        // Project each part's full circle of motion once. Wings and tails stay in
        // frame without moving the camera or changing magnification during a turn.
        void FrameModel()
        {
            var bounds = _model.Parts[0].bounds;
            foreach (var part in _model.Parts) bounds.Encapsulate(part.bounds);
            _pivot = bounds.center;
            var up = _camera.transform.up;
            float radius = 0, low = float.PositiveInfinity, high = float.NegativeInfinity;
            foreach (var part in _model.Parts)
            {
                var box = part.bounds;
                var offset = box.center - _pivot;
                float reach = new Vector2(Mathf.Abs(offset.x)+box.extents.x,
                                          Mathf.Abs(offset.z)+box.extents.z).magnitude;
                radius = Mathf.Max(radius,reach);
                low = Mathf.Min(low,(offset.y-box.extents.y)*up.y-reach*up.z);
                high = Mathf.Max(high,(offset.y+box.extents.y)*up.y+reach*up.z);
            }
            if (_model.Motion)
            {
                // Allow for the forward jab and the sideways fall without reframing each clip.
                radius *= 1.18f;
                low -= .045f;
                high += .035f;
            }
            float size = Mathf.Max(radius/_camera.aspect,(high-low)*.5f)/.9f;
            _camera.orthographicSize = size;
            _camera.transform.position = Origin + up*(low+size*.9f) - _camera.transform.forward*10;
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_model || data.button != PointerEventData.InputButton.Left) return;
            data.eligibleForClick = false;
            var rect = _screen.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,data.position,data.pressEventCamera,out var now) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,data.position-data.delta,data.pressEventCamera,out var before)) return;
            _yaw = Mathf.Repeat(_yaw-(now.x-before.x)*210f/rect.rect.width,360f);
            _dirty = true;
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (!_model || !_model.Motion || data.button != PointerEventData.InputButton.Left || data.dragging) return;
            _action = _action == BattleMotion.Action.Run ? BattleMotion.Action.Death : BattleMotion.Action.Run;
            _elapsed = 0;
        }

        void AnimatePreview(float dt)
        {
            var motion = _model.Motion;
            var clip = motion.Clips[(int)_action];
            _elapsed += dt;
            if (clip.isLooping) _elapsed = Mathf.Repeat(_elapsed, clip.length);
            else if (_elapsed > clip.length + .55f)
            {
                _action = BattleMotion.Action.Run;
                _elapsed = 0;
            }
            motion.Sample(_action, Mathf.Clamp01(_elapsed / clip.length), dt);
        }

        void LateUpdate()
        {
            if (!_model || (!_model.Motion && !_dirty && _texture.IsCreated())) return;
            try
            {
                // The render target can be lost when a mobile app resumes.
                if (!_texture.IsCreated() && !_texture.Create())
                    throw new InvalidOperationException("Cannot create monster preview texture");
                if (_model.Motion) AnimatePreview(Time.unscaledDeltaTime);
                var rotation = Quaternion.Euler(0,_yaw,0);
                _model.transform.SetPositionAndRotation(Origin-rotation*_pivot,rotation);
                // Only the manual camera pass should ever see this instance.
                if (!_model.Motion) _model.gameObject.SetActive(true);
                _camera.Render();
                if (!_model.Motion) _model.gameObject.SetActive(false);
                _screen.enabled = true;
                _portrait.enabled = false;
                _dirty = false;
            }
            catch (Exception ex) { Failed(ex); }
        }

        void Failed(Exception ex)
        {
            Debug.LogWarning("[MonsterCodex] " + ex);
            ReleasePreview();
        }

        void ClearModel()
        {
            _screen.enabled = false;
            _portrait.enabled = _portrait.sprite != null;
            if (!_model) return;
            _model.gameObject.SetActive(false);
            Destroy(_model.gameObject);
            _model = null;
        }

        void OnDisable() => ReleasePreview();

        void ReleasePreview()
        {
            ++_session;
            _waiting = false;
            ClearModel();
            if (_camera)
            {
                _camera.targetTexture = null;
                Destroy(_camera.gameObject);
                _camera = null;
            }
            if (_texture)
            {
                _screen.texture = null;
                _texture.Release();
                Destroy(_texture);
                _texture = null;
            }
            if (_bundle != null) ResLoader.Instance.ReleaseBundle(_bundle);
            _bundle = null;
        }
    }
}
