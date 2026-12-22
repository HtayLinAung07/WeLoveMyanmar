using UnityEngine;

namespace Eldoria
{
    /// <summary>
    /// Animation and expression helpers shared by the imported Mixamo traveler
    /// and the procedural fallback avatar.
    /// </summary>
    public sealed class ProceduralAvatar : MonoBehaviour
    {
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;

        private Transform visualRoot;
        private Transform torso;
        private Transform head;
        private Transform leftEye;
        private Transform rightEye;
        private Transform leftBrow;
        private Transform rightBrow;
        private Transform mouth;
        private Animator humanoidAnimator;
        private Transform humanoidRightUpperArm;
        private Transform humanoidRightLowerArm;
        private Transform humanoidRightHand;
        private Transform humanoidLeftUpperArm;
        private Transform humanoidLeftLowerArm;
        private Transform humanoidLeftHand;
        private Transform humanoidHips;
        private Transform humanoidSpine;
        private Transform humanoidChest;
        private Transform humanoidHead;
        private Transform humanoidLeftUpperLeg;
        private Transform humanoidRightUpperLeg;
        private Transform humanoidLeftLowerLeg;
        private Transform humanoidRightLowerLeg;
        private Quaternion hipsRestRotation;
        private Quaternion spineRestRotation;
        private Quaternion chestRestRotation;
        private Quaternion headRestRotation;
        private Quaternion leftUpperLegRestRotation;
        private Quaternion rightUpperLegRestRotation;
        private Quaternion leftLowerLegRestRotation;
        private Quaternion rightLowerLegRestRotation;
        private Quaternion leftUpperArmRestRotation;
        private Quaternion rightUpperArmRestRotation;
        private Quaternion leftLowerArmRestRotation;
        private Quaternion rightLowerArmRestRotation;
        private Quaternion leftHandRestRotation;
        private Quaternion rightHandRestRotation;
        private Vector3 hipsRestPosition;
        private Vector3 leftEyeScale;
        private Vector3 rightEyeScale;
        private Vector3 torsoRest;
        private float phase;
        private float nextBlink = 3f;
        private float blinkRemaining;
        private float gestureRemaining;
        private int gesture;
        private bool seated;
        private bool fallen;
        private bool praying;
        private bool horseRidingPose;
        public bool IsSeated { get { return seated || fallen; } }
        public bool IsFallen { get { return fallen; } }

        public void Configure(Transform visuals, Transform torsoPivot, Transform headPivot,
            Transform eyeLeft, Transform eyeRight, Transform browLeft, Transform browRight, Transform mouthTransform)
        {
            visualRoot = visuals;
            torso = torsoPivot;
            head = headPivot;
            leftEye = eyeLeft;
            rightEye = eyeRight;
            leftBrow = browLeft;
            rightBrow = browRight;
            mouth = mouthTransform;
            if (leftEye != null) leftEyeScale = leftEye.localScale;
            if (rightEye != null) rightEyeScale = rightEye.localScale;
            if (torso != null) torsoRest = torso.localPosition;
            phase = Random.Range(0f, 6.28f);
            nextBlink = Random.Range(1.4f, 4.6f);
        }

        public void ConfigureHumanoid(Animator animator)
        {
            humanoidAnimator = animator;
            if (humanoidAnimator == null) return;
            humanoidAnimator.applyRootMotion = false;
            humanoidAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            humanoidAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            humanoidRightUpperArm = humanoidAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            humanoidRightLowerArm = humanoidAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            humanoidRightHand = humanoidAnimator.GetBoneTransform(HumanBodyBones.RightHand);
            humanoidLeftUpperArm = humanoidAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            humanoidLeftLowerArm = humanoidAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            humanoidLeftHand = humanoidAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
            humanoidHips = humanoidAnimator.GetBoneTransform(HumanBodyBones.Hips);
            humanoidSpine = humanoidAnimator.GetBoneTransform(HumanBodyBones.Spine);
            humanoidChest = humanoidAnimator.GetBoneTransform(HumanBodyBones.Chest);
            humanoidHead = humanoidAnimator.GetBoneTransform(HumanBodyBones.Head);
            humanoidLeftUpperLeg = humanoidAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            humanoidRightUpperLeg = humanoidAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            humanoidLeftLowerLeg = humanoidAnimator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            humanoidRightLowerLeg = humanoidAnimator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            hipsRestRotation = LocalRotation(humanoidHips);
            spineRestRotation = LocalRotation(humanoidSpine);
            chestRestRotation = LocalRotation(humanoidChest);
            headRestRotation = LocalRotation(humanoidHead);
            leftUpperLegRestRotation = LocalRotation(humanoidLeftUpperLeg);
            rightUpperLegRestRotation = LocalRotation(humanoidRightUpperLeg);
            leftLowerLegRestRotation = LocalRotation(humanoidLeftLowerLeg);
            rightLowerLegRestRotation = LocalRotation(humanoidRightLowerLeg);
            leftUpperArmRestRotation = LocalRotation(humanoidLeftUpperArm);
            rightUpperArmRestRotation = LocalRotation(humanoidRightUpperArm);
            leftLowerArmRestRotation = LocalRotation(humanoidLeftLowerArm);
            rightLowerArmRestRotation = LocalRotation(humanoidRightLowerArm);
            leftHandRestRotation = LocalRotation(humanoidLeftHand);
            rightHandRestRotation = LocalRotation(humanoidRightHand);
            if (humanoidHips != null) hipsRestPosition = humanoidHips.localPosition;
            leftArm = rightArm = leftLeg = rightLeg = null;
            visualRoot = torso = head = leftEye = rightEye = leftBrow = rightBrow = mouth = null;
        }

