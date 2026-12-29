using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;
using StarterAssets;

namespace RobotOpening
{
    [DefaultExecutionOrder(20000)]
    [DisallowMultipleComponent]
    public sealed class RobotOpeningSequence : MonoBehaviour
    {
        public enum OpeningState { Preparing, Menu, Transition, Playing }
        [Header("开场开关")]
        [InspectorName("启用坐姿开场")] public bool playOpening = true;
        [Header("角色与原有相机")]
        public Animator playerAnimator;
        public Transform visualRoot;
        public Camera gameplayCamera;
        public CharacterController characterController;
        public StarterAssetsInputs playerInputs;
        public Behaviour[] controlsToGate;
        [Header("坐姿与起身")]
        [Tooltip("启用脚底自动贴地时，最终高度会根据腿部姿势修正。关闭自动贴地后，此值直接控制骨盆高度。")]
        [InspectorName("坐姿骨盆离地高度"), Range(.2f,.5f)] public float seatedPelvisHeight = .34f;
        [InspectorName("脚底自动贴地")] public bool autoGroundSeatedFeet = true;
        [Tooltip("在贴地修正后整体升降坐姿。正值抬高，负值降低。")]
        [InspectorName("坐姿整体高度微调"), Range(-.15f,.25f)] public float seatedHeightOffset = 0f;
        [Header("坐姿：腿部")]
        [Tooltip("每条大腿向两侧张开的角度。数值越大，双腿越分开。")]
        [InspectorName("大腿张开角度（度）"), Range(0f,60f)] public float thighSpreadAngle = 27.672078f;
        [Tooltip("以水平向前为 0 度。正值抬起大腿，负值向下。")]
        [InspectorName("大腿前后屈折（度）"), Range(-45f,60f)] public float thighPitchAngle = -4.3234344f;
        [InspectorName("小腿张开角度（度）"), Range(-20f,45f)] public float shinSpreadAngle = 5.826342f;
        [Tooltip("以水平向前为 0 度。正值抬起小腿，负值向下弯。自动贴地可能相应抬高身体。")]
        [InspectorName("小腿前后屈折（度）"), Range(-85f,45f)] public float shinPitchAngle = -9.225527f;
        [Header("坐姿：手臂")]
        [InspectorName("上臂张开角度（度）"), Range(0f,75f)] public float upperArmSpreadAngle = 33.02387f;
        [Tooltip("正值向身体前方，负值向后方。")]
        [InspectorName("上臂前后摆（度）"), Range(-45f,70f)] public float upperArmForwardAngle = 4.573921f;
        [InspectorName("前臂张开角度（度）"), Range(-30f,60f)] public float forearmSpreadAngle = 5.710593f;
        [InspectorName("前臂前后摆（度）"), Range(-60f,75f)] public float forearmForwardAngle = 28.810795f;
        [Header("坐姿：身体")]
        [Tooltip("正值前倾，负值后仰。")]
        [InspectorName("身体前后倾（度）"), Range(-35f,35f)] public float torsoForwardLean = -4f;
        [Tooltip("正值向机器人左侧倾，负值向右侧。")]
        [InspectorName("身体左右侧倾（度）"), Range(-20f,20f)] public float torsoSideLean = 0f;
        [InspectorName("身体左右扭转（度）"), Range(-30f,30f)] public float torsoTwist = 0f;
        [Header("起身与运镜")]
        [InspectorName("起身时长（秒）"), Range(1f,4f)] public float standDuration = 2.1f;
        [InspectorName("运镜时长（秒）"), Range(2f,6f)] public float cameraDuration = 3.4f;
        [Header("正面菜单构图")]
        [InspectorName("镜头相对角色的位置")] public Vector3 menuCameraOffset = new Vector3(.42f,1.02f,2.65f);
        [InspectorName("镜头注视高度")] public float menuLookHeight = .68f;
        [InspectorName("菜单镜头视野")] public float menuFieldOfView = 37f;
        [InspectorName("绕行幅度")] public float cameraArcWidth = 1.8f;
        [Header("菜单 UI")]
        public Canvas menuCanvas;
        public CanvasGroup menuContent;
        public Image openingFade;
        public Button startButton;
        public RectTransform startButtonRect;
        public RectTransform continueLabelRect;
        public Transform startAnchor;
        public Transform continueAnchor;
        public Text titleText;
        [InspectorName("游戏标题（可留空）")] public string gameTitle = "";

