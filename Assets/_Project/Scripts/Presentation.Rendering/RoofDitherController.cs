using UnityEngine;

namespace ConcreteWinter.Presentation.Rendering
{
    /// <summary>
    /// Drives RoofDither.shader _DitherFade via MaterialPropertyBlock (4x4 Bayer dissolve)
    /// when the protagonist enters an indoor shelter or multi-story ruin.
    /// </summary>
    public sealed class RoofDitherController : MonoBehaviour
    {
        private static readonly int DitherFadeId = Shader.PropertyToID("_DitherFade");

        [SerializeField] private float _minDitherOpacity = 0.14f;
        [SerializeField] private float _fadeSpeed = 30f;

        private MeshRenderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private float _currentOpacity = 1f;
        private bool _faded;

        public void SetMinOpacity(float minOpacity)
        {
            _minDitherOpacity = Mathf.Clamp01(minOpacity);
        }

        public void SetFaded(bool faded)
        {
            _faded = faded;
        }

        private void Awake()
        {
            _renderers = GetComponentsInChildren<MeshRenderer>(true);
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            float target = _faded ? _minDitherOpacity : 1.0f;
            if (Mathf.Approximately(_currentOpacity, target)) return;

            _currentOpacity = Mathf.MoveTowards(_currentOpacity, target, _fadeSpeed * Time.deltaTime);
            ApplyOpacity();
        }

        private void ApplyOpacity()
        {
            if (_renderers == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            bool visible = _currentOpacity > 0.01f;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                r.enabled = visible;
                if (!visible) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(DitherFadeId, _currentOpacity);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
