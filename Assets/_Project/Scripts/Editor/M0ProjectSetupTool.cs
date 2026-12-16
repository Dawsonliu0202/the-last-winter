using System.IO;
using ConcreteWinter.App.Bootstrap;
using ConcreteWinter.Presentation.Rendering;
using ConcreteWinter.Presentation.UI;
using ConcreteWinter.Presentation.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ConcreteWinter.Editor
{
    /// <summary>
    /// One-click Unity 6 Editor tool that configures URP Forward+ (MSAA off, Point pixels)
    /// and constructs Zone_M0_VisualShowcase.unity for immediate visual & gameplay verification.
    /// </summary>
    public static class M0ProjectSetupTool
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string ScenesDir = "Assets/_Project/Scenes/Zones";
        private const string SettingsDir = "Assets/_Project/Settings";
        private const string ShowcaseScenePath = ScenesDir + "/Zone_M0_VisualShowcase.unity";

        [MenuItem("ConcreteWinter/M0/Setup M0 Visual Showcase Scene")]
        public static void SetupM0Showcase()
        {
            EnsureFolder(MaterialsDir);
            EnsureFolder(ScenesDir);
            EnsureFolder(SettingsDir);

            ConfigureUrpForwardPlus();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Cold northern sky fog & ambient
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.21f, 0.27f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.11f, 0.15f, 0.20f, 1f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 42f;

            // Cold directional moon/overcast winter light casting crisp pixel shadows
            var dirLightGo = new GameObject("Directional Light (Cold Overcast)");
            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.62f, 0.74f, 0.90f, 1f);
            dirLight.intensity = 1.15f;
            dirLight.shadows = LightShadows.Hard;
            dirLightGo.transform.rotation = Quaternion.Euler(34f, -38f, 0f);

            // 3D Ground Plane (SnowWetGround)
            var asphaltTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/tex_asphalt_32ppm.png");
            var concreteTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/tex_concrete_32ppm.png");

            var groundShader = Shader.Find("ConcreteWinter/SnowWetGround");
            var groundMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_GroundAsphalt.mat", groundShader, asphaltTex);
            groundMat.SetFloat("_TileScale", 0.5f);

            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "Ground_Asphalt_32ppm";
            groundGo.transform.position = Vector3.zero;
            groundGo.transform.localScale = new Vector3(4f, 1f, 4f); // 40m x 40m
            groundGo.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

            // Concrete Overpass Pillar (3D Low-Poly landmark)
            var concreteMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_ConcretePillar.mat", groundShader, concreteTex);
            concreteMat.SetFloat("_TileScale", 0.5f);
            var pillarGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillarGo.name = "Overpass_Pillar";
            pillarGo.transform.position = new Vector3(-4.5f, 2.25f, 3.5f);
            pillarGo.transform.localScale = new Vector3(1.8f, 4.5f, 1.8f);
            pillarGo.GetComponent<MeshRenderer>().sharedMaterial = concreteMat;

            // Billboard Material Template
            var billboardShader = Shader.Find("ConcreteWinter/LitPixelBillboard");

            // 192cm / 100kg Protagonist (2.0m quad for 64x64 @ 32px/m)
            var protFront = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/spr_protagonist_front.png");
            var protBack = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/spr_protagonist_back.png");
            var protSide = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/spr_protagonist_side.png");
            var protMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_ProtagonistBillboard.mat", billboardShader, protFront);

            var protRoot = new GameObject("Protagonist_192cm");
            protRoot.transform.position = new Vector3(0f, 0f, -1.8f);
            var protQuad = CreateBillboardQuad("Visual_Billboard", protRoot.transform, protMat, new Vector2(2.0f, 2.0f));
            var protAnim = protQuad.AddComponent<PixelBillboardAnimator>();
            protAnim.SetTextures(protFront, protBack, protSide);
            protRoot.AddComponent<ProtagonistController>();

            // 172cm Passerby comparison cutout (64x64 @ 32px/m -> 2.0m quad, character occupies 54px)
            var passTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/spr_passerby_front.png");
            var passMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_PasserbyBillboard.mat", billboardShader, passTex);
            var passRoot = new GameObject("Passerby_172cm_Ref");
            passRoot.transform.position = new Vector3(-2.1f, 0f, -0.5f);
            CreateBillboardQuad("Visual_Billboard", passRoot.transform, passMat, new Vector2(2.0f, 2.0f));

            // Oil Barrel Stove ("一米温暖" PointLight + BarrelStoveHeatSource)
            var stoveTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/spr_barrel_stove.png");
            var stoveMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_BarrelStove.mat", billboardShader, stoveTex);
            var stoveRoot = new GameObject("BarrelStove_OneMeterWarmth");
            stoveRoot.transform.position = new Vector3(1.2f, 0f, 0f);
            CreateBillboardQuad("Visual_Billboard", stoveRoot.transform, stoveMat, new Vector2(36f / 32f, 42f / 32f));

            var fireLightGo = new GameObject("Fire_PointLight");
            fireLightGo.transform.SetParent(stoveRoot.transform, false);
            fireLightGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            var fireLight = fireLightGo.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1.0f, 0.54f, 0.16f, 1f);
            fireLight.intensity = 12f;
            fireLight.range = 6.5f;
            fireLight.shadows = LightShadows.Hard;
            stoveRoot.AddComponent<BarrelStovePresenter>();

            // Tree Stump & Cardboard Stack
            var stumpTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/spr_tree_stump.png");
            var stumpMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_TreeStump.mat", billboardShader, stumpTex);
            var stumpRoot = new GameObject("TreeStump_ChoppableRef");
            stumpRoot.transform.position = new Vector3(3.4f, 0f, 1.8f);
            CreateBillboardQuad("Visual_Billboard", stumpRoot.transform, stumpMat, new Vector2(1.0f, 1.0f));

            var cbTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/spr_cardboard_stack.png");
            var cbMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_CardboardStack.mat", billboardShader, cbTex);
            var cbRoot = new GameObject("CardboardStack_Ref");
            cbRoot.transform.position = new Vector3(0.4f, 0f, 1.3f);
            CreateBillboardQuad("Visual_Billboard", cbRoot.transform, cbMat, new Vector2(1.0f, 1.0f));

            // Narrow-FOV Camera Rig (36 deg FOV, 40 deg pitch, Q/E 45 deg rotation)
            var camGo = new GameObject("Main Camera (36deg IsoPerspective)");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.15f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<IsometricPerspectiveCameraRig>();
            rig.SetTarget(protRoot.transform);

            // Bootstrap DI, Weather Presenter, and M0 Telemetry Overlay
            var bootstrapGo = new GameObject("App_Bootstrap");
            bootstrapGo.AddComponent<WeatherVisualPresenter>();
            bootstrapGo.AddComponent<M0DebugOverlay>();
            bootstrapGo.AddComponent<GameLifetimeScope>();

            EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ConcreteWinter M0] Showcase scene ready at: {ShowcaseScenePath}");
        }

        private static GameObject CreateBillboardQuad(string name, Transform parent, Material mat, Vector2 worldSize)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, worldSize.y * 0.5f, 0f);
            quad.transform.localScale = new Vector3(worldSize.x, worldSize.y, 1f);
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            renderer.receiveShadows = true;
            return quad;
        }

        private static Material CreateOrUpdateMaterial(string assetPath, Shader shader, Texture2D mainTex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }
            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureUrpForwardPlus()
        {
            string rendererPath = SettingsDir + "/ConcreteWinter_ForwardPlusRenderer.asset";
            string pipelinePath = SettingsDir + "/ConcreteWinter_URPAsset.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }
            rendererData.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(rendererData);

            var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipelineAsset == null)
            {
                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipelineAsset, pipelinePath);
            }
            pipelineAsset.msaaSampleCount = 1; // Disable MSAA to keep pixels razor sharp
            pipelineAsset.shadowDistance = 40f;
            var so = new SerializedObject(pipelineAsset);
            var mainShadowsProp = so.FindProperty("m_MainLightShadowsSupported");
            if (mainShadowsProp != null) mainShadowsProp.boolValue = true;
            var addShadowsProp = so.FindProperty("m_AdditionalLightShadowsSupported");
            if (addShadowsProp != null) addShadowsProp.boolValue = true;
            var addModeProp = so.FindProperty("m_AdditionalLightsRenderingMode");
            if (addModeProp != null) addModeProp.intValue = (int)LightRenderingMode.PerPixel;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipelineAsset);

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
