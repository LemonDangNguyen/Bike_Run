using System;
using UnityEngine;

namespace BikeRun
{
    public enum RivalArchetype
    {
        Bruiser = 0,     // Road Rash rammer: tracks player lane & charges side-slams!
        Sprinter = 1,    // Asphalt Nitro-spammer: fires visible Nitro flames & burst surges!
        Trickster = 2,   // Sonic Forces trapper: drops glowing Shock Mines when player drafts!
        ApexAce = 3,     // Precision speed demon: hugs optimal apex & unleashes Final Sprint Nitro!
        Boss = 4         // Chapter Boss: 3-HP armor bar, twin Shock Mines, Golden Overdrive & Taunts!
    }

    /// <summary>
    /// Personality-Driven Peloton AI Rival & Chapter Boss System (Mario Kart + Asphalt + Road Rash + Sonic Forces):
    /// - 5 Distinct Archetypes with visible Nitro Flames, Takedown Spark Bursts, Shock Mine Traps & Side-Slams!
    /// - Bosses have a 3-HP Armor Bar, telegraphed Shock Mine barrages, Golden Overdrive surges & live taunts!
    /// </summary>
    public class BikeRunRivalAI : MonoBehaviour
    {
        public string rivalName = "RIVAL";
        public RivalArchetype archetype = RivalArchetype.ApexAce;
        public float baseLaneOffset = -3.4f;
        public float targetSpeed = 20.5f;
        public float rubberBandStrength = 0.28f;
        public float packBiasMeters = 0f;
        public bool usesTrueUnnerfedPace = false; // Top 3 Aces & Chapter Bosses NEVER slow down to give free wins!
        public bool isBossRival = false;
        public bool isWantedNemesis = false;
        public bool nemesisBountyClaimed = false;
        public int bossMaxHp = 3;
        public int bossHp = 3;

        private BikeRunTrackGenerator _track;
        private BikeRunBikeController _playerBike;
        private BikeRunVehicleVisuals _vehicleVisuals;
        private Transform _frontWheel;
        private Transform _rearWheel;
        private Transform _pedalier;
        private MeshRenderer _frameRenderer;
        private MaterialPropertyBlock _mpb;

        // Floating 3D overhead name & distance tag + Wanted Nemesis 3D Beacon + combat VFX
        private TextMesh _nameTagMesh;
        private Transform _nameTagRoot;
        private GameObject _nemesisBeaconGo;
        private MeshRenderer _nemesisCoreRend;
        private ParticleSystem _nitroVfx;
        private ParticleSystem _sparkVfx;

        private bool _racing;
        private bool _finished;
        private bool _eliminated;
        private bool _finalSprintActive;
        private bool _bossOverdriveTriggered;
        private float _distanceAlongTrack;
        private float _lateralOffset;
        private float _heightAboveRoad;
        private float _velY;
        private float _currentSpeed;
        private float _airPitch;
        private float _leanDeg;
        private bool _inAir;
        private float _personalityOffset;
        private float _launchCooldown;

        // Archetype active skill timers
        private float _aiNitroTimer;
        private float _aiNitroCooldown;
        private float _trapCooldown;
        private float _slamChargeTimer;

        // Takedown / bump stagger state
        private float _knockoutTimer;
        private float _knockoutPushDir;
        private float _bumpCooldown;
        private float _cryoSlowTimer;

        public float DistanceAlongTrack => _distanceAlongTrack;
        public float LateralOffset => _lateralOffset;
        public float CurrentSpeed => _currentSpeed;
        public float CurrentZ => _distanceAlongTrack;
        public bool HasFinished => _finished;
        public bool IsEliminated => _eliminated;
        public bool IsKnockedOut => _knockoutTimer > 0f;
        public bool IsCryoSlowed => _cryoSlowTimer > 0f;
        public bool IsUsingNitro => _aiNitroTimer > 0f;
        public bool IsChargingSlam => _slamChargeTimer > 0f;
        public int BossHp => bossHp;
        public int BossMaxHp => bossMaxHp;