        public OpeningState State { get; private set; } = OpeningState.Preparing;
        public bool IsGameplayReady => State == OpeningState.Playing;
        public float StandingHipHeight { get; private set; }
        public float MenuHipHeight { get; private set; }
        public Vector3 GameplayCameraPosition => gameCameraPosition;
        public Quaternion GameplayCameraRotation => gameCameraRotation;

        readonly List<Transform> bones = new List<Transform>();
        Vector3[] standingPositions, seatedPositions;
        Quaternion[] standingRotations, seatedRotations;
        Vector3 standingVisualPosition, seatedVisualPosition;
        bool[] previousEnabled;
        bool colliderWasEnabled, animatorWasEnabled, inputWasLocked, lookWasEnabled;
        bool ownsControls, poseReady, hasGameCamera;
        float groundY, gameFieldOfView, originalNearClip, stateStarted;
        Vector3 gameCameraPosition, menuPosition;
        Quaternion gameCameraRotation, menuRotation;
        Transform chest;
        CinemachineBrain brain;
        float leftSoleOffset, rightSoleOffset;
        Quaternion standingLeftFootRotation, standingRightFootRotation;
        int seatedSettingsHash;

        void OnValidate()
        {
            standDuration=Mathf.Max(1f,standDuration);
            cameraDuration=Mathf.Max(standDuration+.25f,cameraDuration);
            menuFieldOfView=Mathf.Clamp(menuFieldOfView,28f,60f);
            seatedPelvisHeight=Mathf.Clamp(seatedPelvisHeight,.2f,.5f);
            seatedHeightOffset=Mathf.Clamp(seatedHeightOffset,-.15f,.25f);
            thighSpreadAngle=Mathf.Clamp(thighSpreadAngle,0,60);thighPitchAngle=Mathf.Clamp(thighPitchAngle,-45,60);
            shinSpreadAngle=Mathf.Clamp(shinSpreadAngle,-20,45);shinPitchAngle=Mathf.Clamp(shinPitchAngle,-85,45);
            upperArmSpreadAngle=Mathf.Clamp(upperArmSpreadAngle,0,75);upperArmForwardAngle=Mathf.Clamp(upperArmForwardAngle,-45,70);
            forearmSpreadAngle=Mathf.Clamp(forearmSpreadAngle,-30,60);forearmForwardAngle=Mathf.Clamp(forearmForwardAngle,-60,75);
            torsoForwardLean=Mathf.Clamp(torsoForwardLean,-35,35);torsoSideLean=Mathf.Clamp(torsoSideLean,-20,20);torsoTwist=Mathf.Clamp(torsoTwist,-30,30);
        }

        void Awake()
        {
            if (!playerAnimator || !visualRoot || !gameplayCamera || !menuContent || !startButton || !playerInputs || !openingFade)
            {
                Debug.LogError("开场缺少角色、相机或菜单引用。", this);
                enabled = false;
                return;
            }
            brain = gameplayCamera.GetComponent<CinemachineBrain>();
            originalNearClip = gameplayCamera.nearClipPlane;
            if(titleText){titleText.text=gameTitle;titleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(gameTitle));}
            startButton.onClick.AddListener(StartGame);
            if (!playOpening)
            {
                State = OpeningState.Playing;
                menuContent.gameObject.SetActive(false);
                openingFade.gameObject.SetActive(false);
                return;
            }
            GateControls();
            AlignPlayerToGround();
            menuContent.gameObject.SetActive(true);
            menuContent.alpha = 0;
            menuContent.interactable = false;
            menuContent.blocksRaycasts = false;
            openingFade.color = Color.black;
            openingFade.gameObject.SetActive(true);
        }

