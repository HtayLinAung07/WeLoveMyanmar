using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Eldoria.Editor
{
    /// <summary>Import and inspect user supplied Mixamo FBX files.</summary>
    public static class MixamoAssetSetup
    {
        private const string AssetFolder = "Assets/Art/Mixamo/";
        private const string CharacterPath = AssetFolder + "Ch31_nonPBR.fbx";
        private const string ControllerPath = AssetFolder + "BaganHumanoid.controller";
        private const string PrefabPath = "Assets/Resources/Prefabs/BaganTraveler.prefab";
        private static readonly string[] FbxFiles =
        {
            "Ch31_nonPBR.fbx", "Ascending Stairs.fbx", "Fast Run.fbx", "Running Backward.fbx",
            "Jumping.fbx", "Sitting.fbx", "Sitting (1).fbx", "Sitting Idle.fbx",
            "Standing W_Briefcase Idle.fbx",
            "Walking.fbx", "Walking (1).fbx", "Start Walking.fbx", "Stop Walking.fbx",
            "Female Start Walking.fbx", "Female Stop Walking.fbx", "Injured Walking.fbx",
            "Right Strafe Walking.fbx", "Walking With Shopping Bag.fbx",
            "Walking Left Turn.fbx", "Walking Turn 180.fbx", "Praying.fbx"
        };

        [MenuItem("Eldoria/Inspect Mixamo assets")]
        public static void InspectAssets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string file in FbxFiles)
            {
                string path = AssetFolder + file;
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogWarning("Mixamo asset is missing or not imported: " + path);
                    continue;
                }

                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                AnimationClip[] clips = subAssets.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
                Avatar[] avatars = subAssets.OfType<Avatar>().ToArray();
                Debug.Log("Mixamo FBX: " + file + " | rig=" + importer.animationType + " | avatarSetup=" + importer.avatarSetup +
                    " | clips=" + string.Join(", ", clips.Select(c => c.name)) +
                    " | avatars=" + string.Join(", ", avatars.Select(a => a.name + " (valid=" + a.isValid + ", human=" + a.isHuman + ")")));
            }
        }

        [MenuItem("Eldoria/Configure Mixamo Humanoid rigs")]
        public static void ConfigureHumanoidRigs()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ModelImporter characterImporter = AssetImporter.GetAtPath(CharacterPath) as ModelImporter;
            if (characterImporter == null) throw new System.Exception("Missing Mixamo character FBX: " + CharacterPath);

            characterImporter.animationType = ModelImporterAnimationType.Human;
            characterImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            characterImporter.importAnimation = true;
            characterImporter.optimizeGameObjects = false;
            characterImporter.SaveAndReimport();

            Avatar sourceAvatar = AssetDatabase.LoadAllAssetsAtPath(CharacterPath).OfType<Avatar>().FirstOrDefault(a => a.isValid && a.isHuman);
            if (sourceAvatar == null) throw new System.Exception("Unity could not create a valid Humanoid Avatar from " + CharacterPath);

            foreach (string file in FbxFiles)
            {
                if (file == "Ch31_nonPBR.fbx") continue;
                string path = AssetFolder + file;
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = sourceAvatar;
                importer.importAnimation = true;
                SetClipLooping(importer, file);
                importer.SaveAndReimport();
            }

            Avatar verifiedAvatar = AssetDatabase.LoadAllAssetsAtPath(CharacterPath).OfType<Avatar>().FirstOrDefault(a => a.isValid && a.isHuman);
            Debug.Log("Mixamo Humanoid rig setup: avatar=" + (verifiedAvatar != null ? verifiedAvatar.name : "MISSING"));
            InspectAssets();

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            if (model != null)
            {
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                Debug.Log("Mixamo character renderers: " + string.Join(" | ", renderers.Select(r => r.name + " [" + string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "null")) + "]")));
                Animator animator = model.GetComponent<Animator>();
                Debug.Log("Mixamo character Animator present: " + (animator != null));
            }
        }

        [MenuItem("Eldoria/Setup Mixamo character")]
        public static void SetupMixamoCharacter()
        {
            ConfigureHumanoidRigs();
            AnimatorController controller = CreateAnimatorController();
            CreateCharacterPrefab(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Mixamo character ready. Player prefab: " + PrefabPath + " | Animator: " + ControllerPath);
        }

        [MenuItem("Eldoria/Build Windows with Mixamo character")]
        public static void BuildWindowsWithMixamoCharacter()
        {
            SetupMixamoCharacter();
            ProjectSetup.BuildWindows();
        }

        private static void SetClipLooping(ModelImporter importer, string file)
        {
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            bool loop = file == "Ascending Stairs.fbx" || file == "Standing W_Briefcase Idle.fbx" || file == "Walking.fbx" || file == "Walking (1).fbx" || file == "Fast Run.fbx" ||
                file == "Running Backward.fbx" || file == "Sitting Idle.fbx" || file == "Injured Walking.fbx" ||
                file == "Right Strafe Walking.fbx" || file == "Walking With Shopping Bag.fbx" || file == "Praying.fbx";
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = loop;
                clips[i].loopPose = loop;
            }
            importer.clipAnimations = clips;
        }

        private static AnimationClip LoadClip(string file)
        {
            string path = AssetFolder + file;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        private static AnimatorController CreateAnimatorController()
        {
            AnimationClip walk = LoadClip("Walking.fbx");
            AnimationClip startWalking = LoadClip("Start Walking.fbx");
            AnimationClip stopWalking = LoadClip("Stop Walking.fbx");
            AnimationClip climb = LoadClip("Ascending Stairs.fbx");
            AnimationClip run = LoadClip("Fast Run.fbx");
            AnimationClip jump = LoadClip("Jumping.fbx");
            AnimationClip sitDown = LoadClip("Sitting.fbx");
            AnimationClip standUp = LoadClip("Sitting (1).fbx");
            AnimationClip sitIdle = LoadClip("Sitting Idle.fbx");
            AnimationClip standingIdle = LoadClip("Standing W_Briefcase Idle.fbx");
            AnimationClip prayer = LoadClip("Praying.fbx");
            if (walk == null || startWalking == null || stopWalking == null || climb == null || run == null || jump == null || sitDown == null || standUp == null || sitIdle == null || standingIdle == null || prayer == null)
                throw new System.Exception("One or more required Mixamo animation clips did not import. Check the Mixamo import log.");

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
                AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Running", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Seated", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Climb", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("SitDown", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("StandUp", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Praying", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = machine.AddState("Idle");
            machine.defaultState = idle;
            idle.motion = standingIdle;
            idle.iKOnFeet = true;
            AnimatorState walkStart = machine.AddState("Start Walking");
            walkStart.motion = startWalking;
            walkStart.iKOnFeet = true;
            AnimatorState walking = machine.AddState("Walk");
            walking.motion = walk;
            walking.iKOnFeet = true;
            AnimatorState walkStop = machine.AddState("Stop Walking");
            walkStop.motion = stopWalking;
            walkStop.iKOnFeet = true;
            AnimatorState climbing = machine.AddState("Climb Stairs");
            climbing.motion = climb;
            AnimatorState running = machine.AddState("Run");
            running.motion = run;
            running.iKOnFeet = true;
            AnimatorState jumping = machine.AddState("Jump");
            jumping.motion = jump;
            AnimatorState sitEntry = machine.AddState("Sit Down");
            sitEntry.motion = sitDown;
            AnimatorState seated = machine.AddState("Sitting Idle");
            seated.motion = sitIdle;
            AnimatorState standEntry = machine.AddState("Stand Up");
            standEntry.motion = standUp;
            AnimatorState prayerState = machine.AddState("Prayer");
            prayerState.motion = prayer;

            AddCondition(walking.AddTransition(idle), AnimatorConditionMode.Less, 0.08f, "MoveSpeed");
            AddCondition(idle.AddTransition(walkStart), AnimatorConditionMode.Greater, 0.08f, "MoveSpeed");
            SetExitTransition(walkStart.AddTransition(walking));
            AddCondition(walking.AddTransition(running), AnimatorConditionMode.If, 0f, "Running");
            AddCondition(running.AddTransition(walking), AnimatorConditionMode.IfNot, 0f, "Running");
            AddCondition(walking.AddTransition(walkStop), AnimatorConditionMode.Less, 0.08f, "MoveSpeed");
            SetExitTransition(walkStop.AddTransition(idle));

            AnimatorStateTransition jumpTransition = machine.AddAnyStateTransition(jumping);
            jumpTransition.hasExitTime = false;
            jumpTransition.duration = 0.08f;
            jumpTransition.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            SetExitTransition(jumping.AddTransition(idle));

            AnimatorStateTransition climbTransition = machine.AddAnyStateTransition(climbing);
            climbTransition.hasExitTime = false;
            climbTransition.duration = 0.12f;
            climbTransition.AddCondition(AnimatorConditionMode.If, 0f, "Climb");
            SetExitTransition(climbing.AddTransition(idle));

            AnimatorStateTransition sitTransition = machine.AddAnyStateTransition(sitEntry);
            sitTransition.hasExitTime = false;
            sitTransition.duration = 0.12f;
            sitTransition.AddCondition(AnimatorConditionMode.If, 0f, "SitDown");
            SetExitTransition(sitEntry.AddTransition(seated));
            AnimatorStateTransition standTransition = machine.AddAnyStateTransition(standEntry);
            standTransition.hasExitTime = false;
            standTransition.duration = 0.12f;
            standTransition.AddCondition(AnimatorConditionMode.If, 0f, "StandUp");
            SetExitTransition(standEntry.AddTransition(idle));
            AnimatorStateTransition finishSitting = seated.AddTransition(standEntry);
            finishSitting.hasExitTime = false;
            finishSitting.duration = 0.12f;
            finishSitting.AddCondition(AnimatorConditionMode.If, 0f, "StandUp");

            AnimatorStateTransition beginPrayer = machine.AddAnyStateTransition(prayerState);
            beginPrayer.hasExitTime = false;
            beginPrayer.duration = 0.18f;
            beginPrayer.AddCondition(AnimatorConditionMode.If, 0f, "Praying");
            AnimatorStateTransition finishPrayer = prayerState.AddTransition(idle);
            finishPrayer.hasExitTime = false;
            finishPrayer.duration = 0.18f;
            finishPrayer.AddCondition(AnimatorConditionMode.IfNot, 0f, "Praying");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddCondition(AnimatorStateTransition transition, AnimatorConditionMode mode, float threshold, string parameter)
        {
            transition.hasExitTime = false;
            transition.duration = 0.12f;
            transition.AddCondition(mode, threshold, parameter);
        }

        private static void SetExitTransition(AnimatorStateTransition transition)
        {
            transition.hasExitTime = true;
            transition.exitTime = 0.88f;
            transition.duration = 0.12f;
        }

        private static void CreateCharacterPrefab(AnimatorController controller)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            if (model == null) throw new System.Exception("Could not load Mixamo character model: " + CharacterPath);
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(CharacterPath).OfType<Avatar>().FirstOrDefault(a => a.isValid && a.isHuman);
            if (avatar == null) throw new System.Exception("The imported Mixamo character has no valid Humanoid Avatar.");

            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (instance == null) instance = Object.Instantiate(model);
            try
            {
                instance.name = "Bagan Traveler";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}

// Keeps the editor build setup versioned with the updated Mixamo animation controller.
