using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lumen.Editor
{
    public static class LumenBuild
    {
        private const string Root = "Assets/Lumen";
        private const string ResourcesFolder = Root + "/Resources/Lumen";
        private const string Prefabs = ResourcesFolder + "/Prefabs";
        private const string Routes = ResourcesFolder + "/Routes";
        private const string Scenes = Root + "/Scenes";
        private const string Animations = Root + "/Animations";
        private static readonly string[] SceneNames = { "MainMenu", "Tidal", "Ember", "Frost" };

        [MenuItem("Lumen Courier/Build Windows Player")]
        public static void BuildWindows()
        {
            var args = Environment.GetCommandLineArgs();
            var flag = Array.IndexOf(args, "-lumenOutput");
            var output = flag >= 0 && flag + 1 < args.Length
                ? args[flag + 1]
                : Path.Combine(Directory.GetCurrentDirectory(), "Builds", "LumenCourier", "LumenCourier.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var options = new BuildPlayerOptions
            {
                locationPathName = output,
                scenes = SceneNames.Select(name => Scenes + "/" + name + ".unity").ToArray(),
                target = BuildTarget.StandaloneWindows64,
                options = args.Contains("-lumenDevelopment") ? BuildOptions.Development : BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            Debug.Log($"LUMEN_BUILD_COMPLETE {report.summary.totalSize} bytes at {report.summary.outputPath}");
        }

        [MenuItem("Lumen Courier/Open Main Menu Scene")]
        private static void OpenMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Scenes + "/MainMenu.unity");
        }

        public static void GenerateAndBuild()
        {
            Generate();
            BuildWindows();
        }

        // The serialized project is checked in. This method lets the art and prefabs be regenerated deliberately.
        public static void Generate()
        {
            foreach (var directory in new[] { Prefabs, Routes, Scenes, Animations })
                Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            PlayerSettings.productName = "Lumen Courier";
            PlayerSettings.companyName = "Lumen Courier";
            PlayerSettings.bundleVersion = "1.2.0";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = false;
            ImportTextures();
            var controller = MakeController();
            var courier = MakePrefab<Courier>("Courier", Sprite("Run0"), 5, new Vector2(.72f, 1.28f),
                new Vector2(.12f, .68f), animator: controller);
            var hurdle = MakePrefab<GroundHazard>("GroundHazard", Sprite("GroundHazard"), 4,
                new Vector2(.99f, .65f), new Vector2(.03f, .01f));
            var drone = MakePrefab<AirHazard>("AirHazard", Sprite("AirHazard"), 4, new Vector2(1.02f, .41f),
                new Vector2(0f, -.02f), frequency: 5.2f, height: .14f);
            var signal = MakePrefab<Signal>("Signal", Sprite("Signal"), 3, new Vector2(.42f, .53f),
                Vector2.zero, frequency: 3.9f, height: .10f);
            var heart = MakePrefab<HeartCell>("HeartCell", Sprite("HeartCell"), 4, new Vector2(.51f, .52f),
                Vector2.zero, frequency: 3.6f, height: .10f);
            var routes = new[]
            {
                MakeRoute("Tidal", "Tidal Observatory", "Cross the rooftops of a submerged observatory district.",
                    "Flooded rooftops  /  balanced pace", 0xa6f1d8, 7.0f, 22f, .15f),
                MakeRoute("Ember", "Ember Viaduct", "A fast dispatch above the old furnace line.",
                    "Furnace cliffs  /  higher speed", 0xffc089, 8.3f, 24f, .18f),
                MakeRoute("Frost", "Frost Archive", "Glide across the low-gravity ice archive.",
                    "Glacier vaults  /  lower gravity", 0xb9ccff, 6.7f, 17.5f, .13f)
            };
            WriteScene("MainMenu", () => new GameObject("Courier service").AddComponent<MainMenu>());
            foreach (var route in routes)
            {
                WriteScene(route.sceneName, () =>
                {
                    var director = new GameObject(route.displayName).AddComponent<RunDirector>();
                    var properties = new SerializedObject(director);
                    properties.FindProperty("route").objectReferenceValue = route;
                    properties.FindProperty("courierPrefab").objectReferenceValue = courier;
                    properties.FindProperty("groundHazardPrefab").objectReferenceValue = hurdle;
                    properties.FindProperty("airHazardPrefab").objectReferenceValue = drone;
                    properties.FindProperty("signalPrefab").objectReferenceValue = signal;
                    properties.FindProperty("heartPrefab").objectReferenceValue = heart;
                    properties.ApplyModifiedPropertiesWithoutUndo();
                });
            }
            EditorBuildSettings.scenes = SceneNames.Select(name => new EditorBuildSettingsScene(Scenes + "/" + name + ".unity", true)).ToArray();
            EditorSceneManager.OpenScene(Scenes + "/MainMenu.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("LUMEN_ASSETS_GENERATED");
        }

        private static void WriteScene(string name, Action populate)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var obj = new GameObject("Main Camera") { tag = "MainCamera" };
            obj.transform.position = new Vector3(0f, 0f, -10f);
            var camera = obj.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CourierUi.Night;
            obj.AddComponent<AudioListener>();
            populate();
            EditorSceneManager.SaveScene(scene, Scenes + "/" + name + ".unity");
        }

        private static Route MakeRoute(string name, string title, string description, string note,
            int accent, float speed, float gravity, float acceleration)
        {
            var path = Routes + "/" + name + ".asset";
            var route = AssetDatabase.LoadAssetAtPath<Route>(path);
            if (!route)
            {
                route = ScriptableObject.CreateInstance<Route>();
                AssetDatabase.CreateAsset(route, path);
            }
            route.sceneName = name;
            route.displayName = title;
            route.description = description;
            route.terrainNote = note;
            route.sky = Sprite(name + "Sky", ".jpg");
            route.distantSkyline = Sprite(name + "Far");
            route.nearSkyline = Sprite(name + "Near");
            route.track = Sprite(name + "Track");
            route.accent = CourierUi.Rgb(accent);
            route.startingSpeed = speed;
            route.gravity = gravity;
            route.acceleration = acceleration;
            EditorUtility.SetDirty(route);
            return route;
        }

        private static T MakePrefab<T>(string name, Sprite sprite, int order, Vector2 size, Vector2 offset,
            float frequency = 0f, float height = 0f, RuntimeAnimatorController animator = null) where T : MonoBehaviour
        {
            var item = new GameObject(name);
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (animator != null)
            {
                item.AddComponent<Animator>().runtimeAnimatorController = animator;
                var capsule = item.AddComponent<CapsuleCollider2D>();
                capsule.isTrigger = true;
                capsule.size = size;
                capsule.offset = offset;
            }
            else
            {
                var box = item.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = size;
                box.offset = offset;
            }
            var component = item.AddComponent<T>();
            if (component is Interactable)
            {
                var properties = new SerializedObject(component);
                properties.FindProperty("driftFrequency").floatValue = frequency;
                properties.FindProperty("driftHeight").floatValue = height;
                properties.ApplyModifiedPropertiesWithoutUndo();
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(item, Prefabs + "/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(item);
            return prefab.GetComponent<T>();
        }

        private static void ImportTextures()
        {
            foreach (var path in Directory.GetFiles(ResourcesFolder).Where(file => file.EndsWith(".png") || file.EndsWith(".jpg")))
            {
                var assetPath = path.Replace('\\', '/');
                var name = Path.GetFileNameWithoutExtension(path);
                var raw = name == "Cover" || name == "MenuShade" || name.EndsWith("Brief");
                var courier = char.IsDigit(name[name.Length - 1]);
                var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                var previous = EditorJsonUtility.ToJson(importer);
                importer.textureType = raw ? TextureImporterType.Default : TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = courier ? 212f : name switch
                {
                    "PulseBolt" => 114f,
                    "HeartCell" => 134f,
                    _ => 88f
                };
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = path.EndsWith(".png");
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)(courier ? SpriteAlignment.Custom : SpriteAlignment.Center);
                settings.spritePivot = courier ? new Vector2(.65f, .08f) : new Vector2(.5f, .5f);
                importer.SetTextureSettings(settings);
                if (previous != EditorJsonUtility.ToJson(importer))
                    importer.SaveAndReimport();
            }
        }

        private static Sprite Sprite(string name, string suffix = ".png")
            => AssetDatabase.LoadAssetAtPath<Sprite>(ResourcesFolder + "/" + name + suffix);

        private static AnimatorController MakeController()
        {
            var path = Animations + "/Courier.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path))
                AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dashing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Crouching", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Firing", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("DefeatFalling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "RunPace", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
            });
            var machine = controller.layers[0].stateMachine;
            var run = AddState(machine, "Run", 8, 18, true, new Vector3(260f, 15f));
            run.speedParameter = "RunPace";
            run.speedParameterActive = true;
            var jump = AddState(machine, "Jump", 2, 8, true, new Vector3(260f, 100f));
            var dash = AddState(machine, "Dash", 2, 12, true, new Vector3(260f, 185f));
            var hit = AddState(machine, "Hit", 2, 8, false, new Vector3(535f, 100f));
            var death = AddState(machine, "Death", 4, 9, false, new Vector3(535f, 185f));
            var crouch = AddState(machine, "Crouch", 2, 6, true, new Vector3(260f, 275f));
            var shoot = AddState(machine, "Shoot", 2, 13, false, new Vector3(535f, 275f));
            var fall = AddState(machine, "DefeatFall", 2, 10, true, new Vector3(535f, 20f), "Hit");
            machine.defaultState = run;
            Setup(machine.AddAnyStateTransition(death), false, ("Dead", true));
            Setup(machine.AddAnyStateTransition(fall), false, ("DefeatFalling", true), ("Dead", false));
            Setup(machine.AddAnyStateTransition(hit), false, ("Hit", true), ("Dead", false), ("DefeatFalling", false));
            Setup(machine.AddAnyStateTransition(shoot), false, ("Firing", true), ("Dead", false),
                ("DefeatFalling", false), ("Crouching", false), ("Dashing", false));
            Setup(run.AddTransition(dash), false, ("Dashing", true));
            Setup(run.AddTransition(crouch), false, ("Crouching", true));
            Setup(run.AddTransition(jump), false, ("Airborne", true));
            Setup(jump.AddTransition(dash), false, ("Dashing", true));
            Setup(jump.AddTransition(crouch), false, ("Crouching", true));
            Setup(jump.AddTransition(run), false, ("Airborne", false));
            Setup(dash.AddTransition(crouch), false, ("Dashing", false), ("Crouching", true));
            Setup(dash.AddTransition(jump), false, ("Dashing", false), ("Airborne", true));
            Setup(dash.AddTransition(run), false, ("Dashing", false), ("Airborne", false));
            Setup(crouch.AddTransition(dash), false, ("Dashing", true));
            Setup(crouch.AddTransition(jump), false, ("Airborne", true));
            Setup(crouch.AddTransition(run), false, ("Crouching", false));
            Setup(shoot.AddTransition(dash), false, ("Dashing", true));
            Setup(shoot.AddTransition(crouch), false, ("Crouching", true));
            Setup(shoot.AddTransition(jump), true, ("Airborne", true));
            Setup(shoot.AddTransition(run), true, ("Airborne", false));
            Setup(hit.AddTransition(dash), true, ("Dashing", true));
            Setup(hit.AddTransition(crouch), true, ("Crouching", true));
            Setup(hit.AddTransition(jump), true, ("Airborne", true));
            Setup(hit.AddTransition(run), true, ("Airborne", false));
            return controller;
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, int frames, int rate,
            bool loop, Vector3 position, string spritePrefix = null)
        {
            var state = machine.AddState(name, position);
            var path = Animations + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = rate;
            var keys = new ObjectReferenceKeyframe[frames + 1];
            for (var i = 0; i <= frames; i++)
            {
                var frame = loop ? i % frames : Mathf.Min(i, frames - 1);
                keys[i] = new ObjectReferenceKeyframe { time = i / (float)rate, value = Sprite((spritePrefix ?? name) + frame) };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            state.motion = clip;
            return state;
        }

        private static void Setup(AnimatorStateTransition transition, bool exit,
            params (string Name, bool Value)[] conditions)
        {
            transition.duration = 0f;
            transition.hasExitTime = exit;
            transition.exitTime = 1f;
            transition.canTransitionToSelf = false;
            foreach (var (name, value) in conditions)
                transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, name);
        }
    }
}