        void OnEnable() { CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated); }

        void GateControls()
        {
            previousEnabled = new bool[controlsToGate.Length];
            for (int i=0;i<controlsToGate.Length;i++)
            {
                if (!controlsToGate[i]) continue;
                previousEnabled[i] = controlsToGate[i].enabled;
                controlsToGate[i].enabled = false;
            }
            colliderWasEnabled = characterController && characterController.enabled;
            if (characterController) characterController.enabled = false;
            animatorWasEnabled = playerAnimator.enabled;
            inputWasLocked = playerInputs.cursorLocked;
            lookWasEnabled = playerInputs.cursorInputForLook;
            playerInputs.cursorLocked = false;
            playerInputs.cursorInputForLook = false;
            ClearInput();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ownsControls = true;
        }

        void AlignPlayerToGround()
        {
            var player = playerAnimator.transform;
            groundY = player.position.y;
            var hits = Physics.RaycastAll(player.position + Vector3.up * .5f, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(player) || hit.normal.y < .6f || hit.distance >= nearest) continue;
                nearest = hit.distance;
                groundY = hit.point.y;
            }
            if (nearest < float.MaxValue)
            {
                var p = player.position;
                p.y = groundY + .025f;
                player.position = p;
            }
        }

        void LateUpdate()
        {
            if (!playOpening || State == OpeningState.Playing || !ownsControls) return;
            if (!poseReady)
            {
                CapturePoseAndSit();
                if (!hasGameCamera) CaptureGameCamera();
                BuildMenuCamera();
                State = OpeningState.Menu;
                stateStarted = Time.unscaledTime;
                menuContent.interactable = true;
                menuContent.blocksRaycasts = true;
                ApplyMenuCamera();
            }
            if (State == OpeningState.Menu)
            {
                if(maxStand) SampleMaxStand(0);
                else
                {
                    if(GetSeatedSettingsHash()!=seatedSettingsHash)RebuildSeatedPose();
                    ApplyPose(0);
                    if (chest) chest.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.unscaledTime*.8f)*.65f,playerAnimator.transform.right)*chest.rotation;
                }
                BuildMenuCamera();
                ApplyMenuCamera();
                float fade = Mathf.Clamp01((Time.unscaledTime-stateStarted)/.65f);
                menuContent.alpha = fade;
                openingFade.color = new Color(0,0,0,1-fade);
            }
            else if (State == OpeningState.Transition)
            {
                float elapsed = Time.unscaledTime - stateStarted;
                if(maxStand) SampleMaxStand(elapsed);
                else ApplyPose(Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/standDuration)));
                menuContent.alpha = 1-Mathf.Clamp01(elapsed/.4f);
                if (elapsed >= cameraDuration) CompleteOpening();
            }
            if (State != OpeningState.Playing)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                ProjectMenu();
            }
        }

        // The Max clip is relative to BellyRobot. Keep the Animator disabled until the handoff.
        AnimationClip maxStand;
        void SampleMaxStand(float elapsed)
        {
            if(!visualRoot)return;
            visualRoot.localPosition=standingVisualPosition;
            maxStand.SampleAnimation(visualRoot.gameObject,Mathf.Clamp(elapsed,0,maxStand.length));
            float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(maxStand.length,cameraDuration,elapsed));
            if(blend<=0)return;
            for(int i=0;i<bones.Count;i++)
            {
                var joint=bones[i];
                if(!joint)continue;
                joint.localPosition=Vector3.Lerp(joint.localPosition,standingPositions[i],blend);
                joint.localRotation=Quaternion.Slerp(joint.localRotation,standingRotations[i],blend);
            }
        }

        void CapturePoseAndSit()
        {
            playerAnimator.Rebind();
            playerAnimator.SetFloat("Speed",0);
            playerAnimator.SetFloat("MotionSpeed",0);
            playerAnimator.SetBool("Grounded",true);
            playerAnimator.Update(0);
            StandingHipHeight = playerAnimator.GetBoneTransform(HumanBodyBones.Hips).position.y-groundY;
            standingVisualPosition = visualRoot.localPosition;
            for(int i=0;i<(int)HumanBodyBones.LastBone;i++)
            {
                var bone = playerAnimator.GetBoneTransform((HumanBodyBones)i);
                if (bone) bones.Add(bone);
            }
            if((gameObject.scene.path=="Assets/Scenes_场景/Test_测试场景/动画zhou.unity" ||
                gameObject.scene.path=="Assets/Scenes_场景/Main_正式场景/正式场景_清理版.unity") &&
               visualRoot.Find("Robot_GameRig/Root/mixamorig:Hips"))
                maxStand=Resources.Load<AnimationClip>("Bishe2StandMax");
            if(maxStand)
            {
                // Include non-humanoid finger and end joints so no clip pose survives the handoff.
                foreach(var joint in visualRoot.Find("Robot_GameRig/Root").GetComponentsInChildren<Transform>(true))
                    if(joint.name.StartsWith("mixamorig:",StringComparison.Ordinal) && !bones.Contains(joint))
                        bones.Add(joint);
                cameraDuration=Mathf.Max(cameraDuration,maxStand.length+.25f);
            }
            standingPositions = new Vector3[bones.Count];
            standingRotations = new Quaternion[bones.Count];
            seatedPositions = new Vector3[bones.Count];
            seatedRotations = new Quaternion[bones.Count];
            for(int i=0;i<bones.Count;i++) { standingPositions[i]=bones[i].localPosition; standingRotations[i]=bones[i].localRotation; }
            playerAnimator.enabled = false;
            var player = playerAnimator.transform;
            var hips = playerAnimator.GetBoneTransform(HumanBodyBones.Hips);
            var leftFoot = playerAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = playerAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            leftSoleOffset = leftFoot.position.y-player.position.y;
            rightSoleOffset = rightFoot.position.y-player.position.y;
            standingLeftFootRotation = leftFoot.rotation; standingRightFootRotation = rightFoot.rotation;
            if(maxStand)
            {
                SampleMaxStand(0);
                MenuHipHeight=hips.position.y-groundY;
            }
            else RebuildSeatedPose();
            poseReady=true;
        }

        void RebuildSeatedPose()
        {
            // Rebuild from the captured standing pose so repeated slider changes never accumulate rotations.
            visualRoot.localPosition=standingVisualPosition;
            for(int i=0;i<bones.Count;i++)
            {
                if(!bones[i])continue;
                bones[i].localPosition=standingPositions[i];bones[i].localRotation=standingRotations[i];
            }
            var player=playerAnimator.transform;
            var hips=playerAnimator.GetBoneTransform(HumanBodyBones.Hips);
            var leftFoot=playerAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot=playerAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            visualRoot.position -= player.up*(hips.position.y-groundY-seatedPelvisHeight);
            chest = playerAnimator.GetBoneTransform(HumanBodyBones.Chest);
            if (!chest) chest=playerAnimator.GetBoneTransform(HumanBodyBones.Spine);
            if (chest) chest.rotation=Quaternion.AngleAxis(torsoTwist,player.up)*Quaternion.AngleAxis(torsoSideLean,player.forward)*Quaternion.AngleAxis(torsoForwardLean,player.right)*chest.rotation;
            PoseLeg(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,-1);
            PoseLeg(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,1);
            leftFoot.rotation=standingLeftFootRotation; rightFoot.rotation=standingRightFootRotation;
            PoseArm(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,-1);
            PoseArm(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,1);
            if(autoGroundSeatedFeet)
            {
                float sole = Mathf.Min(leftFoot.position.y-leftSoleOffset,rightFoot.position.y-rightSoleOffset);
                visualRoot.position += player.up*(groundY+.015f-sole);
            }
            visualRoot.position+=player.up*seatedHeightOffset;
            seatedVisualPosition=visualRoot.localPosition;
            MenuHipHeight=hips.position.y-groundY;
            for(int i=0;i<bones.Count;i++) { seatedPositions[i]=bones[i].localPosition; seatedRotations[i]=bones[i].localRotation; }
            seatedSettingsHash=GetSeatedSettingsHash();
        }

        void PoseLeg(HumanBodyBones upper,HumanBodyBones lower,HumanBodyBones foot,float side)
        {
            var root=playerAnimator.transform;
            AlignBone(playerAnimator.GetBoneTransform(upper),playerAnimator.GetBoneTransform(lower),LegDirection(root,side*thighSpreadAngle,thighPitchAngle));
            AlignBone(playerAnimator.GetBoneTransform(lower),playerAnimator.GetBoneTransform(foot),LegDirection(root,side*shinSpreadAngle,shinPitchAngle));
        }
        void PoseArm(HumanBodyBones upper,HumanBodyBones lower,HumanBodyBones hand,float side)
        {
            var root=playerAnimator.transform;
            AlignBone(playerAnimator.GetBoneTransform(upper),playerAnimator.GetBoneTransform(lower),-root.up+root.right*(side*Mathf.Tan(upperArmSpreadAngle*Mathf.Deg2Rad))+root.forward*Mathf.Tan(upperArmForwardAngle*Mathf.Deg2Rad));
            AlignBone(playerAnimator.GetBoneTransform(lower),playerAnimator.GetBoneTransform(hand),-root.up+root.right*(side*Mathf.Tan(forearmSpreadAngle*Mathf.Deg2Rad))+root.forward*Mathf.Tan(forearmForwardAngle*Mathf.Deg2Rad));
        }
        static Vector3 LegDirection(Transform root,float spread,float pitch)
        {
            float yaw=spread*Mathf.Deg2Rad,tilt=pitch*Mathf.Deg2Rad;
            return root.forward*(Mathf.Cos(yaw)*Mathf.Cos(tilt))+root.right*(Mathf.Sin(yaw)*Mathf.Cos(tilt))+root.up*Mathf.Sin(tilt);
        }
        int GetSeatedSettingsHash()
        {
            unchecked{
                int h=17;h=h*31+seatedPelvisHeight.GetHashCode();h=h*31+autoGroundSeatedFeet.GetHashCode();h=h*31+seatedHeightOffset.GetHashCode();
                h=h*31+thighSpreadAngle.GetHashCode();h=h*31+thighPitchAngle.GetHashCode();h=h*31+shinSpreadAngle.GetHashCode();h=h*31+shinPitchAngle.GetHashCode();
                h=h*31+upperArmSpreadAngle.GetHashCode();h=h*31+upperArmForwardAngle.GetHashCode();h=h*31+forearmSpreadAngle.GetHashCode();h=h*31+forearmForwardAngle.GetHashCode();
                h=h*31+torsoForwardLean.GetHashCode();h=h*31+torsoSideLean.GetHashCode();return h*31+torsoTwist.GetHashCode();
            }
        }
        public void ResetSeatedPoseParameters()
        {
            seatedPelvisHeight=.34f;autoGroundSeatedFeet=true;seatedHeightOffset=0;
            thighSpreadAngle=27.672078f;thighPitchAngle=-4.3234344f;shinSpreadAngle=5.826342f;shinPitchAngle=-9.225527f;
            upperArmSpreadAngle=33.02387f;upperArmForwardAngle=4.573921f;forearmSpreadAngle=5.710593f;forearmForwardAngle=28.810795f;
            torsoForwardLean=-4;torsoSideLean=0;torsoTwist=0;
        }
        static void AlignBone(Transform bone,Transform child,Vector3 direction) { bone.rotation=Quaternion.FromToRotation(child.position-bone.position,direction.normalized)*bone.rotation; }
        void ApplyPose(float standing)
        {
            if(maxStand){SampleMaxStand(standing*cameraDuration);return;}
            if(visualRoot)visualRoot.localPosition=Vector3.Lerp(seatedVisualPosition,standingVisualPosition,standing);
            for(int i=0;i<bones.Count;i++)
            {
                if(!bones[i])continue;
                bones[i].localPosition=Vector3.Lerp(seatedPositions[i],standingPositions[i],standing);
                bones[i].localRotation=Quaternion.Slerp(seatedRotations[i],standingRotations[i],standing);
            }
            if (State==OpeningState.Transition && chest)
                chest.rotation=Quaternion.AngleAxis(Mathf.Sin(standing*Mathf.PI)*7f,playerAnimator.transform.right)*chest.rotation;
        }

        void OnCameraUpdated(CinemachineBrain updated)
        {
            if (!playOpening || !gameplayCamera || updated.OutputCamera != gameplayCamera || State==OpeningState.Playing) return;
            CaptureGameCamera();
            if (!poseReady) return;
            if (State==OpeningState.Menu) ApplyMenuCamera();
            else if (State==OpeningState.Transition) ApplyTransitionCamera();
        }
        void CaptureGameCamera()
        {
            gameCameraPosition=gameplayCamera.transform.position;
            gameCameraRotation=gameplayCamera.transform.rotation;
            gameFieldOfView=gameplayCamera.fieldOfView;
            hasGameCamera=true;
        }
        void BuildMenuCamera()
        {
            var root=playerAnimator.transform;
            Vector3 focus=root.position+root.up*menuLookHeight+root.forward*.08f;
            menuPosition=ResolveCamera(focus,root.TransformPoint(menuCameraOffset));
            menuRotation=Quaternion.LookRotation(focus-menuPosition,root.up);
        }
        void ApplyMenuCamera()
        {
            gameplayCamera.transform.SetPositionAndRotation(menuPosition,menuRotation);
            gameplayCamera.fieldOfView=menuFieldOfView;
            gameplayCamera.nearClipPlane=.03f;
        }
        void ApplyTransitionCamera()
        {
            var root=playerAnimator.transform;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-stateStarted)/cameraDuration));
            Vector3 p0=menuPosition,p1=p0+root.right*cameraArcWidth+root.up*.55f,p3=gameCameraPosition,p2=p3+root.right*cameraArcWidth+root.up*.4f;
            float u=1-t;Vector3 p=u*u*u*p0+3*u*u*t*p1+3*u*t*t*p2+t*t*t*p3;
            Vector3 focus=root.position+root.up*Mathf.Lerp(menuLookHeight,1.3f,t);
            p=ResolveCamera(focus,p);
            Quaternion look=Quaternion.LookRotation(focus-p,root.up);
            Quaternion rotation=Quaternion.Slerp(look,gameCameraRotation,t*t*t);
            if(t>=1){p=gameCameraPosition;rotation=gameCameraRotation;}
            gameplayCamera.transform.SetPositionAndRotation(p,rotation);
            gameplayCamera.fieldOfView=Mathf.Lerp(menuFieldOfView,gameFieldOfView,t);
            gameplayCamera.nearClipPlane=Mathf.Lerp(.03f,originalNearClip,t);
        }
        Vector3 ResolveCamera(Vector3 focus,Vector3 desired)
        {
            Vector3 ray=desired-focus;float distance=ray.magnitude;
            if(distance<.01f)return desired;
            float allowed=distance;
            foreach(var hit in Physics.SphereCastAll(focus,.055f,ray/distance,distance,~0,QueryTriggerInteraction.Ignore))
            {
                if(hit.transform.IsChildOf(playerAnimator.transform)||hit.distance<.1f)continue;
                allowed=Mathf.Min(allowed,Mathf.Max(.65f,hit.distance-.08f));
            }
            return focus+ray.normalized*allowed;
        }

        public void StartGame()
        {
            if(State!=OpeningState.Menu)return;
            State=OpeningState.Transition;
            stateStarted=Time.unscaledTime;
            menuContent.interactable=false;
            menuContent.blocksRaycasts=false;
            startButton.interactable=false;
        }
        void CompleteOpening()
        {
            ApplyPose(1);
            gameplayCamera.transform.SetPositionAndRotation(gameCameraPosition,gameCameraRotation);
            gameplayCamera.fieldOfView=gameFieldOfView;
            gameplayCamera.nearClipPlane=originalNearClip;
            State=OpeningState.Playing;
            menuContent.alpha=0;
            menuContent.gameObject.SetActive(false);
            openingFade.gameObject.SetActive(false);
            RestoreControls();
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
        void ProjectMenu()
        {
            PlaceLabel(startButtonRect,startAnchor,new Vector2(-95,0));
            if(continueLabelRect)PlaceLabel(continueLabelRect,continueAnchor,new Vector2(-95,0));
        }
        public void RefreshMenuLayout() { if (poseReady && State != OpeningState.Playing) ProjectMenu(); }
        void PlaceLabel(RectTransform rect,Transform anchor,Vector2 offset)
        {
            if(!anchor||!rect)return;
            var screen=gameplayCamera.WorldToScreenPoint(anchor.position);
            if(screen.z<=0)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)menuCanvas.transform,screen,menuCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:gameplayCamera,out var local);
            rect.anchoredPosition=local+offset;
        }
        void ClearInput()
        {
            if(!playerInputs)return;
            playerInputs.move=Vector2.zero;playerInputs.look=Vector2.zero;playerInputs.jump=false;playerInputs.sprint=false;
        }
        void RestoreControls()
        {
            if(!ownsControls)return;
            if(poseReady)ApplyPose(1);
            if(playerAnimator)playerAnimator.enabled=animatorWasEnabled;
            if(characterController)characterController.enabled=colliderWasEnabled;
            if(playerInputs){playerInputs.cursorLocked=inputWasLocked;playerInputs.cursorInputForLook=lookWasEnabled;}
            for(int i=0;i<controlsToGate.Length;i++)if(controlsToGate[i])controlsToGate[i].enabled=previousEnabled[i];
            ClearInput();ownsControls=false;
        }
        void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
            if(ownsControls){RestoreControls();if(menuContent)menuContent.gameObject.SetActive(false);if(openingFade)openingFade.gameObject.SetActive(false);}
        }
        void OnDestroy(){if(startButton)startButton.onClick.RemoveListener(StartGame);}
#if UNITY_EDITOR
        public void CaptureReviewFrame(string path) { StartCoroutine(CaptureReviewAfterFrame(path)); }
        System.Collections.IEnumerator CaptureReviewAfterFrame(string path)
        {
            yield return new WaitForEndOfFrame();
            var texture=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path,texture.EncodeToPNG());
            Destroy(texture);
        }
#endif
    }
}