        public void Initialize(BikeRunTrackGenerator track, BikeRunBikeController player, Color paintColor, float lane, float speed, string nameTag, float packBias)
        {
            _track = track;
            _playerBike = player;
            baseLaneOffset = lane;
            targetSpeed = speed;
            rivalName = nameTag;
            packBiasMeters = packBias;
            _personalityOffset = UnityEngine.Random.Range(-1.8f, 1.8f);

            var legacy = GetComponent<BicycleVehicle>();
            if (legacy != null) legacy.enabled = false;
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            foreach (var col in GetComponentsInChildren<Collider>(true))
                col.enabled = false;
            foreach (var tr in GetComponentsInChildren<TrailRenderer>(true))
                tr.emitting = false;

            _frontWheel = FindDeepChild(transform, "FrontTyreShape");
            _rearWheel = FindDeepChild(transform, "RearTyreShape");
            _pedalier = FindDeepChild(transform, "Pedalier");
            var model = FindDeepChild(transform, "BikeModel");
            if (model != null)
            {
                _frameRenderer = model.GetComponent<MeshRenderer>();
                _mpb = new MaterialPropertyBlock();
                _frameRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", paintColor);
                _frameRenderer.SetPropertyBlock(_mpb);
            }

            // Style untextured Mixamo XBot rival suit (Alpha_Surface / Alpha_Joints) into sleek pro racing team jersey + carbon armor!
            var suitBlock = new MaterialPropertyBlock();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = smr.gameObject.name;
                if (n.IndexOf("Alpha_Surface", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    smr.GetPropertyBlock(suitBlock);
                    suitBlock.SetColor("_BaseColor", paintColor);
                    suitBlock.SetColor("baseColorFactor", paintColor);
                    smr.SetPropertyBlock(suitBlock);
                }
                else if (n.IndexOf("Alpha_Joints", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Color carbon = new Color(0.17f, 0.19f, 0.23f, 1f);
                    smr.GetPropertyBlock(suitBlock);
                    suitBlock.SetColor("_BaseColor", carbon);
                    suitBlock.SetColor("baseColorFactor", carbon);
                    smr.SetPropertyBlock(suitBlock);
                }
            }

            BuildOverheadNameTag(paintColor);
            BuildCombatVfx();
            ResetToStart(0f);
        }

        private void BuildCombatVfx()
        {
            Shader ps = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (ps == null) ps = Shader.Find("Sprites/Default");
            if (ps == null) return;

            Texture2D streakTex = BikeRunBikeController.CreateWindStreakTexture(64, 16);
            Texture2D dotTex = BikeRunBikeController.CreateSoftDotTexture(64);

            // Rear Rival/Boss Nitro Jet Exhaust!
            var nGo = new GameObject("RivalNitroVFX");
            nGo.transform.SetParent(transform, false);
            nGo.transform.localPosition = new Vector3(0f, -0.08f, -1.25f);
            nGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _nitroVfx = nGo.AddComponent<ParticleSystem>();
            var nm = _nitroVfx.main;
            nm.startLifetime = 0.22f;
            nm.startSpeed = 7.5f;
            nm.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            nm.startColor = new Color(1.0f, 0.56f, 0.10f, 0.92f);
            nm.maxParticles = 40;
            nm.simulationSpace = ParticleSystemSimulationSpace.World;
            var ne = _nitroVfx.emission;
            ne.rateOverTime = 45f;
            ne.enabled = false;
            var npr = nGo.GetComponent<ParticleSystemRenderer>();
            npr.renderMode = ParticleSystemRenderMode.Stretch;
            npr.lengthScale = 3.2f;
            npr.sharedMaterial = MakeTransparentParticleMat(ps, streakTex);

            // Takedown / Boss-Hit Spark Explosion Burst!
            var sGo = new GameObject("TakedownSparksVFX");
            sGo.transform.SetParent(transform, false);
            sGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            _sparkVfx = sGo.AddComponent<ParticleSystem>();
            _sparkVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = _sparkVfx.main;
            sm.playOnAwake = false;
            sm.loop = false;
            sm.duration = 0.45f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 12f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            sm.gravityModifier = 1.2f;
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.22f), new Color(1f, 0.32f, 0.08f));
            var se = _sparkVfx.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
            var ss = _sparkVfx.shape;
            ss.shapeType = ParticleSystemShapeType.Sphere;
            ss.radius = 0.5f;
            var spr = sGo.GetComponent<ParticleSystemRenderer>();
            spr.sharedMaterial = MakeTransparentParticleMat(ps, dotTex);
        }

        private static Material MakeTransparentParticleMat(Shader sh, Texture2D tex)
        {
            var mat = new Material(sh);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            return mat;
        }

