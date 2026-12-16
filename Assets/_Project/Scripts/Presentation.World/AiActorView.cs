using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace ConcreteWinter.Presentation.World
{
    /// <summary>
    /// Renders an AI Actor (Passerby with coat variants, Guard, Stray Dog, Thug, Lao Zhou, Lao Lang)
    /// as a LitPixelBillboard with raycast picking collider and world-space alert/bark state.
    /// </summary>
    public sealed class AiActorView : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private NpcEntityState _state;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Texture2D _primaryTex;
        private Texture2D _altTex;
        private bool _highlighted;

        public NpcEntityState State => _state;

        public void Initialize(NpcEntityState state, Material billboardMat, Texture2D primaryTex, Texture2D altTex, Vector2 size)
        {
            _state = state;
            _primaryTex = primaryTex;
            _altTex = altTex;
            name = $"AI_{state.NpcId}";
            transform.position = new Vector3(state.Position.X, 0f, state.Position.Z);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Billboard";
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            Destroy(quad.GetComponent<Collider>());

            var col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, size.y * 0.5f, 0f);
            col.size = new Vector3(Mathf.Max(0.9f, size.x * 0.6f), size.y, 0.9f);

            _renderer = quad.GetComponent<MeshRenderer>();
            _renderer.sharedMaterial = billboardMat;
            _renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            _renderer.receiveShadows = true;

            _mpb = new MaterialPropertyBlock();
            ApplyTexture(_primaryTex);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_highlighted == highlighted || _renderer == null) return;
            _highlighted = highlighted;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, highlighted ? new Color(1.25f, 1.12f, 0.80f, 1f) : Color.white);
            _renderer.SetPropertyBlock(_mpb);
        }

        public void Sync(ZoneId activeZone, int activeFloor, LaoLangState laoLangState)
        {
            if (_state == null) return;

            bool active = !_state.IsDefeated && _state.Zone == activeZone && _state.FloorIndex == activeFloor;
            if (_state.Kind == NpcKind.LaoLang && laoLangState != LaoLangState.Dependent && laoLangState != LaoLangState.Mutual)
            {
                active = false;
            }

            gameObject.SetActive(active);
            if (!active) return;

            Vector3 target = new Vector3(_state.Position.X, 0f, _state.Position.Z);
            transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * 6f);

            if (_state.Kind == NpcKind.StrayDog && _altTex != null)
            {
                ApplyTexture(_state.DogState == StrayDogState.Hostile ? _altTex : _primaryTex);
            }
        }

        private void ApplyTexture(Texture2D tex)
        {
            if (_renderer == null || tex == null) return;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetTexture(BaseMapId, tex);
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
