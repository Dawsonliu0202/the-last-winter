using UnityEngine;

namespace ConcreteWinter.Presentation.Rendering
{
    /// <summary>
    /// Selects front/back/side (plus walk cycles, chop swing, crouch, sit, and unmasked front)
    /// and _FlipX relative to camera yaw for 2D billboard characters driven by LitPixelBillboard.shader.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class PixelBillboardAnimator : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int FlipXId = Shader.PropertyToID("_FlipX");

        [SerializeField] private Texture2D _frontTexture;
        [SerializeField] private Texture2D _backTexture;
        [SerializeField] private Texture2D _sideTexture;
        [SerializeField] private Texture2D _unmaskedFrontTexture;
        [SerializeField] private Texture2D _frontWalk1;
        [SerializeField] private Texture2D _frontWalk2;
        [SerializeField] private Texture2D _backWalk1;
        [SerializeField] private Texture2D _backWalk2;
        [SerializeField] private Texture2D _sideWalk1;
        [SerializeField] private Texture2D _sideWalk2;
        [SerializeField] private Texture2D _chopTexture;
        [SerializeField] private Texture2D _crouchTexture;
        [SerializeField] private Texture2D _sitTexture;

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Vector3 _facingWorld = Vector3.back;
        private Camera _mainCamera;
        private bool _isWearingMask = true;
        private bool _isMoving;
        private bool _isCrouching;
        private bool _isSitting;
        private float _chopTimer;
        private float _walkPhase;
        private Vector3 _baseLocalPos;
        private bool _capturedBasePos;

        public void SetTextures(Texture2D front, Texture2D back, Texture2D side, Texture2D unmaskedFront = null)
        {
            _frontTexture = front;
            _backTexture = back;
            _sideTexture = side;
            if (unmaskedFront != null) _unmaskedFrontTexture = unmaskedFront;
            RefreshVisual();
        }

        public void SetActionSprites(
            Texture2D frontWalk1, Texture2D frontWalk2,
            Texture2D backWalk1, Texture2D backWalk2,
            Texture2D sideWalk1, Texture2D sideWalk2,
            Texture2D chopTex, Texture2D crouchTex, Texture2D sitTex)
        {
            _frontWalk1 = frontWalk1;
            _frontWalk2 = frontWalk2;
            _backWalk1 = backWalk1;
            _backWalk2 = backWalk2;
            _sideWalk1 = sideWalk1;
            _sideWalk2 = sideWalk2;
            _chopTexture = chopTex;
            _crouchTexture = crouchTex;
            _sitTexture = sitTex;
        }

        public void SetMaskState(bool wearingMask)
        {
            _isWearingMask = wearingMask;
            RefreshVisual();
        }

        public void SetMovementState(bool moving, bool crouching, bool sitting)
        {
            _isMoving = moving;
            _isCrouching = crouching;
            _isSitting = sitting;
        }

        public void TriggerChopPose(float duration = 0.24f)
        {
            _chopTimer = duration;
        }

        public void SetFacingDirection(Vector3 worldMoveDir)
        {
            worldMoveDir.y = 0f;
            if (worldMoveDir.sqrMagnitude > 0.0001f)
            {
                _facingWorld = worldMoveDir.normalized;
            }
        }

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _mpb = new MaterialPropertyBlock();
            _mainCamera = Camera.main;
            _baseLocalPos = transform.localPosition;
            _capturedBasePos = true;
        }

        private void LateUpdate()
        {
            if (!_capturedBasePos)
            {
                _baseLocalPos = transform.localPosition;
                _capturedBasePos = true;
            }

            if (_chopTimer > 0f) _chopTimer -= Time.deltaTime;
            if (_isMoving)
            {
                _walkPhase += Time.deltaTime * 8.5f;
                float bob = Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.055f;
                transform.localPosition = _baseLocalPos + new Vector3(0f, bob, 0f);
            }
            else
            {
                transform.localPosition = Vector3.Lerp(transform.localPosition, _baseLocalPos, Time.deltaTime * 12f);
            }

            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (_renderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            if (_mainCamera == null) _mainCamera = Camera.main;

            bool stepA = Mathf.Sin(_walkPhase) >= 0f;
            Texture2D chosenFront = (!_isWearingMask && _unmaskedFrontTexture != null) ? _unmaskedFrontTexture : _frontTexture;
            Texture2D chosen = chosenFront;
            float flipX = 0f;

            if (_chopTimer > 0f && _chopTexture != null)
            {
                chosen = _chopTexture;
            }
            else if (_isSitting && _sitTexture != null)
            {
                chosen = _sitTexture;
            }
            else if (_isCrouching && _crouchTexture != null)
            {
                chosen = _crouchTexture;
            }
            else if (_mainCamera != null && _backTexture != null && _sideTexture != null)
            {
                Vector3 camForward = _mainCamera.transform.forward;
                camForward.y = 0f;
                camForward.Normalize();

                Vector3 camRight = _mainCamera.transform.right;
                camRight.y = 0f;
                camRight.Normalize();

                float dotForward = Vector3.Dot(_facingWorld, camForward);
                float dotRight = Vector3.Dot(_facingWorld, camRight);

                if (Mathf.Abs(dotRight) > Mathf.Abs(dotForward) * 1.15f)
                {
                    chosen = (_isMoving && _sideWalk1 != null && _sideWalk2 != null)
                        ? (stepA ? _sideWalk1 : _sideWalk2)
                        : _sideTexture;
                    flipX = dotRight < 0f ? 1f : 0f;
                }
                else if (dotForward > 0.25f)
                {
                    chosen = (_isMoving && _backWalk1 != null && _backWalk2 != null)
                        ? (stepA ? _backWalk1 : _backWalk2)
                        : _backTexture;
                }
                else
                {
                    chosen = (_isMoving && _isWearingMask && _frontWalk1 != null && _frontWalk2 != null)
                        ? (stepA ? _frontWalk1 : _frontWalk2)
                        : chosenFront;
                }
            }

            _renderer.GetPropertyBlock(_mpb);
            if (chosen != null)
            {
                _mpb.SetTexture(BaseMapId, chosen);
            }
            _mpb.SetFloat(FlipXId, flipX);
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