        private void BuildOverheadNameTag(Color teamColor)
        {
            var tagGo = new GameObject("RivalNameTag");
            tagGo.transform.SetParent(transform, false);
            tagGo.transform.localPosition = new Vector3(0f, 3.05f, 0f);
            _nameTagRoot = tagGo.transform;

            _nameTagMesh = tagGo.AddComponent<TextMesh>();
            _nameTagMesh.text = rivalName;
            _nameTagMesh.fontSize = 44;
            _nameTagMesh.characterSize = 0.085f;
            _nameTagMesh.anchor = TextAnchor.MiddleCenter;
            _nameTagMesh.alignment = TextAlignment.Center;
            _nameTagMesh.fontStyle = FontStyle.Bold;
            _nameTagMesh.color = Color.Lerp(teamColor, Color.white, 0.45f);
            tagGo.SetActive(false);

            // Floating 3D Wanted Nemesis / Boss Diamond Beacon above head!
            _nemesisBeaconGo = new GameObject("NemesisTargetBeacon3D");
            _nemesisBeaconGo.transform.SetParent(transform, false);
            _nemesisBeaconGo.transform.localPosition = new Vector3(0f, 3.62f, 0f);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            var beaconMat = new Material(lit);
            beaconMat.SetColor("_BaseColor", new Color(1.0f, 0.22f, 0.16f));
            beaconMat.SetFloat("_Smoothness", 0.92f);
            beaconMat.EnableKeyword("_EMISSION");
            beaconMat.SetColor("_EmissionColor", new Color(1.0f, 0.24f, 0.14f) * 2.35f);

            var core = BikeRunMeshKit.CreateMeshObj("TargetDiamond", _nemesisBeaconGo.transform, BikeRunMeshKit.GetHexCrate(), beaconMat, castShadows: false);
            core.transform.localScale = new Vector3(0.46f, 0.62f, 0.46f);
            _nemesisCoreRend = core.GetComponent<MeshRenderer>();

            var ring = BikeRunMeshKit.CreateMeshObj("TargetHalo", _nemesisBeaconGo.transform, BikeRunMeshKit.GetThinTorusRim(), beaconMat, castShadows: false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * 0.56f;
            _nemesisBeaconGo.SetActive(false);
        }

        public void ResetToStart(float startDist)
        {
            _racing = false;
            _finished = false;
            _eliminated = false;
            _finalSprintActive = false;
            _bossOverdriveTriggered = false;
            nemesisBountyClaimed = false;
            bossHp = bossMaxHp;
            _aiNitroTimer = 0f;
            _aiNitroCooldown = UnityEngine.Random.Range(3.5f, 7.0f);
            _trapCooldown = UnityEngine.Random.Range(4.0f, 6.5f);
            _slamChargeTimer = 0f;
            _distanceAlongTrack = startDist;
            _lateralOffset = baseLaneOffset;
            _heightAboveRoad = 0f;
            _velY = 0f;
            _currentSpeed = 0f;
            _airPitch = 0f;
            _leanDeg = 0f;
            _inAir = false;
            _launchCooldown = 0f;
            _knockoutTimer = 0f;
            _bumpCooldown = 0f;
            _cryoSlowTimer = 0f;
            var rik = GetComponent<BikeRunRiderIK>();
            if (rik != null) rik.ForceRemountImmediate();
            ApplySplineTransform();
            if (_nitroVfx != null) { var em = _nitroVfx.emission; em.enabled = false; }
            if (_nameTagRoot != null) _nameTagRoot.gameObject.SetActive(false);
            if (_nemesisBeaconGo != null) _nemesisBeaconGo.SetActive(false);
        }

        public void StartRacing()
        {
            _racing = true;
            _finished = false;
        }

        public void StopRacing()
        {
            _racing = false;
            if (_nameTagRoot != null) _nameTagRoot.gameObject.SetActive(false);
            if (_nemesisBeaconGo != null) _nemesisBeaconGo.SetActive(false);
        }

        public void SetFinalSprint(bool active)
        {
            _finalSprintActive = active;
        }

        public void EliminateFromRace()
        {
            _eliminated = true;
            _racing = false;
            float preSpd = Mathf.Max(8f, _currentSpeed);
            _currentSpeed *= 0.20f;
            _knockoutTimer = 2.0f;
            _knockoutPushDir = (_lateralOffset >= 0f) ? -1f : 1f;
            TriggerRivalRiderEjection(_knockoutPushDir, preSpd, 1.85f);
            if (_sparkVfx != null) _sparkVfx.Play();
            if (_nitroVfx != null) { var em = _nitroVfx.emission; em.enabled = false; }
            if (_nameTagMesh != null)
            {
                _nameTagMesh.text = "ELIMINATED!";
                _nameTagMesh.color = new Color(1.0f, 0.25f, 0.20f);
            }
        }

        public bool CanBeTakedownBumped() => _racing && !_eliminated && _knockoutTimer <= 0f && _bumpCooldown <= 0f;

        /// <summary>
        /// Applies a Takedown impact. Returns true if this hit WRECKED the Chapter Boss (Boss HP hit 0)!
        /// </summary>
        public bool ApplyTakedown(float pushDirectionSign, int armorDamage = 1)
        {
            bool bossWrecked = false;
            float preSpd = Mathf.Max(9f, _currentSpeed);
            if (_sparkVfx != null) _sparkVfx.Play();

            _knockoutPushDir = pushDirectionSign >= 0f ? 1f : -1f;
            bool ejectRider = true;

            if (isBossRival && bossHp > 0)
            {
                bossHp = Mathf.Max(0, bossHp - Mathf.Max(1, armorDamage));
                if (bossHp == 0)
                {
                    bossWrecked = true;
                    _knockoutTimer = 3.2f; // Huge stun window when Boss Armor shatters!
                    _bumpCooldown = 4.2f;
                    _currentSpeed *= 0.22f;
                }
                else
                {
                    _knockoutTimer = 1.25f;
                    _bumpCooldown = 2.2f;
                    _currentSpeed *= 0.65f;
                    ejectRider = false; // Boss stays mounted until armor breaks!
                }
            }
            else
            {
                _knockoutTimer = 1.65f;
                _bumpCooldown = 2.6f;
                _currentSpeed *= 0.32f;
            }

            if (ejectRider)
                TriggerRivalRiderEjection(_knockoutPushDir, preSpd, Mathf.Min(1.9f, _knockoutTimer));

            _slamChargeTimer = 0f;
            return bossWrecked;
        }

        private void TriggerRivalRiderEjection(float pushDir, float preSpd, float dur)
        {
            var rik = GetComponent<BikeRunRiderIK>();
            if (rik == null) return;
            Vector3 launch = transform.forward * Mathf.Clamp(preSpd * 0.68f + 3.5f, 7.5f, 16.5f)
                           + transform.right * (pushDir * 4.2f)
                           + Vector3.up * 5.8f;
            rik.TriggerCrashEjection(launch, pushDir, dur);
        }

        public bool ApplyCryoSlow(float duration)
        {
            if (_eliminated || !_racing) return false;
            bool newlyFrozen = _cryoSlowTimer <= 0.1f;
            _cryoSlowTimer = Mathf.Max(_cryoSlowTimer, duration);
            _aiNitroTimer = 0f;
            _slamChargeTimer = 0f;
            _currentSpeed *= 0.62f;
            if (_sparkVfx != null) _sparkVfx.Play();
            return newlyFrozen;
        }

        public void ConfigureRole(string displayName, Color paintColor, float paceSpeed, bool isBoss, bool trueUnnerfed, VehicleBodyStyle bodyStyle = VehicleBodyStyle.CityBMX, RivalArchetype role = RivalArchetype.ApexAce)
        {
            rivalName = displayName;
            targetSpeed = paceSpeed;
            isBossRival = isBoss;
            usesTrueUnnerfedPace = trueUnnerfed;
            archetype = isBoss ? RivalArchetype.Boss : role;
            bossMaxHp = 3;
            bossHp = 3;

            if (_vehicleVisuals == null) _vehicleVisuals = GetComponent<BikeRunVehicleVisuals>();
            if (_vehicleVisuals == null) _vehicleVisuals = gameObject.AddComponent<BikeRunVehicleVisuals>();
            Color accent = isBoss ? new Color(1.0f, 0.84f, 0.15f) : Color.Lerp(paintColor, Color.white, 0.35f);
            _vehicleVisuals.ApplyVehicleStyle(bodyStyle, paintColor, accent);

            if (_nitroVfx != null)
            {
                var nm = _nitroVfx.main;
                nm.startColor = isBoss ? new Color(1.0f, 0.82f, 0.14f, 0.95f) : new Color(0.14f, 0.88f, 1.0f, 0.90f);
            }

            if (_nameTagMesh != null)
            {
                _nameTagMesh.color = isBoss ? new Color(1.0f, 0.86f, 0.22f) : Color.Lerp(paintColor, Color.white, 0.45f);
                _nameTagMesh.characterSize = isBoss ? 0.112f : 0.088f;
            }
            SetWantedNemesis(false);
        }

        public void SetWantedNemesis(bool wanted)
        {
            isWantedNemesis = wanted && !isBossRival;
            nemesisBountyClaimed = false;
            if (_nameTagMesh != null && isWantedNemesis)
            {
                _nameTagMesh.color = new Color(1.0f, 0.42f, 0.22f);
                _nameTagMesh.characterSize = 0.104f;
            }
            if (_nemesisCoreRend != null && _nemesisCoreRend.sharedMaterial != null)
            {
                Color c = isBossRival ? new Color(1.0f, 0.80f, 0.14f) : new Color(1.0f, 0.20f, 0.16f);
                _nemesisCoreRend.sharedMaterial.SetColor("_BaseColor", c);
                _nemesisCoreRend.sharedMaterial.SetColor("_EmissionColor", c * 2.35f);
            }
        }

        private void Update()
        {
            if (_track == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            if (_launchCooldown > 0f) _launchCooldown -= dt;
            if (_bumpCooldown > 0f) _bumpCooldown -= dt;
            if (_knockoutTimer > 0f) _knockoutTimer -= dt;
            if (_cryoSlowTimer > 0f) _cryoSlowTimer -= dt;
            if (_aiNitroTimer > 0f) _aiNitroTimer -= dt;
            if (_aiNitroCooldown > 0f) _aiNitroCooldown -= dt;
            if (_trapCooldown > 0f) _trapCooldown -= dt;
            if (_slamChargeTimer > 0f) _slamChargeTimer -= dt;

            if (!_racing)
            {
                if (_nitroVfx != null) { var em = _nitroVfx.emission; em.enabled = false; }
                if (_currentSpeed > 0.1f)
                {
                    _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, 12f * dt);
                    AdvanceAlongSpline(dt);
                }
                return;
            }

            UpdateArchetypeAbilities(dt);

            float playerMaxPotential = _playerBike != null ? BikeRunProgression.GetMaxSpeed() : targetSpeed;
            // Top Aces & Bosses scale up competitively if the player brings an over-upgraded bike, so you can NEVER build an AFK lead and coast to 1st!
            float competitiveBase = usesTrueUnnerfedPace
                ? Mathf.Max(targetSpeed, playerMaxPotential * (isBossRival ? 0.96f : 0.92f))
                : Mathf.Max(targetSpeed, playerMaxPotential * 0.86f);

            float desired = competitiveBase + Mathf.Sin(Time.time * 1.15f + _personalityOffset) * 1.15f;
            if (_aiNitroTimer > 0f)
                desired += isBossRival ? 4.8f : 4.0f;
            if (_finalSprintActive)
                desired += isBossRival ? 2.8f : 2.0f;

            float dynamicCeiling = competitiveBase + (isBossRival ? 8.2f : 6.8f);

            if (_playerBike != null)
            {
                float pSpd = _playerBike.currentSpeed;
                float aheadBy = _playerBike.DistanceAlongTrack - _distanceAlongTrack; // >0 means player is ahead of this rival!
                bool playerCoastingOrStopped = !_playerBike.IsActivelyDriving || pSpd < competitiveBase * 0.72f;

                if (playerCoastingOrStopped)
                {
                    // REAL RACING LOGIC: Never wait or slow down when the player lets go of the throttle!
                    // All rivals immediately push full race pace + overtake surge to punish coasting/AFK!
                    desired += isBossRival ? 3.2f : 2.2f;
                    if (aheadBy > 0f && _aiNitroTimer <= 0f && _aiNitroCooldown <= 2.5f)
                    {
                        _aiNitroTimer = 2.0f;
                        _aiNitroCooldown = 5.0f;
                    }
                }
                else if (usesTrueUnnerfedPace)
                {
                    // FAIR & FIERCE TOP-3 ACE / BOSS AI:
                    // - Never slows down below competitiveBase when player is behind (under-PR players feel real upgrade need!).
                    // - When player leads (> 6m), rival drafts & pushes hard so player must keep holding throttle & hitting lines to stay 1st!
                    if (aheadBy > 6f)
                    {
                        float slingshot = Mathf.Clamp((aheadBy - 6f) * 0.22f, 0f, 3.8f);
                        desired += slingshot;
                        if (aheadBy > 12f && _aiNitroTimer <= 0f && _aiNitroCooldown <= 1.8f)
                        {
                            _aiNitroTimer = 2.0f;
                            _aiNitroCooldown = 5.4f;
                        }
                    }
                }
                else
                {
                    // PACK FIGHTERS: Cluster near an actively racing player, without ever braking below true race pace if player slackens!
                    float targetDist = _playerBike.DistanceAlongTrack + packBiasMeters;
                    float diff = targetDist - _distanceAlongTrack;
                    if (diff > 5f)
                    {
                        desired = Mathf.Max(desired + diff * 0.24f, Mathf.Min(pSpd + 1.8f, competitiveBase + 4.2f));
                    }
                    else
                    {
                        desired += Mathf.Clamp(diff * rubberBandStrength, -1.2f, 2.6f);
                    }
                }
            }

            if (_knockoutTimer > 0f)
                desired *= 0.54f;
            if (_cryoSlowTimer > 0f)
                desired *= (isBossRival ? 0.68f : 0.52f);

            desired = Mathf.Clamp(desired, 8.5f, dynamicCeiling);
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, desired, 15.5f * dt);
            AdvanceAlongSpline(dt);
            UpdateOverheadNameTag();

            if (_nitroVfx != null)
            {
                var em = _nitroVfx.emission;
                em.enabled = _racing && (_aiNitroTimer > 0f || _finalSprintActive);
            }

            bool isEndlessElim = BikeRunGameManager.Instance != null
                && BikeRunGameManager.Instance.CurrentLevelData.Mode == RaceStageMode.Elimination;

            if (!isEndlessElim && !_finished && _distanceAlongTrack >= _track.FinishDistance)
            {
                _finished = true;
                _racing = false;
                if (_nitroVfx != null) { var em = _nitroVfx.emission; em.enabled = false; }
                if (_nameTagRoot != null) _nameTagRoot.gameObject.SetActive(false);
            }
        }

