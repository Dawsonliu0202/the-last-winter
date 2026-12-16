using ConcreteWinter.Core.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace ConcreteWinter.Presentation.World
{
    /// <summary>
    /// Renders a ShelterState: 1-3 tier windbreak walls, bedding, animated stove with calibrated
    /// warm orange PointLight ("一米温暖", zero white-washout), rising ember particles, and smoke plume.
    /// </summary>
    public sealed class ShelterSiteView : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        private ShelterState _shelter;
        private GameObject _windbreakObj;
        private GameObject _bedObj;
        private GameObject _stoveObj;
        private GameObject _alertObj;
        private GameObject _storageObj;
        private GameObject _blueprintPreviewObj;
        private Light _fireLight;
        private ParticleSystem _emberParticles;
        private ParticleSystem _smokeParticles;
        private Material _billboardMat;
        private Material _emberMat;
        private Material _smokeMat;
        private MeshRenderer _stoveRenderer;
        private MeshRenderer _bedRenderer;
        private Texture2D _barrelStoveTex;
        private Texture2D _barrelStoveAltTex;
        private Texture2D _chimneyStoveTex;
        private Texture2D _cardboardTex;
        private Texture2D _foamBedTex;
        private Texture2D _woodBedTex;
        private MaterialPropertyBlock _mpb;

        public string ShelterId => _shelter != null ? _shelter.ShelterId : string.Empty;
        public ShelterState Shelter => _shelter;

        public void Initialize(
            ShelterState shelter,
            Material billboardMat,
            Texture2D windbreakTex,
            Texture2D cardboardTex,
            Texture2D foamBedTex,
            Texture2D woodBedTex,
            Texture2D barrelStoveTex,
            Texture2D barrelStoveAltTex,
            Texture2D chimneyStoveTex,
            Texture2D alertBellTex,
            Texture2D storageCrateTex,
            Texture2D emberTex,
            Texture2D steamTex)
        {
            _shelter = shelter;
            _billboardMat = billboardMat;
            _cardboardTex = cardboardTex;
            _foamBedTex = foamBedTex;
            _woodBedTex = woodBedTex;
            _barrelStoveTex = barrelStoveTex;
            _barrelStoveAltTex = barrelStoveAltTex;
            _chimneyStoveTex = chimneyStoveTex;
            _mpb = new MaterialPropertyBlock();

            name = $"Shelter_{shelter.ShelterId}";
            transform.position = new Vector3(shelter.Position.X, 0f, shelter.Position.Z);

            _windbreakObj = CreatePartQuad("Windbreak", new Vector3(0f, 0f, 1.4f), new Vector2(2.1f, 1.85f), windbreakTex);
            _bedObj = CreatePartQuad("SleepingLayer", new Vector3(-1.15f, 0f, 0.45f), new Vector2(1.35f, 0.95f), cardboardTex);
            _bedRenderer = _bedObj.GetComponent<MeshRenderer>();

            _stoveObj = CreatePartQuad("HeatStove", new Vector3(0.85f, 0f, 0.0f), new Vector2(36f / 32f, 44f / 32f), barrelStoveTex);
            _stoveRenderer = _stoveObj.GetComponent<MeshRenderer>();

            // Click collider on stove/shelter anchor
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0.45f, 0.8f, 0f);
            col.size = new Vector3(2.2f, 1.6f, 2.0f);
            col.isTrigger = true;

            // Place PointLight 0.65m above & forward so distance >= 0.7m prevents barrel sprite white-out
            var lightGo = new GameObject("Fire_PointLight");
            lightGo.transform.SetParent(_stoveObj.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.65f, -0.55f);
            _fireLight = lightGo.AddComponent<Light>();
            _fireLight.type = LightType.Point;
            _fireLight.color = new Color(1.0f, 0.56f, 0.20f, 1f);
            _fireLight.intensity = 4.6f;
            _fireLight.range = 7.5f;
            _fireLight.shadows = LightShadows.Hard;

            BuildFireParticles(emberTex, steamTex);

            _alertObj = CreatePartQuad("AlertBell", new Vector3(1.6f, 0f, -0.95f), new Vector2(0.85f, 1.1f), alertBellTex);
            _storageObj = CreatePartQuad("StorageCrate", new Vector3(-1.35f, 0f, -0.8f), new Vector2(1.0f, 1.0f), storageCrateTex);

            BuildBlueprintGridOverlay();
            RefreshVisuals();
        }

        public void SetBlueprintPreviewVisible(bool visible, bool canBuild = true)
        {
            if (_blueprintPreviewObj == null) return;
            _blueprintPreviewObj.SetActive(visible);
            var mr = _blueprintPreviewObj.GetComponent<MeshRenderer>();
            if (mr != null && mr.sharedMaterial != null)
            {
                mr.sharedMaterial.color = canBuild
                    ? new Color(0.25f, 0.90f, 0.45f, 0.28f)
                    : new Color(0.95f, 0.25f, 0.25f, 0.28f);
            }
        }

        public void RefreshVisuals()
        {
            if (_shelter == null) return;

            if (_windbreakObj != null) _windbreakObj.SetActive(_shelter.WindbreakTier > 0);
            if (_bedObj != null)
            {
                _bedObj.SetActive(_shelter.SleepingTier > 0);
                if (_shelter.SleepingTier > 0 && _bedRenderer != null)
                {
                    _bedRenderer.GetPropertyBlock(_mpb);
                    Texture2D tex = _shelter.SleepingTier switch
                    {
                        1 => _cardboardTex,
                        2 => _foamBedTex,
                        _ => _woodBedTex
                    };
                    if (tex != null) _mpb.SetTexture(BaseMapId, tex);
                    _bedRenderer.SetPropertyBlock(_mpb);
                }
            }

            if (_stoveObj != null)
            {
                bool showStove = _shelter.StoveTier > 0 || _shelter.IsFireLit;
                _stoveObj.SetActive(showStove);
            }

            if (_alertObj != null) _alertObj.SetActive(_shelter.HasAlertBell);
            if (_storageObj != null) _storageObj.SetActive(_shelter.HasStorageBox);

            if (_fireLight != null)
            {
                _fireLight.enabled = _shelter.IsFireLit || _shelter.AmbientWarmthBonusC > 2f;
                if (!_shelter.IsFireLit && _shelter.AmbientWarmthBonusC > 2f)
                {
                    _fireLight.color = new Color(0.45f, 0.78f, 1.0f, 1f);
                    _fireLight.intensity = 2.6f;
                    _fireLight.range = 4.5f;
                }
                else
                {
                    _fireLight.color = new Color(1.0f, 0.56f, 0.20f, 1f);
                    _fireLight.range = _shelter.StoveTier >= 2 ? 7.6f : 5.8f;
                }
            }

            if (_emberParticles != null)
            {
                var em = _emberParticles.emission;
                em.rateOverTime = _shelter.IsFireLit ? 11f : 0f;
            }
            if (_smokeParticles != null)
            {
                var em = _smokeParticles.emission;
                em.rateOverTime = _shelter.IsFireLit ? (_shelter.CurrentSmokeLevel >= 3 ? 16f : 4f) : 0f;
            }
        }

        private void Update()
        {
            if (_shelter == null) return;

            if (_fireLight != null && _fireLight.enabled && _shelter.IsFireLit)
            {
                float n = Mathf.PerlinNoise(Time.time * 7.2f, 9.2f) - 0.5f;
                _fireLight.intensity = Mathf.Clamp(4.8f + n * 1.4f, 3.6f, 5.8f);
            }

            if (_stoveObj != null && _stoveObj.activeSelf && _stoveRenderer != null && _shelter.StoveTier < 3)
            {
                Texture2D fireTex = (_shelter.IsFireLit && ((int)(Time.time * 5.5f) & 1) == 1 && _barrelStoveAltTex != null)
                    ? _barrelStoveAltTex
                    : _barrelStoveTex;
                if (fireTex != null)
                {
                    _stoveRenderer.GetPropertyBlock(_mpb);
                    _mpb.SetTexture(BaseMapId, fireTex);
                    _stoveRenderer.SetPropertyBlock(_mpb);
                }
            }
            else if (_stoveObj != null && _stoveObj.activeSelf && _stoveRenderer != null && _shelter.StoveTier >= 3 && _chimneyStoveTex != null)
            {
                _stoveRenderer.GetPropertyBlock(_mpb);
                _mpb.SetTexture(BaseMapId, _chimneyStoveTex);
                _stoveRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void OnDestroy()
        {
            if (_emberMat != null) Destroy(_emberMat);
            if (_smokeMat != null) Destroy(_smokeMat);
        }

        private void BuildFireParticles(Texture2D emberTex, Texture2D steamTex)
        {
            Shader particleShader = Shader.Find("ConcreteWinter/PixelWeatherParticle") ?? Shader.Find("Sprites/Default");

            var emberGo = new GameObject("EmberParticles");
            emberGo.transform.SetParent(_stoveObj.transform, false);
            emberGo.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            _emberParticles = emberGo.AddComponent<ParticleSystem>();
            var emMain = _emberParticles.main;
            emMain.loop = true;
            emMain.startLifetime = 1.4f;
            emMain.startSpeed = 1.1f;
            emMain.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            emMain.maxParticles = 32;
            emMain.startColor = new Color(1.0f, 0.65f, 0.22f, 0.9f);
            var emShape = _emberParticles.shape;
            emShape.shapeType = ParticleSystemShapeType.Sphere;
            emShape.radius = 0.2f;
            var emVel = _emberParticles.velocityOverLifetime;
            emVel.enabled = true;
            emVel.y = new ParticleSystem.MinMaxCurve(1.4f);
            _emberMat = new Material(particleShader);
            if (emberTex != null) _emberMat.SetTexture("_BaseMap", emberTex);
            emberGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = _emberMat;

            var smokeGo = new GameObject("SmokeParticles");
            smokeGo.transform.SetParent(_stoveObj.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            _smokeParticles = smokeGo.AddComponent<ParticleSystem>();
            var smMain = _smokeParticles.main;
            smMain.loop = true;
            smMain.startLifetime = 2.6f;
            smMain.startSpeed = 0.8f;
            smMain.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            smMain.maxParticles = 32;
            smMain.startColor = new Color(0.75f, 0.80f, 0.86f, 0.28f);
            var smShape = _smokeParticles.shape;
            smShape.shapeType = ParticleSystemShapeType.Cone;
            smShape.angle = 12f;
            smShape.radius = 0.16f;
            _smokeMat = new Material(particleShader);
            if (steamTex != null) _smokeMat.SetTexture("_BaseMap", steamTex);
            smokeGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = _smokeMat;
        }

        private GameObject CreatePartQuad(string partName, Vector3 localOffset, Vector2 size, Texture2D tex)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = partName;
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = new Vector3(localOffset.x, size.y * 0.5f, localOffset.z);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            Destroy(quad.GetComponent<Collider>());

            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _billboardMat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;

            if (tex != null)
            {
                var mpb = new MaterialPropertyBlock();
                mr.GetPropertyBlock(mpb);
                mpb.SetTexture(BaseMapId, tex);
                mr.SetPropertyBlock(mpb);
            }
            return quad;
        }

        private void BuildBlueprintGridOverlay()
        {
            _blueprintPreviewObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _blueprintPreviewObj.name = "BlueprintGridOverlay";
            _blueprintPreviewObj.transform.SetParent(transform, false);
            _blueprintPreviewObj.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            _blueprintPreviewObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _blueprintPreviewObj.transform.localScale = new Vector3(4.0f, 4.0f, 1f);
            Destroy(_blueprintPreviewObj.GetComponent<Collider>());

            var shader = Shader.Find("ConcreteWinter/PixelWeatherParticle") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.color = new Color(0.25f, 0.90f, 0.45f, 0.25f);
                _blueprintPreviewObj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            _blueprintPreviewObj.SetActive(false);
        }
    }
}
