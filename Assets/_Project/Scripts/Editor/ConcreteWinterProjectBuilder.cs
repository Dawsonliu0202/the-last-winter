using System.IO;
using ConcreteWinter.App.Bootstrap;
using ConcreteWinter.Presentation.Rendering;
using ConcreteWinter.Presentation.UI;
using ConcreteWinter.Presentation.World;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ConcreteWinter.Editor
{
    /// <summary>
    /// Builds ConcreteWinter_Main.unity with URP Forward+, AlwaysIncludedShaders,
    /// full 7-zone GrayportWorldPresenter, UGUI + InputSystem EventSystem, and
    /// packages the standalone Windows 64-bit executable.
    /// </summary>
    public static class ConcreteWinterProjectBuilder
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string SpritesDir = "Assets/_Project/Art/Sprites";
        private const string TexturesDir = "Assets/_Project/Art/Textures";
        private const string SettingsDir = "Assets/_Project/Settings";
        private const string MainScenePath = "Assets/_Project/Scenes/ConcreteWinter_Main.unity";
        private const string ShowcaseScenePath = "Assets/_Project/Scenes/Zones/Zone_M0_VisualShowcase.unity";

        [MenuItem("ConcreteWinter/Build/Setup Main Game Scene")]
        public static void SetupMainGameScene()
        {
            EnsureFolder("Assets/_Project/Scenes");
            EnsureFolder(MaterialsDir);
            EnsureFolder(SettingsDir);

            ConfigureUrpAndAlwaysIncludedShaders();
            ConfigurePlayerSettings();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Directional Cold Light
            var dirLightGo = new GameObject("Directional Light (Grayport Sun/Moon)");
            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.68f, 0.78f, 0.90f, 1f);
            dirLight.intensity = 1.1f;
            dirLight.shadows = LightShadows.Hard;
            dirLightGo.transform.rotation = Quaternion.Euler(36f, -38f, 0f);

            // Materials
            var groundShader = Shader.Find("ConcreteWinter/SnowWetGround");
            var billboardShader = Shader.Find("ConcreteWinter/LitPixelBillboard");
            var roofShader = Shader.Find("ConcreteWinter/RoofDither");

            var matBillboard = CreateOrUpdateMaterial(MaterialsDir + "/Mat_BillboardTemplate.mat", billboardShader,
                LoadTex(SpritesDir + "/spr_protagonist_front.png"));
            var matAsphalt = CreateOrUpdateMaterial(MaterialsDir + "/Mat_GroundAsphalt.mat", groundShader,
                LoadTex(TexturesDir + "/tex_asphalt_32ppm.png"), 0.5f);
            var matDirt = CreateOrUpdateMaterial(MaterialsDir + "/Mat_GroundDirtSnow.mat", groundShader,
                LoadTex(TexturesDir + "/tex_dirt_snow_32ppm.png"), 0.5f);
            var matMallTile = CreateOrUpdateMaterial(MaterialsDir + "/Mat_GroundMallTile.mat", groundShader,
                LoadTex(TexturesDir + "/tex_tile_mall_32ppm.png"), 0.5f);
            var matConcrete = CreateOrUpdateMaterial(MaterialsDir + "/Mat_ConcretePillar.mat", groundShader,
                LoadTex(TexturesDir + "/tex_concrete_32ppm.png"), 0.5f);
            var matBrick = CreateOrUpdateMaterial(MaterialsDir + "/Mat_BrickWall.mat", groundShader,
                LoadTex(TexturesDir + "/tex_brick_wall_32ppm.png"), 0.5f);
            var matRoof = CreateOrUpdateMaterial(MaterialsDir + "/Mat_RoofDither.mat", roofShader,
                LoadTex(TexturesDir + "/tex_roof_corrugated_32ppm.png"), 1.0f);

            // Camera Rig
            var camGo = new GameObject("Main Camera (IsoPerspective)");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.11f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            var cameraRig = camGo.AddComponent<IsometricPerspectiveCameraRig>();

            // Protagonist 192cm / 100kg
            var protFront = LoadTex(SpritesDir + "/spr_protagonist_front.png");
            var protBack = LoadTex(SpritesDir + "/spr_protagonist_back.png");
            var protSide = LoadTex(SpritesDir + "/spr_protagonist_side.png");
            var protUnmasked = LoadTex(SpritesDir + "/spr_protagonist_unmasked.png");
            var protMat = CreateOrUpdateMaterial(MaterialsDir + "/Mat_ProtagonistBillboard.mat", billboardShader, protFront);

            var protGo = new GameObject("Protagonist_192cm");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Visual_Billboard";
            quad.transform.SetParent(protGo.transform, false);
            quad.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            quad.transform.localScale = new Vector3(2.0f, 2.0f, 1f);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            var quadRenderer = quad.GetComponent<MeshRenderer>();
            quadRenderer.sharedMaterial = protMat;
            quadRenderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            quadRenderer.receiveShadows = true;
            var anim = quad.AddComponent<PixelBillboardAnimator>();
            anim.SetTextures(protFront, protBack, protSide, protUnmasked);
            anim.SetActionSprites(
                LoadTex(SpritesDir + "/spr_protagonist_front_walk1.png"),
                LoadTex(SpritesDir + "/spr_protagonist_front_walk2.png"),
                LoadTex(SpritesDir + "/spr_protagonist_back_walk1.png"),
                LoadTex(SpritesDir + "/spr_protagonist_back_walk2.png"),
                LoadTex(SpritesDir + "/spr_protagonist_side_walk1.png"),
                LoadTex(SpritesDir + "/spr_protagonist_side_walk2.png"),
                LoadTex(SpritesDir + "/spr_protagonist_chop.png"),
                LoadTex(SpritesDir + "/spr_protagonist_crouch.png"),
                LoadTex(SpritesDir + "/spr_protagonist_sit.png"));
            EditorUtility.SetDirty(anim);
            protGo.AddComponent<ProtagonistController>();
            cameraRig.SetTarget(protGo.transform);

            // World Presenter (7 zones)
            var worldGo = new GameObject("Grayport_World");
            var worldPresenter = worldGo.AddComponent<GrayportWorldPresenter>();
            worldPresenter.ConfigureMaterialsAndUrbanTextures(
                matBillboard, matAsphalt, matDirt, matMallTile, matConcrete, matBrick, matRoof,
                LoadTex(TexturesDir + "/tex_road_asphalt_marked.png"),
                LoadTex(TexturesDir + "/tex_crosswalk.png"),
                LoadTex(TexturesDir + "/tex_sidewalk_tiles.png"),
                LoadTex(TexturesDir + "/tex_storefront_24h.png"),
                LoadTex(TexturesDir + "/tex_pharmacy_front.png"),
                LoadTex(TexturesDir + "/tex_overpass_concrete.png"),
                LoadTex(TexturesDir + "/tex_frozen_river.png"),
                LoadTex(TexturesDir + "/tex_mall_shelf_wall.png"));
            worldPresenter.ConfigureSpritesAndFx(
                LoadTex(SpritesDir + "/spr_passerby_front.png"),
                LoadTex(SpritesDir + "/spr_passerby_alt1.png"),
                LoadTex(SpritesDir + "/spr_passerby_alt2.png"),
                LoadTex(SpritesDir + "/spr_laozhou_front.png"),
                LoadTex(SpritesDir + "/spr_laolang_front.png"),
                LoadTex(SpritesDir + "/spr_guard_front.png"),
                LoadTex(SpritesDir + "/spr_thug_front.png"),
                LoadTex(SpritesDir + "/spr_dog_idle.png"),
                LoadTex(SpritesDir + "/spr_dog_hostile.png"),
                LoadTex(SpritesDir + "/spr_barrel_stove.png"),
                LoadTex(SpritesDir + "/spr_barrel_stove_alt.png"),
                LoadTex(SpritesDir + "/spr_chimney_stove.png"),
                LoadTex(SpritesDir + "/spr_cardboard_stack.png"),
                LoadTex(SpritesDir + "/spr_bed_foam.png"),
                LoadTex(SpritesDir + "/spr_bed_wood.png"),
                LoadTex(SpritesDir + "/spr_windbreak_wall.png"),
                LoadTex(SpritesDir + "/spr_alert_bells.png"),
                LoadTex(SpritesDir + "/spr_storage_crate.png"),
                LoadTex(SpritesDir + "/spr_tree_stump.png"),
                LoadTex(SpritesDir + "/spr_twigs.png"),
                LoadTex(SpritesDir + "/spr_trash_bin.png"),
                LoadTex(SpritesDir + "/spr_wood_furniture.png"),
                LoadTex(SpritesDir + "/spr_rolling_shutter.png"),
                LoadTex(SpritesDir + "/spr_zoo_gate.png"),
                LoadTex(SpritesDir + "/spr_scrap_pile.png"),
                LoadTex(SpritesDir + "/spr_coal_pile.png"),
                LoadTex(SpritesDir + "/spr_atm_kiosk.png"),
                LoadTex(SpritesDir + "/spr_shop_counter.png"),
                LoadTex(SpritesDir + "/spr_radio_prop.png"),
                LoadTex(SpritesDir + "/spr_legacy_corpse.png"),
                LoadTex(SpritesDir + "/spr_memory_clue.png"),
                LoadTex(SpritesDir + "/spr_ferris_wheel.png"),
                LoadTex(SpritesDir + "/spr_glass_shards.png"),
                LoadTex(SpritesDir + "/spr_zone_signpost.png"),
                LoadTex(SpritesDir + "/spr_streetlamp.png"),
                LoadTex(SpritesDir + "/spr_abandoned_car.png"),
                LoadTex(SpritesDir + "/spr_dead_tree.png"),
                LoadTex(SpritesDir + "/spr_bus_stop.png"),
                LoadTex(SpritesDir + "/spr_subway_canopy.png"),
                LoadTex(SpritesDir + "/spr_chain_fence.png"),
                LoadTex(SpritesDir + "/spr_circus_arch.png"),
                LoadTex(SpritesDir + "/spr_bear_sign.png"),
                LoadTex(SpritesDir + "/spr_skyline_backdrop.png"),
                LoadTex(TexturesDir + "/tex_ember_soft.png"),
                LoadTex(TexturesDir + "/tex_steam_soft.png"));
            EditorUtility.SetDirty(worldPresenter);

            // Weather & Audio
            var systemsGo = new GameObject("Atmosphere_Systems");
            var weather = systemsGo.AddComponent<WeatherVisualPresenter>();
            weather.ConfigureReferences(
                dirLight,
                LoadTex(TexturesDir + "/tex_footprint_boot.png"),
                LoadTex(TexturesDir + "/tex_snow_soft.png"),
                LoadTex(TexturesDir + "/tex_rain_streak.png"));
            EditorUtility.SetDirty(weather);
            systemsGo.AddComponent<AudioAtmospherePresenter>();

            // UI Root + EventSystem (New Input System UI module)
            var uiGo = new GameObject("UI_Root");
            uiGo.AddComponent<UiRootController>();

            var eventSysGo = new GameObject("EventSystem");
            eventSysGo.AddComponent<EventSystem>();
            eventSysGo.AddComponent<InputSystemUIInputModule>();

            // Bootstrap VContainer
            var bootGo = new GameObject("App_Bootstrap");
            bootGo.AddComponent<GameLifetimeScope>();

            EditorSceneManager.SaveScene(scene, MainScenePath);

            // Set EditorBuildSettings scenes (Main = index 0, Showcase = index 1)
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true),
                new EditorBuildSettingsScene(ShowcaseScenePath, File.Exists(ShowcaseScenePath))
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ConcreteWinter] Main scene configured at {MainScenePath}");
        }

        [MenuItem("ConcreteWinter/Build/Build Windows 64-bit Executable")]
        public static void BuildWindowsPlayer()
        {
            SetupMainGameScene();

            string outputPath = Path.GetFullPath("Build/ConcreteWinter/ConcreteWinter.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[ConcreteWinter] Build failed: {report.summary.result}, errors={report.summary.totalErrors}");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[ConcreteWinter] Build succeeded -> {outputPath} ({report.summary.totalSize} bytes)");
        }

        private static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        private static Material CreateOrUpdateMaterial(string assetPath, Shader shader, Texture2D mainTex, float tileScale = -1f)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }
            if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
            if (tileScale > 0f && mat.HasProperty("_TileScale")) mat.SetFloat("_TileScale", tileScale);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "ConcreteWinterStudio";
            PlayerSettings.productName = "ConcreteWinter";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        private static void ConfigureUrpAndAlwaysIncludedShaders()
        {
            var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                SettingsDir + "/ConcreteWinter_URPAsset.asset");
            if (pipelineAsset != null)
            {
                GraphicsSettings.defaultRenderPipeline = pipelineAsset;
                QualitySettings.renderPipeline = pipelineAsset;
            }

            // Ensure custom URP shaders are never stripped in standalone builds
            string[] requiredShaders =
            {
                "ConcreteWinter/LitPixelBillboard",
                "ConcreteWinter/SnowWetGround",
                "ConcreteWinter/RoofDither",
                "ConcreteWinter/PixelWeatherParticle"
            };

            var graphicsAsset = GraphicsSettings.GetGraphicsSettings();
            var so = new SerializedObject(graphicsAsset);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop != null && prop.isArray)
            {
                foreach (string shaderName in requiredShaders)
                {
                    var sh = Shader.Find(shaderName);
                    if (sh == null) continue;
                    bool exists = false;
                    for (int i = 0; i < prop.arraySize; i++)
                    {
                        if (prop.GetArrayElementAtIndex(i).objectReferenceValue == sh)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        int idx = prop.arraySize;
                        prop.InsertArrayElementAtIndex(idx);
                        prop.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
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