        private void UpdateArchetypeAbilities(float dt)
        {
            if (_playerBike == null || _knockoutTimer > 0f || _inAir) return;
            float distAhead = _distanceAlongTrack - _playerBike.DistanceAlongTrack;

            // 1. SPRINTER & APEX ACE: Frequent Visible Nitro Surges!
            if ((archetype == RivalArchetype.Sprinter || archetype == RivalArchetype.ApexAce) && _aiNitroCooldown <= 0f)
            {
                _aiNitroTimer = archetype == RivalArchetype.Sprinter ? 2.5f : 1.8f;
                _aiNitroCooldown = archetype == RivalArchetype.Sprinter ? 4.8f : 6.8f;
            }

            // 2. TRICKSTER: Drops a glowing Shock Mine right when player closes in to draft!
            if (archetype == RivalArchetype.Trickster && _trapCooldown <= 0f && distAhead > 5f && distAhead < 24f)
            {
                _trapCooldown = 6.5f;
                DropShockMineAt(_distanceAlongTrack - 2.0f, _lateralOffset, isBoss: false);
            }

            // 3. BRUISER & BOSS: Charges an aggressive Road-Rash Side-Slam when wheel-to-wheel or closing from behind!
            if ((archetype == RivalArchetype.Bruiser || archetype == RivalArchetype.Boss) && Mathf.Abs(distAhead) < 8.5f && _bumpCooldown <= 0f)
            {
                if (_slamChargeTimer <= 0f) _slamChargeTimer = 2.0f;
            }

            // 4. CHAPTER BOSS: Golden Overdrive at 50% track + Twin Shock Mine Barrages!
            if (archetype == RivalArchetype.Boss)
            {
                if (!_bossOverdriveTriggered && _distanceAlongTrack > _track.FinishDistance * 0.48f)
                {
                    _bossOverdriveTriggered = true;
                    _aiNitroTimer = 4.2f;
                    if (BikeRunGameManager.Instance != null)
                        BikeRunGameManager.Instance.NotifyBossTaunt(rivalName, BikeRunLocalization.Tr("BẬT TĂNG TỐC HOÀNG KIM!", "GOLDEN OVERDRIVE ENGAGED!"));
                }

                if (_trapCooldown <= 0f && distAhead > 7f && distAhead < 28f)
                {
                    _trapCooldown = 6.2f;
                    // Twin staggered Shock Mines!
                    float latA = Mathf.Clamp(_lateralOffset - 1.6f, -(_track.HalfTrackWidth - 2.2f), _track.HalfTrackWidth - 2.2f);
                    float latB = Mathf.Clamp(_lateralOffset + 2.0f, -(_track.HalfTrackWidth - 2.2f), _track.HalfTrackWidth - 2.2f);
                    DropShockMineAt(_distanceAlongTrack - 2.0f, latA, isBoss: true);
                    DropShockMineAt(_distanceAlongTrack - 4.5f, latB, isBoss: true);
                    if (BikeRunGameManager.Instance != null)
                        BikeRunGameManager.Instance.NotifyBossTaunt(rivalName, BikeRunLocalization.Tr("NẾM THỬ MÌN ĐIỆN CỦA TA!", "EAT MY SHOCK MINES!"));
                }
            }
        }

