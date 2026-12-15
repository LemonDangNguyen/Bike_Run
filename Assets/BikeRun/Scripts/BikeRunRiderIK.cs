using System;
using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Precision Procedural Cycling IK for RayznGames/BicycleSystem's Bicycle.prefab.
    /// - Measures exact Saddle surface & Left/Right Handlebar Grip vertices directly from
    ///   Bicycle.prefab's BikeModel & Handle meshes (or uses Editor-baked exact coordinates).
    /// - Plants the actual underside of the rider's buttocks flush onto the saddle (zero air gap!).
    /// - Targets the PALM center (not the wrist) directly onto the handlebar grips with curled fingers!
    /// - Targets the ball/sole of each foot directly onto the spinning PedalLeft & PedalRight!
    /// </summary>
    public class BikeRunRiderIK : MonoBehaviour
    {
        [Header("Exact Bike Sockets (Auto-measured from Bicycle.fbx meshes)")]
        public bool hasBakedSockets = false;
        public Vector3 saddleLocalPos = new Vector3(0f, 0.56f, -0.44f);
        public Vector3 leftGripPivotLocal = new Vector3(-0.52f, 0.16f, 0.12f);
        public Vector3 rightGripPivotLocal = new Vector3(0.52f, 0.16f, 0.12f);

        [Header("Fit & Posture Fine-Tuning")]
        public float desiredRiderHeight = 2.45f;
        public float seatSinkAdjustment = 0.04f;   // Presses glutes solidly onto saddle cushion (zero air gap!)
        public float baseTorsoLeanDeg = 42f;
        public float boostTorsoLeanDeg = 54f;
        public float airTuckLeanDeg = 58f;

        private Transform _bikeRoot;
        private Transform _handlePivot;
        private Transform _handleMeshTransform;
        private Transform _bikeModelTransform;
        private Transform _pedalier;
        private Renderer _pedalLeftRend;
        private Renderer _pedalRightRend;
        private BikeRunBikeController _playerBike;

        // Rider skeleton
        private Transform _riderRoot;
        private Transform _hips;
        private Transform _spine;
        private Transform _spine1;
        private Transform _spine2;
        private Transform _neck;
        private Transform _head;

        private Transform _lUpLeg, _lLeg, _lFoot, _lToe;
        private Transform _rUpLeg, _rLeg, _rFoot, _rToe;
        private Transform _lArm, _lForeArm, _lHand, _lMidFinger;
        private Transform _rArm, _rForeArm, _rHand, _rMidFinger;

        // Cached bind-pose local rotations (prevents frame-to-frame drift)
        private Quaternion _hipsBindLocalRot;
        private Quaternion _spineBindLocalRot;
        private Quaternion _spine1BindLocalRot;
        private Quaternion _spine2BindLocalRot;
        private Quaternion _neckBindLocalRot;
        private Quaternion _headBindLocalRot;
        private Quaternion _lUpLegBind, _lLegBind, _lFootBind;
        private Quaternion _rUpLegBind, _rLegBind, _rFootBind;
        private Quaternion _lArmBind, _lForeArmBind, _lHandBind;
        private Quaternion _rArmBind, _rForeArmBind, _rHandBind;

        private float _upperLegLen = 0.52f;
        private float _lowerLegLen = 0.50f;
        private float _upperArmLen = 0.38f;
        private float _lowerArmLen = 0.34f;
        private float _hipsToSeatBottom = 0.14f;
        private float _wristToPalmDist = 0.11f;
        private float _ankleToSoleHeight = 0.10f;
        private float _ankleToBallFwd = 0.12f;

        private float _currentLeanDeg = 34f;
        private float _syntheticCrankAngle;
        private float _riderScaleFactor = 1.42f;
        private float _skullHeightWorld = 0.28f;
        private bool _isReady;

        // 3D Ballistic Ragdoll Crash Ejection State (Rider flies over handlebars, tumbles across asphalt & remounts!)
        private bool _isEjected;
        private float _ejectElapsed;
        private float _ejectDuration = 1.38f;
        private float _ejectSideSign = 1f;
        private Vector3 _ejectPosWorld;
        private Vector3 _ejectVelWorld;
        private Vector3 _ejectAngVelDeg;
        private Quaternion _ejectRotWorld;
        private Vector3 _hipsOffsetFromRiderRootLocal;
        private float _ejectBounceCount;

        public bool IsEjected => _isEjected;
        public Vector3 EjectedHipsWorldPos => (_hips != null) ? _hips.position : _ejectPosWorld;

        // Live Anatomical 3D Rider Gear & Pro Woven/Carbon Jersey State (Zero Mixamo 0.01 scale or spine-pitch drift!)
        private Transform _headTopEnd;
        private GameObject _helmetGo;
        private GameObject _visorGo;
        private GameObject _backpackGo;
        private int _equippedHelmetIdx;
        private int _equippedVisorIdx;
        private int _equippedBackpackIdx;
        private Renderer[] _riderBodyRenderers;
        private Material _michelleRuntimeBodyMat;
        private Material _xbotRuntimeSurfaceMat;
        private Material _xbotRuntimeJointsMat;
        private static Shader _litShader;
        private static Texture2D[] _cachedJerseyTex;
        private static Texture2D _cachedMichelleNrm;
        private static Texture2D _cachedCarbonAlb;
        private static Texture2D _cachedCarbonNrm;

        public bool IsReady => _isReady;

        public void SetBakedSockets(Vector3 saddleLocal, Vector3 leftGripPivot, Vector3 rightGripPivot)
        {
            hasBakedSockets = true;
            saddleLocalPos = saddleLocal;
            leftGripPivotLocal = leftGripPivot;
            rightGripPivotLocal = rightGripPivot;
        }

        public void MountRider(GameObject riderPrefab, Transform bikeRoot, Color? suitTint = null)
        {
            ClearExistingRider();

            if (riderPrefab == null || bikeRoot == null)
                return;

            _bikeRoot = bikeRoot;
            _playerBike = bikeRoot.GetComponent<BikeRunBikeController>();
            CacheBikeSockets();

            if (!hasBakedSockets)
            {
                TryMeasureExactSocketsFromMeshes(_bikeRoot, out Vector3 sPos, out Vector3 lGrip, out Vector3 rGrip);
                saddleLocalPos = sPos;
                leftGripPivotLocal = lGrip;
                rightGripPivotLocal = rGrip;
            }

            var instance = Instantiate(riderPrefab, _bikeRoot);
            instance.name = "MountedRider_3D";
            _riderRoot = instance.transform;
            _riderRoot.localPosition = Vector3.zero;
            _riderRoot.localRotation = Quaternion.identity;
            _riderRoot.localScale = Vector3.one;

            foreach (var anim in instance.GetComponentsInChildren<Animation>(true))
                anim.enabled = false;
            foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            _riderBodyRenderers = instance.GetComponentsInChildren<Renderer>(true);
            UpgradeRiderBodyToUrpPbr(suitTint);

            BindMixamoBones();
            if (_hips == null || _lUpLeg == null || _lLeg == null || _lFoot == null)
            {
                Debug.LogWarning($"[BikeRunRiderIK] Could not bind Mixamo skeleton on {riderPrefab.name}.");
                return;
            }

            AutoOrientAndScaleRider();
            CacheBindPosesAndAnatomicalOffsets();
            CurlFingersAroundBar();
            MeasureSkullDimensions();

            _isReady = true;
            SolveCyclingPose(0f);
        }

        private void MeasureSkullDimensions()
        {
            _headTopEnd = FindBone("HeadTop_End", "Head_end");
            if (_head != null && _headTopEnd != null)
            {
                float dist = Vector3.Distance(_head.position, _headTopEnd.position);
                if (dist > 0.10f && dist < 0.55f)
                    _skullHeightWorld = dist;
                else
                    _skullHeightWorld = 0.22f * _riderScaleFactor;
            }
            else
            {
                _skullHeightWorld = 0.22f * _riderScaleFactor;
            }
        }

        private static void EnsureSharedJerseyTexturesLoaded()
        {
            var gm = BikeRunGameManager.Instance;
            if (_cachedJerseyTex == null || _cachedJerseyTex.Length < 6)
            {
                _cachedJerseyTex = new Texture2D[6];
                for (int i = 0; i < 6; i++)
                {
                    if (gm != null && gm.michelleJerseyAlbedos != null && i < gm.michelleJerseyAlbedos.Length && gm.michelleJerseyAlbedos[i] != null)
                        _cachedJerseyTex[i] = gm.michelleJerseyAlbedos[i];
                    else
                        _cachedJerseyTex[i] = Resources.Load<Texture2D>($"RiderGear/Michelle_Jersey_{i}");
                }
            }
            if (_cachedMichelleNrm == null)
            {
                _cachedMichelleNrm = (gm != null && gm.michelleBodyNormalMap != null)
                    ? gm.michelleBodyNormalMap
                    : Resources.Load<Texture2D>("RiderGear/Michelle_Body_Normal");
            }
            if (_cachedCarbonAlb == null)
            {
                _cachedCarbonAlb = (gm != null && gm.carbonSuitWeaveAlbedo != null)
                    ? gm.carbonSuitWeaveAlbedo
                    : Resources.Load<Texture2D>("RiderGear/CarbonSuit_Weave_Albedo");
            }
            if (_cachedCarbonNrm == null)
            {
                _cachedCarbonNrm = (gm != null && gm.carbonSuitWeaveNormal != null)
                    ? gm.carbonSuitWeaveNormal
                    : Resources.Load<Texture2D>("RiderGear/CarbonSuit_Weave_Normal");
            }
        }

        /// <summary>
        /// Replaces glTFast runtime shaders (which strip on Android IL2CPP builds!) with standard URP/Lit PBR materials:
        /// - Michelle (Ch03): Real 1024x1024 Cloth/Skin Albedo + Normal Map!
        /// - Cyber Racer & AI Rivals (Beta_Surface / Beta_Joints): Real Carbon-Twill Weave Albedo + Normal Map!
        /// </summary>
        private void UpgradeRiderBodyToUrpPbr(Color? initialRivalTint)
        {
            if (_riderBodyRenderers == null) return;
            EnsureSharedJerseyTexturesLoaded();
            if (_litShader == null) _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Standard");
            if (_litShader == null) return;

            for (int i = 0; i < _riderBodyRenderers.Length; i++)
            {
                var r = _riderBodyRenderers[i];
                if (r == null) continue;
                string rName = r.gameObject.name;

                if (rName.IndexOf("Ch03", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (_michelleRuntimeBodyMat == null)
                    {
                        _michelleRuntimeBodyMat = new Material(_litShader) { name = "Mat_Michelle_ProJersey_URP" };
                        Texture origTex = (r.sharedMaterial != null) ? r.sharedMaterial.mainTexture : null;
                        Texture baseTex = (_cachedJerseyTex != null && _cachedJerseyTex[0] != null) ? _cachedJerseyTex[0] : origTex;
                        _michelleRuntimeBodyMat.SetColor("_BaseColor", Color.white);
                        _michelleRuntimeBodyMat.SetFloat("_Metallic", 0.04f);
                        _michelleRuntimeBodyMat.SetFloat("_Smoothness", 0.36f); // Natural matte woven fabric & skin (zero plastic shine!)
                        if (baseTex != null) _michelleRuntimeBodyMat.SetTexture("_BaseMap", baseTex);
                        if (_cachedMichelleNrm != null)
                        {
                            _michelleRuntimeBodyMat.EnableKeyword("_NORMALMAP");
                            _michelleRuntimeBodyMat.SetTexture("_BumpMap", _cachedMichelleNrm);
                            _michelleRuntimeBodyMat.SetFloat("_BumpScale", 1.0f);
                        }
                    }
                    r.sharedMaterial = _michelleRuntimeBodyMat;
                }
                else if (rName.IndexOf("Beta_Surface", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         rName.IndexOf("Alpha_Surface", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (_xbotRuntimeSurfaceMat == null)
                    {
                        Color suitCol = initialRivalTint ?? new Color(0.22f, 0.26f, 0.34f);
                        _xbotRuntimeSurfaceMat = new Material(_litShader) { name = "Mat_CyberSuit_CarbonWeave_URP" };
                        _xbotRuntimeSurfaceMat.SetColor("_BaseColor", suitCol);
                        _xbotRuntimeSurfaceMat.SetFloat("_Metallic", 0.38f);
                        _xbotRuntimeSurfaceMat.SetFloat("_Smoothness", 0.62f);
                        if (_cachedCarbonAlb != null)
                        {
                            _xbotRuntimeSurfaceMat.SetTexture("_BaseMap", _cachedCarbonAlb);
                            _xbotRuntimeSurfaceMat.SetTextureScale("_BaseMap", new Vector2(7f, 7f));
                        }
                        if (_cachedCarbonNrm != null)
                        {
                            _xbotRuntimeSurfaceMat.EnableKeyword("_NORMALMAP");
                            _xbotRuntimeSurfaceMat.SetTexture("_BumpMap", _cachedCarbonNrm);
                            _xbotRuntimeSurfaceMat.SetTextureScale("_BumpMap", new Vector2(7f, 7f));
                            _xbotRuntimeSurfaceMat.SetFloat("_BumpScale", 0.95f);
                        }
                    }
                    r.sharedMaterial = _xbotRuntimeSurfaceMat;
                }
                else if (rName.IndexOf("Beta_Joints", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         rName.IndexOf("Alpha_Joints", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (_xbotRuntimeJointsMat == null)
                    {
                        Color jointCol = initialRivalTint.HasValue
                            ? Color.Lerp(new Color(0.11f, 0.13f, 0.17f), initialRivalTint.Value, 0.28f)
                            : new Color(0.12f, 0.14f, 0.18f);
                        _xbotRuntimeJointsMat = new Material(_litShader) { name = "Mat_CyberJoints_Carbon_URP" };
                        _xbotRuntimeJointsMat.SetColor("_BaseColor", jointCol);
                        _xbotRuntimeJointsMat.SetFloat("_Metallic", 0.68f);
                        _xbotRuntimeJointsMat.SetFloat("_Smoothness", 0.48f);
                        if (_cachedCarbonNrm != null)
                        {
                            _xbotRuntimeJointsMat.EnableKeyword("_NORMALMAP");
                            _xbotRuntimeJointsMat.SetTexture("_BumpMap", _cachedCarbonNrm);
                            _xbotRuntimeJointsMat.SetTextureScale("_BumpMap", new Vector2(10f, 10f));
                            _xbotRuntimeJointsMat.SetFloat("_BumpScale", 0.75f);
                        }
                    }
                    r.sharedMaterial = _xbotRuntimeJointsMat;
                }
            }
        }

        /// <summary>
        /// Equips Real 3D PBR Helmet, Real 3D Sport Visor/Sunglasses, Real 3D PBR Backpack/Twin NOS Tanks/Cyber Wings,
        /// and Real Woven-Fabric / Carbon-Twill Pro Racing Jerseys directly on the rider!
        /// </summary>
        public void ApplyFashion(int helmetIdx, int visorIdx, int backpackIdx, int jerseyIdx)
        {
            DestroyObj(ref _helmetGo);
            DestroyObj(ref _visorGo);
            DestroyObj(ref _backpackGo);

            _equippedHelmetIdx = Mathf.Clamp(helmetIdx, 0, BikeRunProgression.Helmets.Length - 1);
            _equippedVisorIdx = Mathf.Clamp(visorIdx, 0, BikeRunProgression.Visors.Length - 1);
            _equippedBackpackIdx = Mathf.Clamp(backpackIdx, 0, BikeRunProgression.Backpacks.Length - 1);

            EnsureSharedJerseyTexturesLoaded();

            // 1. Real Woven-Fabric & Carbon-Kevlar Pro Racing Jersey Texture Swap (ZERO plastic torso/shoulder blobs!)
            int jClamped = Mathf.Clamp(jerseyIdx, 0, BikeRunProgression.Jerseys.Length - 1);
            if (_michelleRuntimeBodyMat != null && _cachedJerseyTex != null && jClamped < _cachedJerseyTex.Length && _cachedJerseyTex[jClamped] != null)
            {
                _michelleRuntimeBodyMat.SetTexture("_BaseMap", _cachedJerseyTex[jClamped]);
            }
            if (_xbotRuntimeSurfaceMat != null)
            {
                var jDef = BikeRunProgression.Jerseys[jClamped];
                Color suitTint = jClamped == 0
                    ? new Color(0.24f, 0.28f, 0.36f)
                    : Color.Lerp(jDef.PrimaryColor, jDef.AccentColor, 0.55f);
                _xbotRuntimeSurfaceMat.SetColor("_BaseColor", suitTint);
                if (_xbotRuntimeJointsMat != null)
                {
                    Color accentJoint = jClamped == 0
                        ? new Color(0.12f, 0.14f, 0.18f)
                        : Color.Lerp(new Color(0.10f, 0.12f, 0.16f), jDef.AccentColor, 0.35f);
                    _xbotRuntimeJointsMat.SetColor("_BaseColor", accentJoint);
                }
            }

            var gm = BikeRunGameManager.Instance;

            // 2. Real 3D PBR Helmet / 24K Royal Crown
            if (_equippedHelmetIdx > 0 && gm != null && gm.riderHelmetPrefabs != null)
            {
                int slot = _equippedHelmetIdx - 1;
                if (slot >= 0 && slot < gm.riderHelmetPrefabs.Length && gm.riderHelmetPrefabs[slot] != null)
                {
                    Material mat = (gm.riderHelmetMaterials != null && slot < gm.riderHelmetMaterials.Length) ? gm.riderHelmetMaterials[slot] : null;
                    _helmetGo = InstantiateRealGearPrefab(gm.riderHelmetPrefabs[slot], mat, $"RealHelmet3D_{_equippedHelmetIdx}", _riderRoot);
                }
            }

            // 3. Real 3D PBR Sport Sunglasses / Cyber Goggles
            // Note: Full-face visored helmets (slot 2 BattleVisor & slot 3 CarbonEnduro) already have built-in 3D visors;
            // only attach external eyewear when wearing open-face/no helmet or crown, OR position cleanly across the brow!
            if (_equippedVisorIdx > 0 && gm != null && gm.riderVisorPrefabs != null)
            {
                int slot = _equippedVisorIdx - 1;
                if (slot >= 0 && slot < gm.riderVisorPrefabs.Length && gm.riderVisorPrefabs[slot] != null)
                {
                    Material mat = (gm.riderVisorMaterials != null && slot < gm.riderVisorMaterials.Length) ? gm.riderVisorMaterials[slot] : null;
                    _visorGo = InstantiateRealGearPrefab(gm.riderVisorPrefabs[slot], mat, $"RealVisor3D_{_equippedVisorIdx}", _riderRoot);
                }
            }

            // 4. Real 3D PBR Survival Backpack / Twin Photoscanned NOS Jetpack / Metallic Cybertrax Wings
            if (_equippedBackpackIdx > 0 && gm != null && gm.riderBackpackPrefabs != null)
            {
                int slot = _equippedBackpackIdx - 1;
                if (slot >= 0 && slot < gm.riderBackpackPrefabs.Length && gm.riderBackpackPrefabs[slot] != null)
                {
                    Material mat = (gm.riderBackpackMaterials != null && slot < gm.riderBackpackMaterials.Length) ? gm.riderBackpackMaterials[slot] : null;
                    _backpackGo = InstantiateRealGearPrefab(gm.riderBackpackPrefabs[slot], mat, $"RealBackpack3D_{_equippedBackpackIdx}", _riderRoot);
                    if (_equippedBackpackIdx == 2)
                        AttachNosHarnessAndNozzleGlow(_backpackGo.transform);
                }
            }

            UpdateEquippedGearTransforms();
        }

        private GameObject InstantiateRealGearPrefab(GameObject assetPrefab, Material overrideUrpMat, string objName, Transform parent)
        {
            var inst = Instantiate(assetPrefab, parent != null ? parent : transform);
            inst.name = objName;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            if (overrideUrpMat != null)
            {
                foreach (var rend in inst.GetComponentsInChildren<Renderer>(true))
                {
                    rend.sharedMaterial = overrideUrpMat;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
            return inst;
        }

        private void AttachNosHarnessAndNozzleGlow(Transform packRoot)
        {
            // Slim anodized mounting bracket connecting the twin photoscanned pressurized cylinders to the rider's backplate
            Material bracketMat = MakeGearMat(new Color(0.13f, 0.15f, 0.19f), 0.85f, 0.65f, false);
            Material plasmaMat  = MakeGearMat(new Color(0.10f, 0.92f, 1.00f), 0.25f, 0.92f, true);
            AddGearPrim(PrimitiveType.Cube, packRoot, new Vector3(0f, 0.04f, 0.015f), new Vector3(0.28f, 0.055f, 0.04f), Quaternion.identity, bracketMat);
            AddGearPrim(PrimitiveType.Cube, packRoot, new Vector3(0f, -0.09f, 0.015f), new Vector3(0.28f, 0.055f, 0.04f), Quaternion.identity, bracketMat);
            for (int side = -1; side <= 1; side += 2)
            {
                AddGearPrim(PrimitiveType.Cylinder, packRoot, new Vector3(side * 0.118f, -0.235f, 0.045f),
                    new Vector3(0.058f, 0.022f, 0.058f), Quaternion.identity, plasmaMat);
            }
        }

        /// <summary>
        /// Positions Helmet, Visor, and Backpack every frame directly from the LIVE posed Mixamo world bone positions!
        /// - Backpack is anchored at MID-THORACIC BACK (Lerp(_spine, _spine2, 0.42f)) along the true dorsal normal
        ///   perpendicular to the spine (`backOut`), so even at 55° forward cycling lean it NEVER rides up onto the neck/head!
        /// </summary>
        private void UpdateEquippedGearTransforms()
        {
            if (_bikeRoot == null || _hips == null) return;
            Vector3 refRight = _isEjected && _riderRoot != null ? _riderRoot.right : _bikeRoot.right;
            Vector3 refFwd   = _isEjected && _riderRoot != null ? _riderRoot.forward : _bikeRoot.forward;
            Vector3 refUp    = _isEjected && _riderRoot != null ? _riderRoot.up : _bikeRoot.up;
            float s = Mathf.Max(0.35f, _riderScaleFactor);

            // 1. LIVE HEAD & EYE FRAME (for Helmets & Sport Visors)
            if ((_helmetGo != null || _visorGo != null) && _head != null)
            {
                Vector3 headUp = (_headTopEnd != null && (_headTopEnd.position - _head.position).sqrMagnitude > 0.0004f)
                    ? (_headTopEnd.position - _head.position).normalized
                    : _head.up;
                Vector3 headFwd = Vector3.Cross(refRight, headUp);
                if (headFwd.sqrMagnitude < 0.0001f) headFwd = refFwd;
                headFwd.Normalize();
                if (Vector3.Dot(headFwd, refFwd) < 0f) headFwd = -headFwd;

                Quaternion headWorldRot = Quaternion.LookRotation(headFwd, headUp);
                float skullH = Mathf.Max(0.18f, _skullHeightWorld);

                if (_helmetGo != null)
                {
                    if (_equippedHelmetIdx == 4) // 24K Royal Champion Crown perched regally atop the crown of the skull!
                    {
                        _helmetGo.transform.position = _head.position + headUp * (skullH * 0.84f) - headFwd * (skullH * 0.03f);
                        _helmetGo.transform.rotation = headWorldRot * Quaternion.Euler(-6f, 0f, 0f);
                        SetWorldUniformScale(_helmetGo.transform, s * 0.96f);
                    }
                    else
                    {
                        // Full-3D Racing Helmets (1=AeroCyber, 2=DamagedHelmet, 3=SciFiCarbon) enclosing the cranium cleanly!
                        float upFrac = _equippedHelmetIdx == 1 ? 0.46f : (_equippedHelmetIdx == 2 ? 0.42f : 0.44f);
                        float fwdFrac = _equippedHelmetIdx == 1 ? 0.04f : 0.05f;
                        float scaleMult = _equippedHelmetIdx == 1 ? 1.12f : (_equippedHelmetIdx == 2 ? 1.14f : 1.12f);
                        _helmetGo.transform.position = _head.position + headUp * (skullH * upFrac) + headFwd * (skullH * fwdFrac);
                        _helmetGo.transform.rotation = headWorldRot;
                        SetWorldUniformScale(_helmetGo.transform, s * scaleMult);
                    }
                }

                if (_visorGo != null)
                {
                    // Eye bridge sits ~46% up from Head pivot toward HeadTop_End, and ~44% skullH forward on the face
                    bool overFullHelmet = (_equippedHelmetIdx == 2 || _equippedHelmetIdx == 3);
                    float fwdPush = overFullHelmet ? 0.64f : 0.46f;
                    float visorScale = overFullHelmet ? 1.16f : 1.02f;
                    _visorGo.transform.position = _head.position + headUp * (skullH * 0.47f) + headFwd * (skullH * fwdPush);
                    _visorGo.transform.rotation = headWorldRot;
                    SetWorldUniformScale(_visorGo.transform, s * visorScale);
                }
            }

            // 2. LIVE MID-BACK DORSAL FRAME (for Real PBR Backpack, Twin NOS Tanks & Cyber Wings)
            if (_backpackGo != null)
            {
                Transform lowerSpine = _spine != null ? _spine : _hips;
                Transform upperSpine = _spine2 != null ? _spine2 : (_spine1 != null ? _spine1 : lowerSpine);

                Vector3 spineUp = (upperSpine.position - _hips.position);
                if (spineUp.sqrMagnitude < 0.0004f) spineUp = (refUp + refFwd * 0.8f);
                spineUp.Normalize();

                // Dorsal vector strictly perpendicular to the spine and pointing OUT of the rider's physical back (never into chest!)
                Vector3 backOut = Vector3.Cross(spineUp, refRight);
                if (backOut.sqrMagnitude < 0.0001f) backOut = -refFwd;
                backOut.Normalize();
                Vector3 expectedBackRef = (-refFwd * 0.75f + refUp * 0.45f).normalized;
                if (Vector3.Dot(backOut, expectedBackRef) < 0f)
                    backOut = -backOut;

                // Anchor right on mid-thoracic back (38% from Spine to Spine2 = center of shoulder blades / mid-ribcage,
                // ~35-42 cm BELOW the head!)
                Vector3 midBackSurface = Vector3.Lerp(lowerSpine.position, upperSpine.position, 0.38f)
                                       + backOut * (0.095f * s);

                // Hard anatomical safety clamp while seated on bike: guarantee mid-back pivot NEVER exceeds Neck/Shoulder height!
                if (!_isEjected && _neck != null)
                {
                    float maxAllowedY = _neck.position.y - 0.14f * s;
                    if (midBackSurface.y > maxAllowedY)
                        midBackSurface.y = maxAllowedY;
                }

                // All baked Backpack*.obj models have +Z pointing OUTWARD away from the spine and +Y pointing UP along the spine!
                _backpackGo.transform.position = midBackSurface;
                _backpackGo.transform.rotation = Quaternion.LookRotation(backOut, spineUp);
                float packScale = _equippedBackpackIdx == 3 ? (s * 0.92f) : (s * 0.96f);
                SetWorldUniformScale(_backpackGo.transform, packScale);
            }
        }

        private static void SetWorldUniformScale(Transform tf, float desiredWorldScale)
        {
            Transform p = tf.parent;
            if (p == null)
            {
                tf.localScale = Vector3.one * desiredWorldScale;
                return;
            }
            Vector3 ps = p.lossyScale;
            tf.localScale = new Vector3(
                desiredWorldScale / Mathf.Max(0.0001f, Mathf.Abs(ps.x)),
                desiredWorldScale / Mathf.Max(0.0001f, Mathf.Abs(ps.y)),
                desiredWorldScale / Mathf.Max(0.0001f, Mathf.Abs(ps.z)));
        }

        private static GameObject AddGearPrim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Quaternion rot, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = rot;
            g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var col = g.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            return g;
        }

        private static Material MakeGearMat(Color col, float metallic, float smoothness, bool emissive)
        {
            if (_litShader == null) _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Standard");
            var m = new Material(_litShader);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col * 0.45f);
            }
            return m;
        }

        private static void DestroyObj(ref GameObject go)
        {
            if (go != null)
            {
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
                go = null;
            }
        }

        public void ClearExistingRider()
        {
            _isReady = false;
            _isEjected = false;
            DestroyObj(ref _helmetGo);
            DestroyObj(ref _visorGo);
            DestroyObj(ref _backpackGo);
            _michelleRuntimeBodyMat = null;
            _xbotRuntimeSurfaceMat = null;
            _xbotRuntimeJointsMat = null;
            if (_riderRoot != null)
            {
                if (Application.isPlaying) Destroy(_riderRoot.gameObject);
                else DestroyImmediate(_riderRoot.gameObject);
                _riderRoot = null;
            }
        }

        /// <summary>
        /// Immediately restores rider onto the saddle (used on Race Reset / Retry / Home).
        /// </summary>
        public void ForceRemountImmediate()
        {
            if (!_isEjected) return;
            _isEjected = false;
            _ejectElapsed = 0f;
            if (_riderRoot != null && _bikeRoot != null)
            {
                _riderRoot.SetParent(_bikeRoot, false);
                _riderRoot.localPosition = Vector3.zero;
                _riderRoot.localRotation = Quaternion.identity;
                _riderRoot.localScale = Vector3.one * (_riderScaleFactor / Mathf.Max(0.1f, Mathf.Abs(_bikeRoot.lossyScale.x)));
                if (_isReady && _hips != null)
                    SolveCyclingPose(0f);
            }
        }

        /// <summary>
        /// Launches the rider flying off the saddle over the handlebars like a real high-speed bicycle crash!
        /// Simulates full 3D ballistic flight, road-surface bounce & skidding ragdoll limb flailing, then remounts smoothly!
        /// </summary>
        public void TriggerCrashEjection(Vector3 launchWorldVelocity, float sideSign, float duration = 1.38f)
        {
            if (!_isReady || _riderRoot == null || _hips == null || _bikeRoot == null)
                return;
            if (_isEjected && _ejectElapsed < 0.35f)
                return;

            _ejectSideSign = Mathf.Abs(sideSign) >= 0.05f ? Mathf.Sign(sideSign) : 1f;
            _ejectDuration = Mathf.Clamp(duration, 0.95f, 2.20f);
            _ejectElapsed = 0f;
            _ejectBounceCount = 0f;

            // Detach rider into world space preserving exact current world scale & pose!
            Vector3 curHipsWorld = _hips.position;
            Quaternion curRootRot = _riderRoot.rotation;
            _hipsOffsetFromRiderRootLocal = Quaternion.Inverse(curRootRot) * (_riderRoot.position - curHipsWorld);

            _riderRoot.SetParent(null, true);
            _ejectPosWorld = curHipsWorld + Vector3.up * 0.14f;
            _ejectRotWorld = curRootRot;
            _ejectVelWorld = launchWorldVelocity;

            // High-energy forward somersault pitch + lateral roll & yaw tumble!
            _ejectAngVelDeg = new Vector3(
                430f,                          // Forward head-over-heels pitch over handlebars!
                _ejectSideSign * 195f,         // Yaw spin
                -_ejectSideSign * 310f         // Barrel roll
            );
            _isEjected = true;
        }

        private void OnDisable()
        {
            if (_isEjected)
                ForceRemountImmediate();
        }

        private void OnDestroy()
        {
            if (_riderRoot != null && _riderRoot.parent == null)
            {
                if (Application.isPlaying) Destroy(_riderRoot.gameObject);
                else DestroyImmediate(_riderRoot.gameObject);
            }
        }

        /// <summary>
        /// Computes exact Saddle top surface (in bikeRoot local space) and exact Left/Right Handlebar Grip
        /// centers (in Handlepivot local space) directly from Bicycle.prefab's actual 3D meshes!
        /// </summary>
        public static bool TryMeasureExactSocketsFromMeshes(Transform bikeRoot, out Vector3 outSaddleLocal, out Vector3 outLeftGripPivot, out Vector3 outRightGripPivot)
        {
            outSaddleLocal = new Vector3(0f, 0.56f, -0.44f);
            outLeftGripPivot = new Vector3(-0.52f, 0.16f, 0.12f);
            outRightGripPivot = new Vector3(0.52f, 0.16f, 0.12f);

            if (bikeRoot == null) return false;

            bool measuredAny = false;
            Transform handlePivot = FindDeepChild(bikeRoot, "Handlepivot");
            Transform handleTf = FindDeepChild(bikeRoot, "Handle");
            Transform bikeModelTf = FindDeepChild(bikeRoot, "BikeModel");

            // 1. Measure EXACT Saddle surface from BikeModel mesh vertices (highest region in rear half z < 0.05)
            if (bikeModelTf != null)
            {
                var mf = bikeModelTf.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                {
                    Vector3[] verts = mf.sharedMesh.vertices;
                    float maxSaddleY = float.MinValue;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        Vector3 world = bikeModelTf.TransformPoint(verts[i]);
                        Vector3 bikeLocal = bikeRoot.InverseTransformPoint(world);
                        if (bikeLocal.z < 0.05f && bikeLocal.z > -1.2f && Mathf.Abs(bikeLocal.x) < 0.35f)
                        {
                            if (bikeLocal.y > maxSaddleY)
                                maxSaddleY = bikeLocal.y;
                        }
                    }

                    if (maxSaddleY > -10f)
                    {
                        Vector3 sum = Vector3.zero;
                        int count = 0;
                        for (int i = 0; i < verts.Length; i++)
                        {
                            Vector3 world = bikeModelTf.TransformPoint(verts[i]);
                            Vector3 bikeLocal = bikeRoot.InverseTransformPoint(world);
                            if (bikeLocal.z < 0.05f && bikeLocal.z > -1.2f &&
                                Mathf.Abs(bikeLocal.x) < 0.35f &&
                                bikeLocal.y >= maxSaddleY - 0.06f)
                            {
                                sum += bikeLocal;
                                count++;
                            }
                        }

                        if (count > 0)
                        {
                            Vector3 avg = sum / count;
                            outSaddleLocal = new Vector3(0f, maxSaddleY, avg.z);
                            measuredAny = true;
                        }
                    }
                }
            }

            // 2. Measure EXACT Left & Right Handlebar Grip positions from Handle mesh vertices!
            if (handlePivot != null && handleTf != null)
            {
                var mf = handleTf.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                {
                    Vector3[] verts = mf.sharedMesh.vertices;
                    float minX = float.MaxValue;
                    float maxX = float.MinValue;

                    for (int i = 0; i < verts.Length; i++)
                    {
                        Vector3 world = handleTf.TransformPoint(verts[i]);
                        Vector3 pivotLocal = handlePivot.InverseTransformPoint(world);
                        if (pivotLocal.x < minX) minX = pivotLocal.x;
                        if (pivotLocal.x > maxX) maxX = pivotLocal.x;
                    }

                    if (maxX - minX > 0.3f)
                    {
                        Vector3 leftSum = Vector3.zero;
                        int leftCount = 0;
                        Vector3 rightSum = Vector3.zero;
                        int rightCount = 0;

                        // Average vertices near the outer rubber grip zone (within 0.16m of each bar end)
                        for (int i = 0; i < verts.Length; i++)
                        {
                            Vector3 world = handleTf.TransformPoint(verts[i]);
                            Vector3 pivotLocal = handlePivot.InverseTransformPoint(world);
                            if (pivotLocal.x <= minX + 0.16f)
                            {
                                leftSum += pivotLocal;
                                leftCount++;
                            }
                            if (pivotLocal.x >= maxX - 0.16f)
                            {
                                rightSum += pivotLocal;
                                rightCount++;
                            }
                        }

                        if (leftCount > 0 && rightCount > 0)
                        {
                            Vector3 lAvg = leftSum / leftCount;
                            Vector3 rAvg = rightSum / rightCount;
                            // Symmetric clean grip center pulled slightly inward from very tip so full palm wraps rubber grip
                            float gripHalfWidth = Mathf.Max(0.25f, (Mathf.Abs(lAvg.x) + Mathf.Abs(rAvg.x)) * 0.5f - 0.04f);
                            float gripY = (lAvg.y + rAvg.y) * 0.5f;
                            float gripZ = (lAvg.z + rAvg.z) * 0.5f;

                            outLeftGripPivot = new Vector3(-gripHalfWidth, gripY, gripZ);
                            outRightGripPivot = new Vector3(gripHalfWidth, gripY, gripZ);
                            measuredAny = true;
                        }
                    }
                }
            }

            return measuredAny;
        }

        private void CacheBikeSockets()
        {
            _handlePivot = FindDeepChild(_bikeRoot, "Handlepivot");
            _handleMeshTransform = FindDeepChild(_bikeRoot, "Handle");
            _bikeModelTransform = FindDeepChild(_bikeRoot, "BikeModel");
            _pedalier = FindDeepChild(_bikeRoot, "Pedalier");
            Transform pedalLeft = FindDeepChild(_bikeRoot, "PedalLeft");
            Transform pedalRight = FindDeepChild(_bikeRoot, "PedalRight");

            Renderer rA = pedalLeft != null ? pedalLeft.GetComponentInChildren<Renderer>() : null;
            Renderer rB = pedalRight != null ? pedalRight.GetComponentInChildren<Renderer>() : null;

            if (rA != null && rB != null)
            {
                float xA = _bikeRoot.InverseTransformPoint(rA.bounds.center).x;
                float xB = _bikeRoot.InverseTransformPoint(rB.bounds.center).x;
                if (xA <= xB)
                {
                    _pedalLeftRend = rA;
                    _pedalRightRend = rB;
                }
                else
                {
                    _pedalLeftRend = rB;
                    _pedalRightRend = rA;
                }
            }
            else
            {
                _pedalLeftRend = rA;
                _pedalRightRend = rB;
            }
        }

        private void BindMixamoBones()
        {
            _hips     = FindBone("Hips");
            _spine    = FindBone("Spine");
            _spine1   = FindBone("Spine1", "Abdomen", "Torso");
            _spine2   = FindBone("Spine2", "Chest");
            _neck     = FindBone("Neck");
            _head     = FindBone("Head");

            _lUpLeg   = FindBone("LeftUpLeg", "UpperLeg.L");
            _lLeg     = FindBone("LeftLeg", "LowerLeg.L");
            _lFoot    = FindBone("LeftFoot", "Foot.L");
            _lToe     = FindBone("LeftToeBase", "Toe.L");

            _rUpLeg   = FindBone("RightUpLeg", "UpperLeg.R");
            _rLeg     = FindBone("RightLeg", "LowerLeg.R");
            _rFoot    = FindBone("RightFoot", "Foot.R");
            _rToe     = FindBone("RightToeBase", "Toe.R");

            _lArm       = FindBone("LeftArm", "UpperArm.L");
            _lForeArm   = FindBone("LeftForeArm", "LowerArm.L");
            _lHand      = FindBone("LeftHand", "Wrist.L");
            _lMidFinger = FindBone("LeftHandMiddle1", "Middle1.L");

            _rArm       = FindBone("RightArm", "UpperArm.R");
            _rForeArm   = FindBone("RightForeArm", "LowerArm.R");
            _rHand      = FindBone("RightHand", "Wrist.R");
            _rMidFinger = FindBone("RightHandMiddle1", "Middle1.R");
        }

        private void AutoOrientAndScaleRider()
        {
            Transform topRef = FindBone("HeadTop_End", "Head_end");
            if (topRef == null) topRef = _head;

            float rawHeight = 1.75f;
            if (topRef != null && _lFoot != null)
            {
                float h = Mathf.Abs(topRef.position.y - _lFoot.position.y);
                if (h > 0.25f) rawHeight = h;
            }

            float scaleFactor = Mathf.Clamp(desiredRiderHeight / rawHeight, 0.2f, 5.0f);
            _riderRoot.localScale = Vector3.one * scaleFactor;
            _riderScaleFactor = scaleFactor * (_bikeRoot != null ? Mathf.Max(0.1f, Mathf.Abs(_bikeRoot.lossyScale.x)) : 1f);

            // Ensure rider faces bike forward (+Z): Left leg must be on -X side of bike!
            Vector3 lLocal = _bikeRoot.InverseTransformPoint(_lUpLeg.position);
            Vector3 rLocal = _bikeRoot.InverseTransformPoint(_rUpLeg.position);
            if (lLocal.x > rLocal.x)
            {
                _riderRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        private void CacheBindPosesAndAnatomicalOffsets()
        {
            _hipsBindLocalRot = _hips.localRotation;
            if (_spine != null)  _spineBindLocalRot  = _spine.localRotation;
            if (_spine1 != null) _spine1BindLocalRot = _spine1.localRotation;
            if (_spine2 != null) _spine2BindLocalRot = _spine2.localRotation;
            if (_neck != null)   _neckBindLocalRot   = _neck.localRotation;
            if (_head != null)   _headBindLocalRot   = _head.localRotation;

            _lUpLegBind = _lUpLeg.localRotation;
            _lLegBind   = _lLeg.localRotation;
            _lFootBind  = _lFoot.localRotation;
            _rUpLegBind = _rUpLeg.localRotation;
            _rLegBind   = _rLeg.localRotation;
            _rFootBind  = _rFoot.localRotation;

            if (_lArm != null)     _lArmBind     = _lArm.localRotation;
            if (_lForeArm != null) _lForeArmBind = _lForeArm.localRotation;
            if (_lHand != null)    _lHandBind    = _lHand.localRotation;
            if (_rArm != null)     _rArmBind     = _rArm.localRotation;
            if (_rForeArm != null) _rForeArmBind = _rForeArm.localRotation;
            if (_rHand != null)    _rHandBind    = _rHand.localRotation;

            _upperLegLen = Vector3.Distance(_lUpLeg.position, _lLeg.position);
            _lowerLegLen = Vector3.Distance(_lLeg.position, _lFoot.position);
            if (_lArm != null && _lForeArm != null && _lHand != null)
            {
                _upperArmLen = Vector3.Distance(_lArm.position, _lForeArm.position);
                _lowerArmLen = Vector3.Distance(_lForeArm.position, _lHand.position);
            }

            // Measure exact distance from Hips bone down to the underside of the buttocks (glute cushion contact!)
            float hipToThighY = Mathf.Max(0.03f, _hips.position.y - _lUpLeg.position.y);
            _hipsToSeatBottom = Mathf.Max(0.02f, hipToThighY + 0.015f - seatSinkAdjustment);

            // Measure exact Wrist-to-Palm distance so the PALM (not wrist!) wraps around the handlebar grip!
            if (_lHand != null && _lMidFinger != null)
                _wristToPalmDist = Mathf.Clamp(Vector3.Distance(_lHand.position, _lMidFinger.position) * 0.92f, 0.05f, 0.18f);
            else
                _wristToPalmDist = _lowerArmLen * 0.28f;

            // Measure Ankle-to-Sole offsets so the shoe sole rests squarely on top of the pedal!
            if (_lFoot != null && _lToe != null)
            {
                _ankleToSoleHeight = Mathf.Clamp(Mathf.Abs(_lFoot.position.y - _lToe.position.y) + 0.03f, 0.06f, 0.18f);
                _ankleToBallFwd = Mathf.Clamp(Vector3.Distance(_lFoot.position, _lToe.position) * 0.55f, 0.05f, 0.18f);
            }
        }

        private void CurlFingersAroundBar()
        {
            foreach (Transform t in _riderRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                bool isLeft = n.Contains("Left") || n.EndsWith(".L");
                float dir = isLeft ? -1f : 1f;

                if (n.Contains("Index1") || n.Contains("Middle1") || n.Contains("Ring1") || n.Contains("Pinky1"))
                {
                    t.localRotation *= Quaternion.Euler(0f, 0f, dir * 52f);
                }
                else if (n.Contains("Index2") || n.Contains("Middle2") || n.Contains("Ring2") || n.Contains("Pinky2"))
                {
                    t.localRotation *= Quaternion.Euler(0f, 0f, dir * 58f);
                }
                else if (n.Contains("Index3") || n.Contains("Middle3") || n.Contains("Ring3") || n.Contains("Pinky3"))
                {
                    t.localRotation *= Quaternion.Euler(0f, 0f, dir * 42f);
                }
                else if (n.Contains("Thumb2") || n.Contains("Thumb3"))
                {
                    t.localRotation *= Quaternion.Euler(0f, dir * 24f, dir * 22f);
                }
            }
        }

        private void LateUpdate()
        {
            if (!_isReady || _bikeRoot == null || _hips == null) return;
            if (_isEjected)
            {
                SimulateRagdollCrashFlight(Time.deltaTime);
                return;
            }
            SolveCyclingPose(Time.deltaTime);
        }

        private void SimulateRagdollCrashFlight(float dt)
        {
            if (_riderRoot == null || _bikeRoot == null || _hips == null)
            {
                _isEjected = false;
                return;
            }

            dt = Mathf.Min(dt, 0.05f);
            _ejectElapsed += dt;

            if (_ejectElapsed >= _ejectDuration)
            {
                ForceRemountImmediate();
                return;
            }

            float remountPhase01 = Mathf.Clamp01((_ejectElapsed - (_ejectDuration - 0.26f)) / 0.26f);

            // 1. Ballistic 3D gravity + exact curved spline road ground bounce & asphalt friction skid!
            _ejectVelWorld.y -= 23.5f * dt;
            _ejectPosWorld += _ejectVelWorld * dt;

            float roadSurfaceY = _bikeRoot.position.y - 0.55f;
            var gm = BikeRunGameManager.Instance;
            if (gm != null && gm.trackGenerator != null && gm.trackGenerator.Spline != null)
            {
                float approxDist = _playerBike != null ? _playerBike.DistanceAlongTrack : 0f;
                TrackSample rs = gm.trackGenerator.Spline.FindClosestSample(_ejectPosWorld, approxDist, out float lat);
                float maxLat = gm.trackGenerator.HalfTrackWidth - 1.1f;
                if (Mathf.Abs(lat) > maxLat)
                {
                    Vector3 clamped = rs.Position + rs.Right * (Mathf.Sign(lat) * maxLat);
                    _ejectPosWorld.x = clamped.x;
                    _ejectPosWorld.z = clamped.z;
                    _ejectVelWorld *= 0.75f;
                }
                roadSurfaceY = (rs.Position + rs.Right * Mathf.Clamp(lat, -maxLat, maxLat)).y;
            }

            float minHipsGroundY = roadSurfaceY + 0.44f;
            bool touchingAsphalt = false;
            if (_ejectPosWorld.y <= minHipsGroundY)
            {
                _ejectPosWorld.y = minHipsGroundY;
                touchingAsphalt = true;
                if (_ejectVelWorld.y < -2.2f)
                {
                    // Physical bounce off the asphalt + dust/spark puff!
                    _ejectVelWorld.y = -_ejectVelWorld.y * 0.36f;
                    _ejectVelWorld.x *= 0.72f;
                    _ejectVelWorld.z *= 0.72f;
                    _ejectAngVelDeg *= 0.68f;
                    _ejectBounceCount += 1f;
                    if (_ejectBounceCount <= 2.1f && BikeRunVfxManager.Instance != null)
                        BikeRunVfxManager.Instance.SpawnSmashOrTakedownExplosion(_ejectPosWorld - Vector3.up * 0.25f, new Color(1.0f, 0.62f, 0.22f));
                }
                else
                {
                    _ejectVelWorld.y = 0f;
                    _ejectVelWorld.x = Mathf.Lerp(_ejectVelWorld.x, 0f, dt * 6.5f);
                    _ejectVelWorld.z = Mathf.Lerp(_ejectVelWorld.z, 0f, dt * 6.5f);
                    _ejectAngVelDeg = Vector3.Lerp(_ejectAngVelDeg, Vector3.zero, dt * 7.5f);
                }
            }

            _ejectRotWorld = _ejectRotWorld * Quaternion.Euler(_ejectAngVelDeg * dt);

            // Smoothly pull back onto the saddle during the final 0.26s recovery window so remount looks seamless!
            Vector3 saddleWorld = _bikeRoot.TransformPoint(saddleLocalPos + new Vector3(0f, _hipsToSeatBottom, 0f));
            Vector3 activeHipsPos = remountPhase01 > 0f
                ? Vector3.Lerp(_ejectPosWorld, saddleWorld, remountPhase01 * remountPhase01)
                : _ejectPosWorld;
            Quaternion activeRootRot = remountPhase01 > 0f
                ? Quaternion.Slerp(_ejectRotWorld, _bikeRoot.rotation, remountPhase01)
                : _ejectRotWorld;

            _riderRoot.rotation = activeRootRot;
            _riderRoot.position = activeHipsPos + (activeRootRot * _hipsOffsetFromRiderRootLocal);

            // 2. Articulated Multi-Joint Ragdoll Limb Flail (arms, legs, knees, elbows & spine flail dynamically under inertia!)
            float t = _ejectElapsed;
            float flailAmp = (touchingAsphalt ? 0.55f : 1.0f) * (1f - remountPhase01);
            float w1 = Mathf.Sin(t * 15.5f) * flailAmp;
            float w2 = Mathf.Cos(t * 13.2f + 1.1f) * flailAmp;
            float w3 = Mathf.Sin(t * 18.4f + 2.3f) * flailAmp;

            _hips.localRotation = _hipsBindLocalRot;
            if (_spine != null)  _spine.localRotation  = _spineBindLocalRot  * Quaternion.Euler(18f * flailAmp + w1 * 16f, w2 * 14f, _ejectSideSign * 12f * flailAmp);
            if (_spine1 != null) _spine1.localRotation = _spine1BindLocalRot * Quaternion.Euler(14f * flailAmp + w2 * 14f, 0f, w1 * 10f);
            if (_spine2 != null) _spine2.localRotation = _spine2BindLocalRot * Quaternion.Euler(10f * flailAmp, w3 * 12f, 0f);
            if (_neck != null)   _neck.localRotation   = _neckBindLocalRot   * Quaternion.Euler(w2 * 18f, w1 * 15f, 0f);
            if (_head != null)   _head.localRotation   = _headBindLocalRot   * Quaternion.Euler(w1 * 16f, 0f, w2 * 14f);

            // Flailing windmilling arms & bent elbows
            if (_lArm != null)     _lArm.localRotation     = _lArmBind     * Quaternion.Euler(-48f * flailAmp + w1 * 38f, -24f * flailAmp, -36f * flailAmp + w2 * 25f);
            if (_rArm != null)     _rArm.localRotation     = _rArmBind     * Quaternion.Euler(-44f * flailAmp - w1 * 38f,  24f * flailAmp,  36f * flailAmp - w2 * 25f);
            if (_lForeArm != null) _lForeArm.localRotation = _lForeArmBind * Quaternion.Euler(0f, -42f * flailAmp + w3 * 28f, 0f);
            if (_rForeArm != null) _rForeArm.localRotation = _rForeArmBind * Quaternion.Euler(0f,  42f * flailAmp - w3 * 28f, 0f);

            // Sprawled pedaling/tumbling legs & knees
            _lUpLeg.localRotation = _lUpLegBind * Quaternion.Euler(-28f * flailAmp + w2 * 42f, -14f * flailAmp, -16f * flailAmp);
            _rUpLeg.localRotation = _rUpLegBind * Quaternion.Euler(-22f * flailAmp - w2 * 42f,  14f * flailAmp,  16f * flailAmp);
            _lLeg.localRotation   = _lLegBind   * Quaternion.Euler(46f * flailAmp + Mathf.Abs(w1) * 36f, 0f, 0f);
            _rLeg.localRotation   = _rLegBind   * Quaternion.Euler(42f * flailAmp + Mathf.Abs(w3) * 36f, 0f, 0f);
            _lFoot.localRotation  = _lFootBind  * Quaternion.Euler(w1 * 22f, 0f, 0f);
            _rFoot.localRotation  = _rFootBind  * Quaternion.Euler(-w1 * 22f, 0f, 0f);

            // Keep Real 3D Helmet, Sunglasses & Mid-Back Backpack locked onto the tumbling rider's live head & back!
            UpdateEquippedGearTransforms();
        }

        private void SolveCyclingPose(float dt)
        {
            // 1. Reset to clean bind rotations
            _hips.localRotation = _hipsBindLocalRot;
            if (_spine != null)    _spine.localRotation    = _spineBindLocalRot;
            if (_spine1 != null)   _spine1.localRotation   = _spine1BindLocalRot;
            if (_spine2 != null)   _spine2.localRotation   = _spine2BindLocalRot;
            if (_neck != null)     _neck.localRotation     = _neckBindLocalRot;
            if (_head != null)     _head.localRotation     = _headBindLocalRot;
            _lUpLeg.localRotation = _lUpLegBind;
            _lLeg.localRotation   = _lLegBind;
            _lFoot.localRotation  = _lFootBind;
            _rUpLeg.localRotation = _rUpLegBind;
            _rLeg.localRotation   = _rLegBind;
            _rFoot.localRotation  = _rFootBind;
            if (_lArm != null)     _lArm.localRotation     = _lArmBind;
            if (_lForeArm != null) _lForeArm.localRotation = _lForeArmBind;
            if (_lHand != null)    _lHand.localRotation    = _lHandBind;
            if (_rArm != null)     _rArm.localRotation     = _rArmBind;
            if (_rForeArm != null) _rForeArm.localRotation = _rForeArmBind;
            if (_rHand != null)    _rHand.localRotation    = _rHandBind;

            Vector3 bikeRight = _bikeRoot.right;
            Vector3 bikeUp = _bikeRoot.up;
            Vector3 bikeFwd = _bikeRoot.forward;

            // 2. Dynamic athletic lean (seated solidly on saddle when grounded!)
            bool inAir = _playerBike != null && !_playerBike.isGrounded;
            bool boosting = _playerBike != null && _playerBike.IsBoosting;
            bool pedaling = _playerBike != null && _playerBike.controlsEnabled && _playerBike.IsHoldingInput && !inAir;

            float targetLean = baseTorsoLeanDeg;
            if (inAir && _playerBike.IsHoldingInput) targetLean = airTuckLeanDeg;
            else if (boosting) targetLean = boostTorsoLeanDeg;
            else if (pedaling) targetLean = baseTorsoLeanDeg + 5f;

            _currentLeanDeg = dt > 0f ? Mathf.Lerp(_currentLeanDeg, targetLean, dt * 8f) : targetLean;

            // ZERO gap on ground! Only subtle lift when airborne doing stunts
            float airLift = inAir ? 0.08f : 0f;
            float seatYOffset = _hipsToSeatBottom + airLift;

            // Compute exact Hips world target right on top of the measured 3D saddle!
            Vector3 hipsTargetWorld = _bikeRoot.TransformPoint(saddleLocalPos + new Vector3(0f, seatYOffset, -0.02f));
            _riderRoot.position += (hipsTargetWorld - _hips.position);

            // Compute exact Handlebar Grip targets first so torso lean auto-adjusts for guaranteed 100% hand-to-bar reach!
            Vector3 leftGripWorld = _handlePivot != null
                ? _handlePivot.TransformPoint(leftGripPivotLocal)
                : _bikeRoot.TransformPoint(new Vector3(-0.52f, 1.05f, 0.72f));
            Vector3 rightGripWorld = _handlePivot != null
                ? _handlePivot.TransformPoint(rightGripPivotLocal)
                : _bikeRoot.TransformPoint(new Vector3(0.52f, 1.05f, 0.72f));

            // 3. Apply forward torso lean around bikeRight — and auto-lean extra if shoulders are too far from grips!
            ApplyTorsoLean(_currentLeanDeg, bikeRight, hipsTargetWorld);

            if (_lArm != null && _rArm != null)
            {
                float maxComfortableReach = (_upperArmLen + _lowerArmLen + _wristToPalmDist) * 0.87f;
                for (int iter = 0; iter < 4; iter++)
                {
                    float curReach = Mathf.Max(
                        Vector3.Distance(_lArm.position, leftGripWorld),
                        Vector3.Distance(_rArm.position, rightGripWorld));
                    if (curReach <= maxComfortableReach || _currentLeanDeg >= 66f)
                        break;

                    float extraLean = Mathf.Clamp((curReach - maxComfortableReach) * 48f, 3f, 12f);
                    ApplyTorsoLean(Mathf.Min(68f, _currentLeanDeg + extraLean), bikeRight, hipsTargetWorld);
                    _currentLeanDeg = Mathf.Min(68f, _currentLeanDeg + extraLean);
                }
            }

            // 4. Leg 2-Bone IK -> Ball of shoe directly on spinning PedalLeft & PedalRight!
            Vector3 leftPedalTop = GetPedalWorldPos(isLeft: true, dt: dt);
            Vector3 rightPedalTop = GetPedalWorldPos(isLeft: false, dt: dt);

            // Convert shoe-sole target into ankle-bone target (ankle is slightly above & behind pedal center)
            Vector3 ankleOffset = bikeUp * _ankleToSoleHeight - bikeFwd * _ankleToBallFwd;
            Vector3 leftAnkleTarget = leftPedalTop + ankleOffset;
            Vector3 rightAnkleTarget = rightPedalTop + ankleOffset;

            Vector3 leftKneePole  = _lUpLeg.position + bikeFwd * 1.45f - bikeRight * 0.22f + bikeUp * 0.15f;
            Vector3 rightKneePole = _rUpLeg.position + bikeFwd * 1.45f + bikeRight * 0.22f + bikeUp * 0.15f;

            SolveTwoBoneIK(_lUpLeg, _lLeg, _lFoot, leftAnkleTarget, leftKneePole, _upperLegLen, _lowerLegLen);
            SolveTwoBoneIK(_rUpLeg, _rLeg, _rFoot, rightAnkleTarget, rightKneePole, _upperLegLen, _lowerLegLen);

            // Level both feet horizontally so soles sit flat on the pedals
            AlignFootFlat(_lFoot, _lToe, bikeFwd, bikeUp);
            AlignFootFlat(_rFoot, _rToe, bikeFwd, bikeUp);

            // 5. Arm 2-Bone IK -> PALM CENTER locked directly onto measured Handlebar Grips!
            if (_lArm != null && _lForeArm != null && _lHand != null &&
                _rArm != null && _rForeArm != null && _rHand != null)
            {
                // Pull wrist target slightly behind/above the grip by _wristToPalmDist so the PALM lands directly ON the bar!
                Vector3 lApproach = (_lArm.position - leftGripWorld).normalized;
                Vector3 rApproach = (_rArm.position - rightGripWorld).normalized;
                Vector3 leftWristTarget  = leftGripWorld  + (lApproach * 0.78f + bikeUp * 0.35f).normalized * _wristToPalmDist;
                Vector3 rightWristTarget = rightGripWorld + (rApproach * 0.78f + bikeUp * 0.35f).normalized * _wristToPalmDist;

                // Natural athletic elbow bend (outward & downward)
                Vector3 leftElbowPole  = _lArm.position - bikeRight * 0.95f - bikeUp * 0.90f - bikeFwd * 0.30f;
                Vector3 rightElbowPole = _rArm.position + bikeRight * 0.95f - bikeUp * 0.90f - bikeFwd * 0.30f;

                SolveTwoBoneIK(_lArm, _lForeArm, _lHand, leftWristTarget, leftElbowPole, _upperArmLen, _lowerArmLen);
                SolveTwoBoneIK(_rArm, _rForeArm, _rHand, rightWristTarget, rightElbowPole, _upperArmLen, _lowerArmLen);

                // Orient hands so palms point right onto the handlebar tube!
                OrientHandToGrip(_lHand, _lMidFinger, leftGripWorld);
                OrientHandToGrip(_rHand, _rMidFinger, rightGripWorld);
            }

            // 6. Update Real 3D PBR Helmet, Visor & Mid-Back Backpack/Jetpack/Wings in exact live posed space!
            UpdateEquippedGearTransforms();
        }

        private void ApplyTorsoLean(float leanDeg, Vector3 bikeRight, Vector3 hipsTargetWorld)
        {
            // Reset torso chain before applying leanDeg so iterative auto-reach never double-rotates
            _hips.localRotation = _hipsBindLocalRot;
            if (_spine != null)  _spine.localRotation  = _spineBindLocalRot;
            if (_spine1 != null) _spine1.localRotation = _spine1BindLocalRot;
            if (_spine2 != null) _spine2.localRotation = _spine2BindLocalRot;
            if (_neck != null)   _neck.localRotation   = _neckBindLocalRot;
            if (_head != null)   _head.localRotation   = _headBindLocalRot;

            _hips.rotation = Quaternion.AngleAxis(leanDeg * 0.25f, bikeRight) * _hips.rotation;
            if (_spine != null)  _spine.rotation  = Quaternion.AngleAxis(leanDeg * 0.30f, bikeRight) * _spine.rotation;
            if (_spine1 != null) _spine1.rotation = Quaternion.AngleAxis(leanDeg * 0.27f, bikeRight) * _spine1.rotation;
            if (_spine2 != null) _spine2.rotation = Quaternion.AngleAxis(leanDeg * 0.18f, bikeRight) * _spine2.rotation;

            // Counter-pitch neck & head so rider looks forward down the track
            if (_neck != null) _neck.rotation = Quaternion.AngleAxis(-leanDeg * 0.48f, bikeRight) * _neck.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-leanDeg * 0.42f, bikeRight) * _head.rotation;

            // Re-pin hips AFTER pelvis pitch so butt stays locked 100% flush onto the saddle!
            _riderRoot.position += (hipsTargetWorld - _hips.position);
        }

        private void AlignFootFlat(Transform foot, Transform toe, Vector3 bikeFwd, Vector3 bikeUp)
        {
            if (foot == null || toe == null) return;
            Vector3 curToeDir = (toe.position - foot.position).normalized;
            if (curToeDir.sqrMagnitude < 0.0001f) return;
            Vector3 desiredToeDir = (bikeFwd - bikeUp * 0.10f).normalized;
            foot.rotation = Quaternion.FromToRotation(curToeDir, desiredToeDir) * foot.rotation;
        }

        private static void OrientHandToGrip(Transform hand, Transform midFinger, Vector3 gripPos)
        {
            if (hand == null || midFinger == null) return;
            Vector3 curDir = (midFinger.position - hand.position).normalized;
            Vector3 desiredDir = (gripPos - hand.position).normalized;
            if (curDir.sqrMagnitude > 0.0001f && desiredDir.sqrMagnitude > 0.0001f)
            {
                hand.rotation = Quaternion.FromToRotation(curDir, desiredDir) * hand.rotation;
            }
        }

        private Vector3 GetPedalWorldPos(bool isLeft, float dt)
        {
            Renderer rend = isLeft ? _pedalLeftRend : _pedalRightRend;
            if (rend != null)
            {
                return rend.bounds.center + _bikeRoot.up * 0.04f;
            }

            if (_pedalier != null)
            {
                _syntheticCrankAngle += dt * 4f;
                float phase = _syntheticCrankAngle + (isLeft ? 0f : Mathf.PI);
                float r = 0.24f;
                Vector3 local = new Vector3(isLeft ? -0.22f : 0.22f, Mathf.Sin(phase) * r, Mathf.Cos(phase) * r);
                return _pedalier.position + _bikeRoot.TransformDirection(local);
            }

            return _bikeRoot.TransformPoint(new Vector3(isLeft ? -0.22f : 0.22f, -0.35f, -0.10f));
        }

        private static void SolveTwoBoneIK(Transform root, Transform mid, Transform tip, Vector3 targetPos, Vector3 polePos, float lenA, float lenB)
        {
            Vector3 rootPos = root.position;
            Vector3 toTarget = targetPos - rootPos;
            float dist = toTarget.magnitude;
            if (dist < 0.001f) return;

            float minDist = Mathf.Abs(lenA - lenB) + 0.02f;
            float maxDist = (lenA + lenB) - 0.015f;
            float c = Mathf.Clamp(dist, minDist, maxDist);

            Vector3 dirToTarget = toTarget / dist;
            float cosAngle = Mathf.Clamp((lenA * lenA + c * c - lenB * lenB) / (2f * lenA * c), -1f, 1f);
            float angle = Mathf.Acos(cosAngle);

            Vector3 poleVec = polePos - rootPos;
            Vector3 bendAxis = Vector3.ProjectOnPlane(poleVec, dirToTarget);
            if (bendAxis.sqrMagnitude < 0.0001f)
                bendAxis = Vector3.Cross(dirToTarget, Vector3.right);
            bendAxis.Normalize();

            Vector3 desiredUpperDir = dirToTarget * Mathf.Cos(angle) + bendAxis * Mathf.Sin(angle);
            Vector3 curUpperDir = (mid.position - rootPos).normalized;
            if (curUpperDir.sqrMagnitude > 0.0001f)
            {
                root.rotation = Quaternion.FromToRotation(curUpperDir, desiredUpperDir) * root.rotation;
            }

            Vector3 curLowerDir = (tip.position - mid.position).normalized;
            Vector3 desiredLowerDir = (targetPos - mid.position).normalized;
            if (curLowerDir.sqrMagnitude > 0.0001f && desiredLowerDir.sqrMagnitude > 0.0001f)
            {
                mid.rotation = Quaternion.FromToRotation(curLowerDir, desiredLowerDir) * mid.rotation;
            }
        }

        private static void ApplySuitTint(GameObject riderGo, Color tint)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in riderGo.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", tint);
                mpb.SetColor("baseColorFactor", tint);
                r.SetPropertyBlock(mpb);
            }
        }

        private Transform FindBone(params string[] suffixes)
        {
            if (_riderRoot == null) return null;
            var all = _riderRoot.GetComponentsInChildren<Transform>(true);
            foreach (var s in suffixes)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    string n = all[i].name;
                    if (n.Equals(s, StringComparison.OrdinalIgnoreCase) ||
                        n.EndsWith(":" + s, StringComparison.OrdinalIgnoreCase) ||
                        n.EndsWith("_" + s, StringComparison.OrdinalIgnoreCase))
                    {
                        return all[i];
                    }
                }
            }
            return null;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == targetName) return child;
                Transform found = FindDeepChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_bikeRoot == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(_bikeRoot.TransformPoint(saddleLocalPos), 0.06f);
            if (_handlePivot != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(_handlePivot.TransformPoint(leftGripPivotLocal), 0.05f);
                Gizmos.DrawSphere(_handlePivot.TransformPoint(rightGripPivotLocal), 0.05f);
            }
        }
#endif
    }
}
