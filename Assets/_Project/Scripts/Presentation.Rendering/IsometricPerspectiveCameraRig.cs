using UnityEngine;

namespace ConcreteWinter.Presentation.Rendering
{
    /// <summary>
    /// Narrow-FOV perspective camera rig (FOV 36 deg, 40 deg outdoor / 46 deg indoor pitch,
    /// Q/E 45-degree discrete yaw rotation, impact shake, and title-screen orbit mode).
    /// </summary>
    public sealed class IsometricPerspectiveCameraRig : MonoBehaviour
    {
        [Header("Follow & Perspective")]
        [SerializeField] private Transform _target;
        [SerializeField] private float _fieldOfView = 36f;
        [SerializeField] private float _outdoorPitchDegrees = 40f;
        [SerializeField] private float _indoorPitchDegrees = 46f;
        [SerializeField] private float _distanceMeters = 12.0f;
        [SerializeField] private float _followSharpness = 12f;

        [Header("Discrete 45-deg Yaw Rotation")]
        [SerializeField] private float _yawStepDegrees = 45f;
        [SerializeField] private float _yawSmoothSharpness = 14f;

        private Camera _camera;
        private float _targetYawDegrees;
        private float _currentYawDegrees;
        private float _currentPitchDegrees = 40f;
        private bool _indoorMode;
        private bool _titleOrbitMode = true;
        private Vector3 _smoothedTargetPos;
        private float _shakeTimer;
        private float _shakeMagnitude;

        public float CurrentYawDegrees => _currentYawDegrees;
        public float TargetYawDegrees => _targetYawDegrees;

        public void SetTarget(Transform target)
        {
            _target = target;
            if (_target != null)
            {
                _smoothedTargetPos = _target.position + Vector3.up * 0.9f;
            }
        }

        public void SetIndoorMode(bool indoor)
        {
            _indoorMode = indoor;
        }

        public void SetTitleOrbitMode(bool orbit)
        {
            _titleOrbitMode = orbit;
        }

        public void TriggerShake(float magnitude = 0.16f, float duration = 0.18f)
        {
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void RotateStep(int stepDirection)
        {
            if (stepDirection == 0) return;
            _targetYawDegrees += Mathf.Sign(stepDirection) * _yawStepDegrees;
        }

        private void Awake()
        {
            _camera = GetComponentInChildren<Camera>();
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera != null)
            {
                _camera.fieldOfView = _fieldOfView;
                _camera.orthographic = false;
            }
            if (_target != null)
            {
                _smoothedTargetPos = _target.position + Vector3.up * 0.9f;
            }
        }

        private void LateUpdate()
        {
            if (_camera != null && !Mathf.Approximately(_camera.fieldOfView, _fieldOfView))
            {
                _camera.fieldOfView = _fieldOfView;
            }

            if (_titleOrbitMode)
            {
                _targetYawDegrees += Time.deltaTime * 4.5f;
            }

            if (_target != null)
            {
                Vector3 aim = _target.position + Vector3.up * 0.9f;
                _smoothedTargetPos = Vector3.Lerp(
                    _smoothedTargetPos,
                    aim,
                    1f - Mathf.Exp(-_followSharpness * Time.deltaTime));
            }

            float targetPitch = _indoorMode ? _indoorPitchDegrees : _outdoorPitchDegrees;
            _currentPitchDegrees = Mathf.Lerp(_currentPitchDegrees, targetPitch, 1f - Mathf.Exp(-8f * Time.deltaTime));
            _currentYawDegrees = Mathf.LerpAngle(
                _currentYawDegrees,
                _targetYawDegrees,
                1f - Mathf.Exp(-_yawSmoothSharpness * Time.deltaTime));

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                shakeOffset = Random.insideUnitSphere * _shakeMagnitude;
                if (_shakeTimer <= 0f) _shakeMagnitude = 0f;
            }

            Quaternion rot = Quaternion.Euler(_currentPitchDegrees, _currentYawDegrees, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -_distanceMeters);
            transform.SetPositionAndRotation(_smoothedTargetPos + offset + shakeOffset, rot);
        }
    }
}