        private void DropShockMineAt(float dist, float lat, bool isBoss)
        {
            if (_track == null) return;
            TrackSample s = _track.SampleTrack(Mathf.Max(5f, dist));
            Vector3 pos = s.Position + s.Right * lat;
            Quaternion rot = Quaternion.LookRotation(s.Forward, s.Up);
            BikeRunBossMine.SpawnAt(pos, rot, dist, lat, rivalName, isBoss);
        }

        private void AdvanceAlongSpline(float dt)
        {
            _distanceAlongTrack += _currentSpeed * dt;
            TrackSample s = _track.SampleTrack(_distanceAlongTrack);

            float maxLat = _track.HalfTrackWidth - 1.7f;
            float prevLat = _lateralOffset;

            if (_knockoutTimer > 0f)
            {
                // Rival bike lays down & skids sideways across the asphalt while rider tumbles through the air!
                _lateralOffset = Mathf.Clamp(_lateralOffset + _knockoutPushDir * 5.2f * dt, -maxLat, maxLat);
                float remountT = Mathf.Clamp01((0.30f - _knockoutTimer) / 0.30f);
                bool fullWreck = !isBossRival || bossHp == 0;
                float downTarget = fullWreck
                    ? Mathf.Lerp(-_knockoutPushDir * 74f, 0f, remountT * remountT)
                    : (Mathf.Sin(Time.time * 22f) * 28f + _knockoutPushDir * 16f);
                _leanDeg = Mathf.Lerp(_leanDeg, downTarget, dt * 12f);
            }
            else
            {
                float apexTarget = Mathf.Clamp(baseLaneOffset + Mathf.Sin(_distanceAlongTrack * 0.028f + _personalityOffset) * 3.0f, -maxLat, maxLat);

                if (_playerBike != null)
                {
                    float distAhead = _distanceAlongTrack - _playerBike.DistanceAlongTrack;
                    // BRUISER & BOSS actively hunt the player's lane when charging a slam!
                    if (_slamChargeTimer > 0f && (archetype == RivalArchetype.Bruiser || archetype == RivalArchetype.Boss))
                    {
                        apexTarget = Mathf.Clamp(_playerBike.LateralOffset, -maxLat, maxLat);
                    }
                    // DEFENSIVE RACING LINE BLOCKING: Rivals 3..15m ahead subtly defend against easy passes!
                    else if (distAhead > 3f && distAhead < 15f && (archetype == RivalArchetype.ApexAce || archetype == RivalArchetype.Boss || archetype == RivalArchetype.Sprinter))
                    {
                        float blockBlend = archetype == RivalArchetype.Boss ? 0.65f : 0.45f;
                        apexTarget = Mathf.Clamp(Mathf.Lerp(apexTarget, _playerBike.LateralOffset, blockBlend), -maxLat, maxLat);
                    }
                    else if (archetype == RivalArchetype.ApexAce || archetype == RivalArchetype.Boss)
                    {
                        apexTarget = Mathf.Clamp(s.Curvature * 145f + baseLaneOffset * 0.35f, -maxLat, maxLat);
                    }
                }

                float steerLerp = (_slamChargeTimer > 0f) ? 4.2f : 2.8f;
                _lateralOffset = Mathf.Lerp(_lateralOffset, apexTarget, dt * steerLerp);
                float latVel = (_lateralOffset - prevLat) / Mathf.Max(0.001f, dt);
                float desiredLean = Mathf.Clamp(-latVel * 2.0f - s.Curvature * _currentSpeed * 18f, -26f, 26f);
                _leanDeg = Mathf.Lerp(_leanDeg, _inAir ? 0f : desiredLean, dt * 7f);
            }

            if (!_inAir)
            {
                _heightAboveRoad = 0f;
                _airPitch = Mathf.LerpAngle(_airPitch, 0f, dt * 10f);

                if (_launchCooldown <= 0f && s.IsRampLip && _currentSpeed > 9.5f)
                {
                    _launchCooldown = 0.85f;
                    _inAir = true;
                    _velY = UnityEngine.Random.Range(6.8f, 9.8f);
                }
            }
            else
            {
                _velY -= 21f * dt;
                _heightAboveRoad += _velY * dt;
                float targetAirPitch = _velY > 0f ? -8f : 5f;
                _airPitch = Mathf.LerpAngle(_airPitch, targetAirPitch, dt * 6f);

                if (_heightAboveRoad <= 0f)
                {
                    _heightAboveRoad = 0f;
                    _velY = 0f;
                    _inAir = false;
                    _airPitch = 0f;
                }
            }

            ApplySplineTransform();

            float wheelDeg = (_currentSpeed / 0.695f) * Mathf.Rad2Deg * dt;
            if (_frontWheel != null) _frontWheel.Rotate(Vector3.right, wheelDeg, Space.Self);
            if (_rearWheel != null) _rearWheel.Rotate(Vector3.right, wheelDeg, Space.Self);
            if (_pedalier != null && !_inAir) _pedalier.Rotate(Vector3.left, wheelDeg * 0.65f, Space.Self);
        }

