using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace ConcreteWinter.Presentation.World
{
    /// <summary>
    /// Renders an interactive WorldNodeState using LitPixelBillboard with real physical colliders
    /// for locked doors/barriers, mouse raycast picking, and hit-shake juice.
    /// </summary>
    public sealed class WorldEntityView : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private WorldNodeState _node;
        private MeshRenderer _renderer;
        private BoxCollider _rayCollider;
        private BoxCollider _solidBarrierCollider;
        private MaterialPropertyBlock _mpb;
        private Vector3 _baseScale;
        private Vector3 _baseQuadLocalPos;
        private bool _highlighted;
        private float _hitShakeTimer;

        public string NodeId => _node != null ? _node.NodeId : string.Empty;
        public WorldNodeState Node => _node;

        public void Initialize(WorldNodeState node, Material billboardMat, Texture2D spriteTex, Vector2 worldSize)
        {
            _node = node;
            name = $"Node_{node.NodeId}";
            transform.position = new Vector3(node.Position.X, 0f, node.Position.Z);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Billboard";
            quad.transform.SetParent(transform, false);
            _baseQuadLocalPos = new Vector3(0f, worldSize.y * 0.5f, 0f);
            quad.transform.localPosition = _baseQuadLocalPos;
            quad.transform.localScale = new Vector3(worldSize.x, worldSize.y, 1f);
            Destroy(quad.GetComponent<Collider>());

            _baseScale = quad.transform.localScale;
            _renderer = quad.GetComponent<MeshRenderer>();
            _renderer.sharedMaterial = billboardMat;
            _renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            _renderer.receiveShadows = true;

            // Mouse raycast trigger collider
            _rayCollider = gameObject.AddComponent<BoxCollider>();
            _rayCollider.isTrigger = true;
            _rayCollider.center = new Vector3(0f, worldSize.y * 0.5f, 0f);
            _rayCollider.size = new Vector3(Mathf.Max(0.95f, worldSize.x), Mathf.Max(1.0f, worldSize.y), 0.95f);

            // Physical barrier collider for trees, furniture, and locked gates/shutters
            if (node.Kind == WorldNodeKind.RollingShutter || node.Kind == WorldNodeKind.ZooIronGate
                || node.Kind == WorldNodeKind.TreeStump || node.Kind == WorldNodeKind.WoodFurniture)
            {
                var barrierGo = new GameObject("PhysicalBarrier");
                barrierGo.transform.SetParent(transform, false);
                _solidBarrierCollider = barrierGo.AddComponent<BoxCollider>();
                _solidBarrierCollider.isTrigger = false;
                _solidBarrierCollider.center = new Vector3(0f, worldSize.y * 0.45f, 0f);
                _solidBarrierCollider.size = node.Kind == WorldNodeKind.RollingShutter || node.Kind == WorldNodeKind.ZooIronGate
                    ? new Vector3(3.2f, 2.2f, 0.7f)
                    : new Vector3(worldSize.x * 0.7f, 1.4f, 0.7f);
            }

            _mpb = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_mpb);
            if (spriteTex != null) _mpb.SetTexture(BaseMapId, spriteTex);
            _mpb.SetColor(BaseColorId, Color.white);
            _renderer.SetPropertyBlock(_mpb);

            RefreshState();
        }

        public void TriggerHitShake()
        {
            _hitShakeTimer = 0.22f;
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_highlighted == highlighted) return;
            _highlighted = highlighted;
            RefreshState();
        }

        private void Update()
        {
            if (_hitShakeTimer > 0f && _renderer != null)
            {
                _hitShakeTimer -= Time.deltaTime;
                float ox = Mathf.Sin(Time.time * 55f) * 0.08f * (_hitShakeTimer / 0.22f);
                _renderer.transform.localPosition = _baseQuadLocalPos + new Vector3(ox, 0f, 0f);
                if (_hitShakeTimer <= 0f)
                {
                    _renderer.transform.localPosition = _baseQuadLocalPos;
                }
            }
        }

        public void RefreshState()
        {
            if (_node == null || _renderer == null) return;

            bool visible = !_node.IsDepleted || _node.Kind == WorldNodeKind.ZonePortal
                           || _node.Kind == WorldNodeKind.LaoZhouShop
                           || _node.Kind == WorldNodeKind.ConvenienceStore
                           || _node.Kind == WorldNodeKind.Pharmacy
                           || _node.Kind == WorldNodeKind.TrashBin
                           || _node.Kind == WorldNodeKind.BakeryBackdoor;
            gameObject.SetActive(visible);
            if (!visible) return;

            if (_solidBarrierCollider != null)
            {
                bool shouldBlock = !_node.IsDepleted && (_node.IsLocked
                    || _node.Kind == WorldNodeKind.TreeStump
                    || _node.Kind == WorldNodeKind.WoodFurniture);
                _solidBarrierCollider.enabled = shouldBlock;
            }

            _renderer.GetPropertyBlock(_mpb);
            Color tint = Color.white;
            if (_node.IsDepleted && (_node.Kind == WorldNodeKind.TrashBin || _node.Kind == WorldNodeKind.BakeryBackdoor))
            {
                tint = new Color(0.55f, 0.58f, 0.62f, 1f);
            }
            else if (_highlighted)
            {
                tint = new Color(1.25f, 1.12f, 0.78f, 1f);
            }
            _mpb.SetColor(BaseColorId, tint);
            _renderer.SetPropertyBlock(_mpb);

            _renderer.transform.localScale = _highlighted ? _baseScale * 1.07f : _baseScale;
        }
    }
}