        public void ConfigureHumanoidFace(Transform eyeLeft, Transform eyeRight, Transform browLeft, Transform browRight)
        {
            leftEye = eyeLeft;
            rightEye = eyeRight;
            leftBrow = browLeft;
            rightBrow = browRight;
            leftEyeScale = leftEye != null ? leftEye.localScale : Vector3.one;
            rightEyeScale = rightEye != null ? rightEye.localScale : Vector3.one;
        }

        public void SetVisible(bool visible)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = visible;
        }

        public void SetSeated(bool value)
        {
            if (seated == value && !fallen && humanoidAnimator != null) return;
            fallen = false;
            seated = value;
            if (humanoidAnimator == null) return;
            humanoidAnimator.speed = 1f;
            humanoidAnimator.SetBool("Seated", value);
            humanoidAnimator.ResetTrigger("SitDown");
            humanoidAnimator.ResetTrigger("StandUp");
            humanoidAnimator.SetTrigger(value ? "SitDown" : "StandUp");
        }

        public void SetHorseRidingPose(bool value)
        {
            horseRidingPose = value;
            if (value && humanoidAnimator == null)
            {
                if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-62f, 0f, -7f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-62f, 0f, 7f);
            }
        }

        public void SetFallen(bool value)
        {
            if (fallen == value) return;
            fallen = value;
            if (value) seated = false;
            if (humanoidAnimator == null) return;
            humanoidAnimator.ResetTrigger("SitDown");
            humanoidAnimator.ResetTrigger("StandUp");
            humanoidAnimator.SetBool("Seated", false);
            if (value)
            {
                humanoidAnimator.SetFloat("MoveSpeed", 0f);
                humanoidAnimator.SetBool("Running", false);
            }
            humanoidAnimator.speed = 1f;
        }

        public void SetPraying(bool value)
        {
            praying = value;
            if (value) seated = false;
            if (humanoidAnimator != null) humanoidAnimator.SetBool("Praying", value);
        }

        public void PlayClimb()
        {
            if (humanoidAnimator == null) return;
            humanoidAnimator.ResetTrigger("Climb");
            humanoidAnimator.SetTrigger("Climb");
        }

        public void PlayGreeting()
        {
            gesture = 1;
            gestureRemaining = 1.05f;
        }

        public void PlayAttack()
        {
            gesture = 2;
            gestureRemaining = 0.28f;
        }

        public void PlayJump()
        {
            if (humanoidAnimator != null) humanoidAnimator.SetTrigger("Jump");
        }

        public void Animate(float speed, bool running)
        {
            float dt = Time.unscaledDeltaTime;
            phase += dt;
            if (fallen)
            {
                if (humanoidAnimator != null)
                {
                    humanoidAnimator.SetFloat("MoveSpeed", 0f, 0.14f, dt);
                    humanoidAnimator.SetBool("Running", false);
                }
                return;
            }
            if (humanoidAnimator != null)
            {
                humanoidAnimator.SetFloat("MoveSpeed", Mathf.Clamp01(speed / 7.2f), 0.12f, dt);
                humanoidAnimator.SetBool("Running", running);
                humanoidAnimator.SetBool("Seated", seated);
                return;
            }

            float movement = Mathf.Clamp01(speed / 4f);
            float breathing = Mathf.Sin(phase * 2.1f) * 0.012f;
            if (torso != null)
            {
                torso.localPosition = torsoRest + Vector3.up * breathing;
                float lean = seated ? 1.5f : (running ? -4.5f : -movement * 1.5f);
                torso.localRotation = Quaternion.Euler(lean + Mathf.Sin(phase * 3f) * 0.45f, 0f, Mathf.Sin(phase * 1.7f) * (seated ? 0.7f : 1.0f));
            }

            if (seated)
            {
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-68f, 0f, -12f), dt * 8f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-68f, 0f, 12f), dt * 8f);
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(74f, 0f, 0f), dt * 8f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(74f, 0f, 0f), dt * 8f);
                AnimateFace(0f, false, dt);
                return;
            }

            if (praying)
            {
                if (torso != null) torso.localRotation = Quaternion.Euler(12f + Mathf.Sin(phase * 1.5f) * 1.3f, 0f, 0f);
                if (head != null) head.localRotation = Quaternion.Euler(17f + Mathf.Sin(phase * 1.5f) * 1.1f, 0f, 0f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-32f, 0f, -38f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-32f, 0f, 38f);
                AnimateFace(0f, false, dt);
                return;
            }

            float swing = Mathf.Sin(phase * (running ? 12f : 8f)) * (running ? 36f : 24f) * movement;
            float armWave = 0f;
            if (gestureRemaining > 0f)
            {
                gestureRemaining = Mathf.Max(0f, gestureRemaining - dt);
                float fade = gesture == 1 ? Mathf.Clamp01(gestureRemaining / 0.28f) : Mathf.Clamp01(gestureRemaining / 0.16f);
                armWave = gesture == 1
                    ? Mathf.Lerp(0f, 72f + Mathf.Sin(phase * 17f) * 12f, fade)
                    : Mathf.Lerp(0f, -82f, fade);
            }

            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(swing, 0f, movement * 5f);
            if (rightArm != null)
            {
                Quaternion walkPose = Quaternion.Euler(-swing, 0f, -movement * 5f);
                if (gestureRemaining > 0f)
                {
                    Quaternion gesturePose = gesture == 1
                        ? Quaternion.Euler(-25f, 0f, armWave)
                        : Quaternion.Euler(armWave, 0f, -16f);
                    rightArm.localRotation = Quaternion.Slerp(walkPose, gesturePose, Mathf.Clamp01(gestureRemaining * 5f));
                }
                else rightArm.localRotation = walkPose;
            }
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);

            if (visualRoot != null)
            {
                float step = movement * (running ? 0.045f : 0.025f);
                visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(phase * (running ? 12f : 8f))) * step, 0f);
            }
            AnimateFace(speed, running, dt);
        }

        private void LateUpdate()
        {
            if (humanoidAnimator == null) return;
            if (fallen) return;

            if (horseRidingPose && seated)
            {
                ApplyHorseReinsPose();
                return;
            }

            // The humanoid Prayer state plays the user's imported Praying.fbx clip.
            // The simple fallback avatar still uses its procedural prayer pose.
            if (praying) return;

            if (!seated && !humanoidAnimator.IsInTransition(0) && humanoidAnimator.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
                AnimateHumanoidIdle();

            if (gestureRemaining <= 0f) return;
            gestureRemaining = Mathf.Max(0f, gestureRemaining - Time.unscaledDeltaTime);
            float fade = Mathf.Clamp01(gestureRemaining / (gesture == 1 ? 0.30f : 0.16f));
            float wave = Mathf.Sin(phase * 18f) * 14f;
            if (humanoidRightUpperArm != null)
            {
                Quaternion offset = gesture == 1
                    ? Quaternion.Euler(-34f * fade, 0f, 54f * fade)
                    : Quaternion.Euler(-78f * fade, 0f, -12f * fade);
                humanoidRightUpperArm.localRotation = humanoidRightUpperArm.localRotation * offset;
            }
            if (humanoidRightLowerArm != null)
            {
                Quaternion offset = gesture == 1
                    ? Quaternion.Euler(-8f * fade, 0f, (-62f + wave) * fade)
                    : Quaternion.Euler(-18f * fade, 0f, 3f * fade);
                humanoidRightLowerArm.localRotation = humanoidRightLowerArm.localRotation * offset;
            }
            if (gesture == 1 && humanoidRightHand != null)
                humanoidRightHand.localRotation = humanoidRightHand.localRotation * Quaternion.Euler(0f, 0f, wave * 0.5f * fade);
        }

        private void ApplyHorseReinsPose()
        {
            // The reins run from the horse's bit to these two forward hand anchors.
            // Solve the arms after the animation controller so both hands stay on them
            // while the rider and seat move together.
            Vector3 leftTarget = transform.TransformPoint(new Vector3(-0.29f, 0.88f, 0.34f));
            Vector3 rightTarget = transform.TransformPoint(new Vector3(0.29f, 0.88f, 0.34f));
            PoseArmTo(humanoidLeftUpperArm, humanoidLeftLowerArm, humanoidLeftHand, leftTarget, -1f);
            PoseArmTo(humanoidRightUpperArm, humanoidRightLowerArm, humanoidRightHand, rightTarget, 1f);
        }

        private void PoseArmTo(Transform upper, Transform lower, Transform hand, Vector3 target, float side)
        {
            if (upper == null || lower == null || hand == null) return;
            Vector3 shoulder = upper.position;
            float upperLength = Vector3.Distance(shoulder, lower.position);
            float lowerLength = Vector3.Distance(lower.position, hand.position);
            if (upperLength < 0.02f || lowerLength < 0.02f) return;

            Vector3 toTarget = target - shoulder;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.005f,
                upperLength + lowerLength - 0.005f);
            Vector3 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : transform.forward;
            Vector3 preferredElbow = transform.right * side * 0.85f + Vector3.down * 0.25f - transform.forward * 0.35f;
            Vector3 bend = preferredElbow - direction * Vector3.Dot(preferredElbow, direction);
            if (bend.sqrMagnitude < 0.001f) bend = Vector3.Cross(direction, transform.up);
            bend.Normalize();

            float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
            float outward = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 elbowTarget = shoulder + direction * along + bend * outward;
            Quaternion upperDelta = Quaternion.FromToRotation(lower.position - shoulder, elbowTarget - shoulder);
            upper.rotation = upperDelta * upper.rotation;

            Vector3 lowerToHand = hand.position - lower.position;
            Vector3 lowerToTarget = target - lower.position;
            if (lowerToHand.sqrMagnitude > 0.0001f && lowerToTarget.sqrMagnitude > 0.0001f)
            {
                Quaternion lowerDelta = Quaternion.FromToRotation(lowerToHand, lowerToTarget);
                lower.rotation = lowerDelta * lower.rotation;
            }
        }

        private void AnimateHumanoidIdle()
        {
            float time = Time.unscaledTime;
            float sway = Mathf.Sin(time * 0.72f);
            float breathe = Mathf.Sin(time * 1.55f);
            if (humanoidHips != null)
            {
                humanoidHips.localPosition = hipsRestPosition + Vector3.up * (0.004f * breathe);
                humanoidHips.localRotation = hipsRestRotation * Quaternion.Euler(0f, 0.4f * sway, 0.7f * sway);
            }
            if (humanoidSpine != null)
                humanoidSpine.localRotation = spineRestRotation * Quaternion.Euler(0.65f * breathe, 0f, 0.4f * sway);
            if (humanoidChest != null)
                humanoidChest.localRotation = chestRestRotation * Quaternion.Euler(0.75f * breathe, 0f, -0.35f * sway);
            if (humanoidHead != null)
                humanoidHead.localRotation = headRestRotation * Quaternion.Euler(-0.25f * breathe, 0.45f * sway, 0.2f * sway);
            if (humanoidLeftUpperLeg != null)
                humanoidLeftUpperLeg.localRotation = leftUpperLegRestRotation * Quaternion.Euler(1.15f * sway, 0f, 0f);
            if (humanoidRightUpperLeg != null)
                humanoidRightUpperLeg.localRotation = rightUpperLegRestRotation * Quaternion.Euler(-1.15f * sway, 0f, 0f);
            if (humanoidLeftLowerLeg != null)
                humanoidLeftLowerLeg.localRotation = leftLowerLegRestRotation * Quaternion.Euler(0.5f * Mathf.Max(0f, sway), 0f, 0f);
            if (humanoidRightLowerLeg != null)
                humanoidRightLowerLeg.localRotation = rightLowerLegRestRotation * Quaternion.Euler(0.5f * Mathf.Max(0f, -sway), 0f, 0f);
        }

        private static Quaternion LocalRotation(Transform bone)
        {
            return bone != null ? bone.localRotation : Quaternion.identity;
        }

        private void AnimateFace(float speed, bool running, float dt)
        {
            bool blinking = blinkRemaining > 0f;
            if (blinking) blinkRemaining -= dt;
            else
            {
                nextBlink -= dt;
                if (nextBlink <= 0f)
                {
                    blinkRemaining = 0.14f;
                    nextBlink = Random.Range(2.2f, 5.4f);
                    blinking = true;
                }
            }
            float eyeOpen = blinking ? 0.12f : 1f;
            if (leftEye != null) leftEye.localScale = Vector3.Lerp(leftEye.localScale, new Vector3(leftEyeScale.x, leftEyeScale.y * eyeOpen, leftEyeScale.z), dt * 28f);
            if (rightEye != null) rightEye.localScale = Vector3.Lerp(rightEye.localScale, new Vector3(rightEyeScale.x, rightEyeScale.y * eyeOpen, rightEyeScale.z), dt * 28f);

            float expression = running ? 1f : Mathf.Clamp01(speed / 5f);
            if (mouth != null) mouth.localScale = new Vector3(1f + expression * 0.38f, 1f + expression * (running ? 0.8f : 0.15f), 1f);
            if (head != null)
            {
                float look = Mathf.Sin(phase * 0.73f) * (seated ? 3.2f : 1.8f);
                float nod = Mathf.Sin(phase * 1.9f) * (seated ? 1.1f : 0.8f) + expression * (running ? 2.5f : 0f);
                head.localRotation = Quaternion.Euler(nod, look, Mathf.Sin(phase * 1.2f) * 1.1f);
            }
            float browLift = running ? 2.5f : Mathf.Sin(phase * 1.4f) * 1.0f;
            if (leftBrow != null) leftBrow.localRotation = Quaternion.Euler(0f, 0f, -5f - browLift);
            if (rightBrow != null) rightBrow.localRotation = Quaternion.Euler(0f, 0f, 5f + browLift);
        }
    }

    public static class PlayerAvatarFactory
    {
        private static readonly Color[] SkinTones = {
            new Color(0.96f, 0.76f, 0.58f), new Color(0.78f, 0.52f, 0.34f),
            new Color(0.49f, 0.31f, 0.22f), new Color(0.31f, 0.20f, 0.17f)
        };
        private static readonly Color[] OutfitColors = {
            new Color(0.22f, 0.48f, 0.74f), new Color(0.30f, 0.60f, 0.37f),
            new Color(0.67f, 0.36f, 0.54f), new Color(0.84f, 0.50f, 0.20f)
        };

        public static ProceduralAvatar Build(Transform parent, int skinIndex, int hairIndex, int outfitIndex, bool npc)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Object.Destroy(parent.GetChild(i).gameObject);

            GameObject humanoidPrefab = Resources.Load<GameObject>("Prefabs/BaganTraveler");
            if (humanoidPrefab != null)
            {
                GameObject humanoid = Object.Instantiate(humanoidPrefab, parent, false);
                humanoid.name = "Bagan Traveler";
                humanoid.transform.localPosition = Vector3.zero;
                humanoid.transform.localRotation = Quaternion.identity;
                humanoid.transform.localScale = Vector3.one;
                ApplyHumanoidAppearance(humanoid, skinIndex, hairIndex, outfitIndex);
                ProceduralAvatar humanAvatar = parent.gameObject.GetComponent<ProceduralAvatar>();
                if (humanAvatar == null) humanAvatar = parent.gameObject.AddComponent<ProceduralAvatar>();
                Animator animator = humanoid.GetComponent<Animator>();
                humanAvatar.ConfigureHumanoid(animator);
                if (animator != null)
                {
                    Transform headBone = animator.GetBoneTransform(HumanBodyBones.Head);
                    if (headBone != null)
                    {
                        Transform humanoidLeftEye, humanoidRightEye, humanoidLeftBrow, humanoidRightBrow;
                        BuildHumanoidFace(headBone, out humanoidLeftEye, out humanoidRightEye,
                            out humanoidLeftBrow, out humanoidRightBrow);
                        humanAvatar.ConfigureHumanoidFace(humanoidLeftEye, humanoidRightEye,
                            humanoidLeftBrow, humanoidRightBrow);
                    }
                }
                return humanAvatar;
            }

            Color skin = SkinTones[Mathf.Abs(skinIndex) % SkinTones.Length];
            Color clothes = OutfitColors[Mathf.Abs(outfitIndex) % OutfitColors.Length];
            Color hair = new Color(0.17f, 0.105f, 0.065f);
            Color trim = new Color(0.83f, 0.65f, 0.31f);
            Color darkCloth = Color.Lerp(clothes, new Color(0.08f, 0.07f, 0.06f), 0.42f);

            Transform visuals = Pivot(parent, "Traveler Visuals", Vector3.zero);
            Transform torso = Pivot(visuals, "Torso", new Vector3(0f, 1.12f, 0f));
            Part("Handwoven shirt", PrimitiveType.Capsule, torso, new Vector3(0f, 0.08f, 0f), new Vector3(0.70f, 0.77f, 0.40f), clothes);
            Part("Collar", PrimitiveType.Cube, torso, new Vector3(0f, 0.55f, 0.185f), new Vector3(0.34f, 0.12f, 0.09f), Color.Lerp(clothes, Color.white, 0.25f));
            Part("Gold collar stitch", PrimitiveType.Cube, torso, new Vector3(0f, 0.49f, 0.205f), new Vector3(0.35f, 0.025f, 0.035f), trim);
            Part("Shirt hem", PrimitiveType.Cube, torso, new Vector3(0f, -0.28f, 0.145f), new Vector3(0.55f, 0.035f, 0.035f), trim);
            for (int i = -2; i <= 2; i++)
            {
                float stripeX = i * 0.105f;
                float stripeZ = 0.20f * Mathf.Sqrt(Mathf.Clamp01(1f - stripeX * stripeX / (0.35f * 0.35f))) + 0.008f;
                Part("Woven shirt stripe " + i, PrimitiveType.Cube, torso, new Vector3(stripeX, 0.04f, stripeZ), new Vector3(0.018f, 0.37f, 0.016f), i == 0 ? trim : Color.Lerp(clothes, Color.white, 0.18f));
            }
            Part("Diagonal travel sash", PrimitiveType.Cube, torso, new Vector3(0.19f, 0.08f, 0.205f), new Vector3(0.11f, 0.72f, 0.045f), new Color(0.50f, 0.29f, 0.14f)).transform.localRotation = Quaternion.Euler(0f, 0f, -16f);
            Part("Sash clasp", PrimitiveType.Cube, torso, new Vector3(0.20f, -0.18f, 0.24f), new Vector3(0.12f, 0.12f, 0.04f), trim);
            Part("Shoulder wrap", PrimitiveType.Capsule, torso, new Vector3(-0.25f, 0.38f, -0.03f), new Vector3(0.17f, 0.37f, 0.19f), Color.Lerp(clothes, trim, 0.25f));

            Part("Woven longyi", PrimitiveType.Cylinder, visuals, new Vector3(0f, 0.65f, -0.005f), new Vector3(0.42f, 0.27f, 0.34f), darkCloth);
            for (int i = -2; i <= 2; i++)
            {
                float stripeX = i * 0.09f;
                float stripeZ = 0.17f * Mathf.Sqrt(Mathf.Clamp01(1f - stripeX * stripeX / (0.21f * 0.21f))) + 0.009f;
                Part("Longyi woven stripe " + i, PrimitiveType.Cube, visuals, new Vector3(stripeX, 0.65f, stripeZ), new Vector3(0.025f, 0.43f, 0.016f), i == 0 ? trim : Color.Lerp(darkCloth, Color.white, 0.16f));
            }
            Part("Woven waist belt", PrimitiveType.Cube, visuals, new Vector3(0f, 0.97f, 0.17f), new Vector3(0.68f, 0.12f, 0.30f), new Color(0.32f, 0.20f, 0.12f));
            Part("Brass belt clasp", PrimitiveType.Cube, visuals, new Vector3(0f, 0.97f, 0.335f), new Vector3(0.13f, 0.14f, 0.035f), trim);
            Part("Shoulder satchel", PrimitiveType.Cube, visuals, new Vector3(-0.39f, 0.99f, -0.06f), new Vector3(0.22f, 0.30f, 0.20f), new Color(0.39f, 0.24f, 0.13f));
            Part("Satchel flap", PrimitiveType.Cube, visuals, new Vector3(-0.39f, 1.13f, 0.045f), new Vector3(0.23f, 0.10f, 0.025f), trim);

            Transform head = Pivot(torso, "Head", new Vector3(0f, 1.01f, 0f));
            Part("Face", PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.43f, 0.49f, 0.40f), skin);
            Part("Nose", PrimitiveType.Sphere, head, new Vector3(0f, -0.025f, 0.205f), new Vector3(0.085f, 0.12f, 0.075f), skin);
            Part("Hair cap", PrimitiveType.Sphere, head, new Vector3(0f, 0.24f, -0.015f), new Vector3(hairIndex == 0 ? 0.47f : 0.43f, 0.22f, 0.42f), hair);
            Part("Hair fringe", PrimitiveType.Sphere, head, new Vector3(0f, 0.13f, 0.18f), new Vector3(0.28f, 0.13f, 0.16f), hair);
            Part("Left side lock", PrimitiveType.Capsule, head, new Vector3(-0.205f, -0.035f, 0.02f), new Vector3(0.10f, 0.27f, 0.10f), hair);
            Part("Right side lock", PrimitiveType.Capsule, head, new Vector3(0.205f, -0.035f, 0.02f), new Vector3(0.10f, 0.27f, 0.10f), hair);
            if (hairIndex == 1)
                Part("Ponytail", PrimitiveType.Capsule, head, new Vector3(0f, -0.10f, -0.32f), new Vector3(0.14f, 0.34f, 0.14f), hair).transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            else if (hairIndex == 2)
            {
                Part("Hair bun", PrimitiveType.Sphere, head, new Vector3(0f, 0.31f, -0.22f), new Vector3(0.22f, 0.18f, 0.22f), hair);
                Part("Bun ornament", PrimitiveType.Sphere, head, new Vector3(0f, 0.33f, -0.22f), new Vector3(0.09f, 0.07f, 0.09f), trim);
            }

            Transform leftEye = MakeEye(head, "Left Eye", new Vector3(-0.115f, 0.035f, 0.18f));
            Transform rightEye = MakeEye(head, "Right Eye", new Vector3(0.115f, 0.035f, 0.18f));
            Transform leftBrow = MakeBrow(head, "Left Brow", new Vector3(-0.115f, 0.13f, 0.145f));
            Transform rightBrow = MakeBrow(head, "Right Brow", new Vector3(0.115f, 0.13f, 0.145f));
            Transform mouth = Pivot(head, "Mouth Expression", new Vector3(0f, -0.105f, 0.19f));
            Part("Smile", PrimitiveType.Sphere, mouth, new Vector3(0f, -0.008f, 0f), new Vector3(0.095f, 0.018f, 0.022f), new Color(0.35f, 0.11f, 0.10f));
            Part("Smile left dimple", PrimitiveType.Sphere, mouth, new Vector3(-0.075f, 0.008f, -0.001f), new Vector3(0.025f, 0.018f, 0.02f), new Color(0.48f, 0.19f, 0.15f));
            Part("Smile right dimple", PrimitiveType.Sphere, mouth, new Vector3(0.075f, 0.008f, -0.001f), new Vector3(0.025f, 0.018f, 0.02f), new Color(0.48f, 0.19f, 0.15f));
            Part("Left thanaka", PrimitiveType.Sphere, head, new Vector3(-0.16f, -0.06f, 0.12f), new Vector3(0.07f, 0.025f, 0.012f), new Color(0.90f, 0.78f, 0.48f));
            Part("Right thanaka", PrimitiveType.Sphere, head, new Vector3(0.16f, -0.06f, 0.12f), new Vector3(0.07f, 0.025f, 0.012f), new Color(0.90f, 0.78f, 0.48f));
            Part("Left ear", PrimitiveType.Sphere, head, new Vector3(-0.225f, -0.02f, 0f), new Vector3(0.085f, 0.14f, 0.08f), skin);
            Part("Right ear", PrimitiveType.Sphere, head, new Vector3(0.225f, -0.02f, 0f), new Vector3(0.085f, 0.14f, 0.08f), skin);

            Transform la = Pivot(torso, "Left Arm", new Vector3(-0.42f, 0.55f, 0f));
            Transform ra = Pivot(torso, "Right Arm", new Vector3(0.42f, 0.55f, 0f));
            Part("Left sleeve", PrimitiveType.Capsule, la, new Vector3(-0.11f, -0.31f, 0f), new Vector3(0.22f, 0.37f, 0.22f), clothes);
            Part("Right sleeve", PrimitiveType.Capsule, ra, new Vector3(0.11f, -0.31f, 0f), new Vector3(0.22f, 0.37f, 0.22f), clothes);
            Part("Left cuff", PrimitiveType.Cylinder, la, new Vector3(-0.11f, -0.56f, 0f), new Vector3(0.12f, 0.045f, 0.12f), trim);
            Part("Right cuff", PrimitiveType.Cylinder, ra, new Vector3(0.11f, -0.56f, 0f), new Vector3(0.12f, 0.045f, 0.12f), trim);
            Part("Left hand", PrimitiveType.Sphere, la, new Vector3(-0.11f, -0.64f, 0.01f), new Vector3(0.16f, 0.17f, 0.15f), skin);
            Part("Right hand", PrimitiveType.Sphere, ra, new Vector3(0.11f, -0.64f, 0.01f), new Vector3(0.16f, 0.17f, 0.15f), skin);

            Transform ll = Pivot(visuals, "Left Leg", new Vector3(-0.19f, 0.84f, 0f));
            Transform rl = Pivot(visuals, "Right Leg", new Vector3(0.19f, 0.84f, 0f));
            Color trousers = Color.Lerp(darkCloth, Color.black, 0.28f);
            Part("Left trouser", PrimitiveType.Capsule, ll, new Vector3(0f, -0.27f, 0f), new Vector3(0.24f, 0.34f, 0.24f), trousers);
            Part("Right trouser", PrimitiveType.Capsule, rl, new Vector3(0f, -0.27f, 0f), new Vector3(0.24f, 0.34f, 0.24f), trousers);
            Part("Left sandal", PrimitiveType.Cube, ll, new Vector3(0f, -0.61f, 0.035f), new Vector3(0.26f, 0.075f, 0.40f), new Color(0.28f, 0.17f, 0.10f));
            Part("Right sandal", PrimitiveType.Cube, rl, new Vector3(0f, -0.61f, 0.035f), new Vector3(0.26f, 0.075f, 0.40f), new Color(0.28f, 0.17f, 0.10f));
            Part("Left sandal strap", PrimitiveType.Cube, ll, new Vector3(0f, -0.57f, 0.11f), new Vector3(0.23f, 0.035f, 0.045f), trim);
            Part("Right sandal strap", PrimitiveType.Cube, rl, new Vector3(0f, -0.57f, 0.11f), new Vector3(0.23f, 0.035f, 0.045f), trim);

            if (npc)
                Part("Guide mantle", PrimitiveType.Cube, torso, new Vector3(0f, 0.05f, -0.22f), new Vector3(0.62f, 0.74f, 0.13f), new Color(0.78f, 0.64f, 0.32f));

            ProceduralAvatar avatar = parent.gameObject.GetComponent<ProceduralAvatar>();
            if (avatar == null) avatar = parent.gameObject.AddComponent<ProceduralAvatar>();
            avatar.leftArm = la;
            avatar.rightArm = ra;
            avatar.leftLeg = ll;
            avatar.rightLeg = rl;
            avatar.Configure(visuals, torso, head, leftEye, rightEye, leftBrow, rightBrow, mouth);
            return avatar;
        }

        private static void ApplyHumanoidAppearance(GameObject humanoid, int skinIndex, int hairIndex, int outfitIndex)
        {
            Color skinTint = SkinTones[Mathf.Abs(skinIndex) % SkinTones.Length];
            Color outfitTint = OutfitColors[Mathf.Abs(outfitIndex) % OutfitColors.Length];
            Color[] hairTints = { new Color(0.29f, 0.18f, 0.11f), new Color(0.40f, 0.26f, 0.15f), new Color(0.54f, 0.37f, 0.23f) };
            Color hairTint = hairTints[Mathf.Abs(hairIndex) % hairTints.Length];
            Color trousersTint = Color.Lerp(outfitTint, new Color(0.25f, 0.20f, 0.14f), 0.30f);
            Color trimTint = new Color(0.86f, 0.68f, 0.32f);
            Color shoeTint = new Color(0.36f, 0.24f, 0.14f);
            Renderer[] renderers = humanoid.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                string part = renderers[i].name.ToLowerInvariant();
                Color? tint = null;
                if (part.Contains("body")) tint = skinTint;
                else if (part.Contains("sweater")) tint = outfitTint;
                else if (part.Contains("pants")) tint = trousersTint;
                else if (part.Contains("collar")) tint = trimTint;
                else if (part.Contains("shoe")) tint = shoeTint;
                else if (part.Contains("hair")) tint = hairTint;
                else if (part.Contains("eyelash")) tint = new Color(0.12f, 0.075f, 0.05f);
                if (!tint.HasValue) continue;

                for (int m = 0; m < renderers[i].sharedMaterials.Length; m++)
                {
                    Material material = renderers[i].sharedMaterials[m];
                    if (material == null) continue;
                    MaterialPropertyBlock block = new MaterialPropertyBlock();
                    renderers[i].GetPropertyBlock(block, m);
                    if (material.HasProperty("_BaseColor")) block.SetColor("_BaseColor", tint.Value);
                    if (material.HasProperty("_Color")) block.SetColor("_Color", tint.Value);
                    renderers[i].SetPropertyBlock(block, m);
                }
            }
        }

        private static Transform MakeEye(Transform head, string name, Vector3 position)
        {
            Transform eye = Pivot(head, name, position);
            Part("Ivory", PrimitiveType.Sphere, eye, Vector3.zero, new Vector3(0.094f, 0.064f, 0.045f), new Color(0.96f, 0.91f, 0.78f));
            Part("Amber iris", PrimitiveType.Sphere, eye, new Vector3(0f, -0.002f, 0.031f), new Vector3(0.047f, 0.050f, 0.022f), new Color(0.28f, 0.16f, 0.08f));
            Part("Pupil", PrimitiveType.Sphere, eye, new Vector3(0f, -0.002f, 0.048f), new Vector3(0.024f, 0.033f, 0.012f), new Color(0.035f, 0.025f, 0.02f));
            Part("Eye catchlight", PrimitiveType.Sphere, eye, new Vector3(-0.010f, 0.014f, 0.059f), new Vector3(0.012f, 0.012f, 0.008f), Color.white);
            return eye;
        }

        private static Transform MakeBrow(Transform head, string name, Vector3 position)
        {
            Transform brow = Pivot(head, name, position);
            Part("Brow", PrimitiveType.Capsule, brow, Vector3.zero, new Vector3(0.12f, 0.025f, 0.032f), new Color(0.16f, 0.10f, 0.065f));
            return brow;
        }

        private static void BuildHumanoidFace(Transform head, out Transform leftEye, out Transform rightEye,
            out Transform leftBrow, out Transform rightBrow)
        {
            // Ch31's FBX has a skin mesh and eyelashes but no clearly shaded iris or
            // pupil material. Add small, face-aligned details to the head bone so the
            // player and humanoid NPCs read as people at normal game camera distance.
            leftEye = MakeHumanoidEye(head, "Left Eye Details", new Vector3(-0.035f, 0.105f, 0.073f));
            rightEye = MakeHumanoidEye(head, "Right Eye Details", new Vector3(0.035f, 0.105f, 0.073f));
            leftBrow = MakeHumanoidBrow(head, "Left Eyebrow", new Vector3(-0.035f, 0.137f, 0.066f), -5f);
            rightBrow = MakeHumanoidBrow(head, "Right Eyebrow", new Vector3(0.035f, 0.137f, 0.066f), 5f);
        }

        private static Transform MakeHumanoidEye(Transform head, string name, Vector3 position)
        {
            Transform eye = Pivot(head, name, position);
            Part("Eye white", PrimitiveType.Sphere, eye, Vector3.zero,
                new Vector3(0.038f, 0.022f, 0.014f), new Color(0.93f, 0.87f, 0.76f));
            Part("Brown iris", PrimitiveType.Sphere, eye, new Vector3(0f, -0.001f, 0.009f),
                new Vector3(0.017f, 0.018f, 0.009f), new Color(0.24f, 0.13f, 0.065f));
            Part("Pupil", PrimitiveType.Sphere, eye, new Vector3(0f, -0.001f, 0.015f),
                new Vector3(0.008f, 0.011f, 0.005f), new Color(0.025f, 0.018f, 0.014f));
            Part("Eye highlight", PrimitiveType.Sphere, eye, new Vector3(-0.004f, 0.004f, 0.019f),
                new Vector3(0.0035f, 0.0035f, 0.0025f), new Color(1f, 0.97f, 0.89f));
            return eye;
        }

        private static Transform MakeHumanoidBrow(Transform head, string name, Vector3 position, float angle)
        {
            Transform brow = Pivot(head, name, position);
            brow.localRotation = Quaternion.Euler(0f, 0f, angle);
            Part("Brow", PrimitiveType.Sphere, brow, Vector3.zero,
                new Vector3(0.041f, 0.007f, 0.008f), new Color(0.16f, 0.09f, 0.055f));
            return brow;
        }

        private static Transform Pivot(Transform parent, string name, Vector3 position)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = position;
            return pivot.transform;
        }

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = RuntimeMaterial.Create(color, 0.08f);
            return part;
        }
    }
}