        private void UpdateOverheadNameTag()
        {
            if (_nameTagRoot == null || _nameTagMesh == null || _playerBike == null || Camera.main == null)
                return;

            float delta = _distanceAlongTrack - _playerBike.DistanceAlongTrack;
            bool visible = delta > -4f && delta < (isWantedNemesis || isBossRival ? 78f : 52f);
            if (_nameTagRoot.gameObject.activeSelf != visible)
                _nameTagRoot.gameObject.SetActive(visible);

            bool showBeacon = visible && !_eliminated && ((isWantedNemesis && !nemesisBountyClaimed) || (isBossRival && bossHp > 0));
            if (_nemesisBeaconGo != null)
            {
                if (_nemesisBeaconGo.activeSelf != showBeacon)
                    _nemesisBeaconGo.SetActive(showBeacon);
                if (showBeacon)
                {
                    _nemesisBeaconGo.transform.localPosition = new Vector3(0f, 3.62f + Mathf.Sin(Time.time * 5.2f) * 0.18f, 0f);
                    _nemesisBeaconGo.transform.Rotate(Vector3.up, 185f * Time.deltaTime, Space.Self);
                }
            }

            if (!visible) return;

            bool vi = BikeRunLocalization.IsVietnamese;
            int meters = Mathf.RoundToInt(Mathf.Abs(delta));
            string distStr = delta >= 1f ? $"{meters}m" : (vi ? "SÁT BÊN" : "SIDE-BY-SIDE");
            string rolePrefix = archetype == RivalArchetype.Boss ? (vi ? $"TRÙM {rivalName}" : $"BOSS {rivalName}")
                : ((isWantedNemesis && !nemesisBountyClaimed) ? (vi ? $"TRUY NÃ! {rivalName}" : $"WANTED! {rivalName}")
                : (archetype == RivalArchetype.Bruiser ? (vi ? $"[HÚC] {rivalName}" : $"[RAM] {rivalName}")
                : (archetype == RivalArchetype.Sprinter ? (vi ? $"[TỐC] {rivalName}" : $"[FAST] {rivalName}")
                : (archetype == RivalArchetype.Trickster ? (vi ? $"[MÌN] {rivalName}" : $"[TRAP] {rivalName}") : rivalName))));

            if (_knockoutTimer > 0f)
                _nameTagMesh.text = isBossRival && bossHp == 0 ? (vi ? "VỠ GIÁP!!" : "ARMOR BROKEN!!") : (vi ? "NGÃ XE!" : "WRECKED!");
            else if (_cryoSlowTimer > 0f)
                _nameTagMesh.text = vi ? $"ĐÓNG BĂNG! {rivalName}" : $"FROZEN! {rivalName}";
            else if (_slamChargeTimer > 0f)
                _nameTagMesh.text = vi ? $"! SẮP HÚC ! {rivalName}" : $"! RAMMING ! {rivalName}";
            else if (_aiNitroTimer > 0f)
                _nameTagMesh.text = $"NITRO! {rolePrefix} • {distStr}";
            else
                _nameTagMesh.text = $"{rolePrefix} • {distStr}";

            _nameTagRoot.rotation = Quaternion.LookRotation(_nameTagRoot.position - Camera.main.transform.position, Vector3.up);
        }

        private void ApplySplineTransform()
        {
            if (_track == null) return;
            TrackSample s = _track.SampleTrack(_distanceAlongTrack);
            float crashDrop = (_knockoutTimer > 0f || _eliminated) ? (Mathf.Clamp01(Mathf.Abs(_leanDeg) / 74f) * 0.42f) : 0f;
            transform.position = s.Position + s.Right * _lateralOffset + s.Up * (0.72f + _heightAboveRoad - crashDrop);
            Quaternion baseRot = Quaternion.LookRotation(s.Forward, s.Up);
            transform.rotation = baseRot * Quaternion.Euler(_airPitch, 0f, _leanDeg);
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
    }
}
