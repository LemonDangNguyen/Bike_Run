using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    public enum CombatProjectileKind
    {
        CrashHammer = 0,  // Spinning 3D Heavy Hammer/Wrench: knocks target off-line with heavy crash!
        CryoSlowBomb = 1  // Arcing 3D Spiked Cryo Grenade: explodes into an icy AoE slow zone!
    }

    /// <summary>
    /// Two-Way 3D Throwable Combat Projectile & Lingering Cryo Frost Zone:
    /// - Thrown by the Player to knock down or freeze/slow AI Rivals ahead.
    /// - Thrown by AI Rivals (with fair ground warning bullseye reticle) so the player can swerve-dodge
    ///   for a +Nitro bonus, block with Shield/Nitro/EMP, or suffer a knockdown / slow hit!
    /// </summary>
    public class BikeRunCombatProjectile : MonoBehaviour
    {
        public static readonly List<BikeRunCombatProjectile> ActiveProjectiles = new List<BikeRunCombatProjectile>();

        public CombatProjectileKind kind;
        public bool fromPlayer;
        public string senderName = "RIVAL";
        public int arsenalLevel = 1;
        public int bossArmorDamage = 1;

        private BikeRunTrackGenerator _track;
        private BikeRunRivalAI _lockedRival;
        private Vector3 _startPos;
        private float _targetDist;
        private float _targetLane;
        private float _flightDuration = 0.55f;
        private float _flightElapsed;
        private float _arcHeight = 2.4f;
        private float _blastRadius = 4.6f;

        private bool _detonatedIntoZone;
        private float _zoneTimer;
        private bool _playerResolvedInZone;

        private Transform _spinVisual;
        private Transform _warningReticle;
        private static Shader _litShader;
        private static Shader _metal3DShader;

        public bool IsHostileToPlayer => !fromPlayer;
        public float TargetDistance => _targetDist;
        public float TargetLane => _targetLane;

        private void OnEnable()
        {
            if (!ActiveProjectiles.Contains(this))
                ActiveProjectiles.Add(this);
        }

        private void OnDestroy()
        {
            ActiveProjectiles.Remove(this);
            if (_warningReticle != null)
                Destroy(_warningReticle.gameObject);
        }

        public static void ClearAllProjectiles()
        {
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                if (ActiveProjectiles[i] != null)
                    Destroy(ActiveProjectiles[i].gameObject);
            }
            ActiveProjectiles.Clear();
        }

        public static BikeRunCombatProjectile SpawnPlayerThrow(
            CombatProjectileKind projKind,
            BikeRunTrackGenerator track,
            Vector3 throwOrigin,
            BikeRunRivalAI targetRival,
            float fallbackDist,
            float fallbackLane,
            int level,
            int bossArmorDmg)
        {
            var go = new GameObject($"PlayerProjectile_{projKind}");
            var p = go.AddComponent<BikeRunCombatProjectile>();
            p.kind = projKind;
            p.fromPlayer = true;
            p.senderName = "PLAYER";
            p.arsenalLevel = Mathf.Clamp(level, 1, 5);
            p.bossArmorDamage = Mathf.Max(1, bossArmorDmg);
            p._track = track;
            p._lockedRival = targetRival;
            p._startPos = throwOrigin + Vector3.up * 1.15f;
            p._targetDist = targetRival != null ? targetRival.DistanceAlongTrack + 3.5f : fallbackDist;
            p._targetLane = targetRival != null ? targetRival.LateralOffset : fallbackLane;
            p._flightDuration = projKind == CombatProjectileKind.CrashHammer ? 0.36f : 0.46f;
            p._arcHeight = projKind == CombatProjectileKind.CrashHammer ? 1.9f : 3.4f;
            p._blastRadius = 4.8f + (p.arsenalLevel - 1) * 0.65f;
            p.transform.position = p._startPos;
            p.BuildProjectileVisuals();
            return p;
        }

        public static BikeRunCombatProjectile SpawnRivalThrowAtPlayer(
            CombatProjectileKind projKind,
            BikeRunTrackGenerator track,
            Vector3 rivalOrigin,
            string rivalName,
            float interceptDist,
            float interceptLane)
        {
            var go = new GameObject($"RivalProjectile_{projKind}_{rivalName}");
            var p = go.AddComponent<BikeRunCombatProjectile>();
            p.kind = projKind;
            p.fromPlayer = false;
            p.senderName = rivalName;
            p.arsenalLevel = 1;
            p._track = track;
            p._startPos = rivalOrigin + Vector3.up * 1.25f;
            p._targetDist = interceptDist;
            p._targetLane = interceptLane;
            p._flightDuration = projKind == CombatProjectileKind.CrashHammer ? 0.88f : 0.96f;
            p._arcHeight = projKind == CombatProjectileKind.CrashHammer ? 2.4f : 3.8f;
            p._blastRadius = 2.45f;
            p.transform.position = p._startPos;
            p.BuildProjectileVisuals();
            p.BuildGroundWarningReticle();
            return p;
        }

        private void BuildProjectileVisuals()
        {
            var spinGo = new GameObject("SpinningWarhead");
            spinGo.transform.SetParent(transform, false);
            _spinVisual = spinGo.transform;

            if (kind == CombatProjectileKind.CrashHammer)
            {
                if (_track != null && _track.prefabPbrSledgehammer != null)
                {
                    // Real 1K Photoscanned PBR Forged-Steel & Hickory Wood Sledgehammer spinning through the air!
                    GameObject inst = _track.SpawnCenteredChildModel(_track.prefabPbrSledgehammer, spinGo.transform, 1.38f, centerPivot: true);
                    if (inst != null)
                    {
                        var halo = BikeRunMeshKit.CreateMeshObj("WarheadRing", spinGo.transform, BikeRunMeshKit.GetThinTorusRim(),
                            MakeGlowMat(fromPlayer ? new Color(1.0f, 0.52f, 0.14f) : new Color(1.0f, 0.16f, 0.18f), 1.4f), castShadows: false);
                        halo.transform.localScale = Vector3.one * 0.56f;
                    }
                }
                else
                {
                    Material steelMat = MakeMetal3DMat(new Color(0.28f, 0.31f, 0.36f), new Color(0.10f, 0.11f, 0.14f), 0.96f, 0.86f, new Color(1.0f, 0.45f, 0.15f), 0.30f);
                    Material brassMat = MakeMetal3DMat(new Color(0.95f, 0.72f, 0.20f), new Color(0.38f, 0.20f, 0.04f), 0.96f, 0.88f, new Color(1.0f, 0.88f, 0.45f), 0.20f);

                    var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    shaft.transform.SetParent(spinGo.transform, false);
                    shaft.transform.localScale = new Vector3(0.14f, 0.58f, 0.14f);
                    shaft.GetComponent<MeshRenderer>().sharedMaterial = brassMat;
                    Destroy(shaft.GetComponent<Collider>());

                    var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    head.transform.SetParent(spinGo.transform, false);
                    head.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                    head.transform.localScale = new Vector3(0.88f, 0.38f, 0.40f);
                    head.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
                    Destroy(head.GetComponent<Collider>());
                }
            }
            else
            {
                // Real 20-Facet Gunmetal Naval Mine Casing + 12 Split-Normal 3D Crystalline Ice Spikes!
                BikeRunMeshKit.GetSpikedCryoMineMeshes(out Mesh shellMesh, out Mesh spikesMesh);
                Material gunmetal = MakeMetal3DMat(
                    new Color(0.22f, 0.28f, 0.36f),
                    new Color(0.08f, 0.10f, 0.15f),
                    0.95f, 0.84f,
                    new Color(0.25f, 0.88f, 1.00f), 0.25f);
                Color iceCol = fromPlayer ? new Color(0.46f, 0.92f, 1.00f) : new Color(0.34f, 0.74f, 1.00f);
                Material crystalIce = MakeMetal3DMat(
                    iceCol,
                    new Color(0.06f, 0.26f, 0.48f),
                    0.38f, 0.96f,
                    new Color(0.75f, 0.98f, 1.00f), 0.48f);

                var shellGo = BikeRunMeshKit.CreateMeshObj("CryoSteelCasing", spinGo.transform, shellMesh, gunmetal, castShadows: true);
                shellGo.transform.localScale = Vector3.one * 0.95f;
                var spikeGo = BikeRunMeshKit.CreateMeshObj("CryoIceSpikes", spinGo.transform, spikesMesh, crystalIce, castShadows: true);
                spikeGo.transform.localScale = Vector3.one * 0.95f;
            }

            // Crisp glowing 3D flight trail so projectile arc is super visible!
            var tr = gameObject.AddComponent<TrailRenderer>();
            tr.time = 0.24f;
            tr.startWidth = 0.36f;
            tr.endWidth = 0.04f;
            tr.minVertexDistance = 0.15f;
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            tr.material = new Material(sh);
            Color tc = kind == CombatProjectileKind.CrashHammer
                ? new Color(1.0f, 0.44f, 0.14f, 0.90f)
                : new Color(0.18f, 0.94f, 1.00f, 0.90f);
            tr.startColor = tc;
            tr.endColor = new Color(tc.r, tc.g, tc.b, 0f);
        }

        private void BuildGroundWarningReticle()
        {
            if (_track == null) return;
            TrackSample s = _track.SampleTrack(Mathf.Max(4f, _targetDist));
            var ret = new GameObject("IncomingThrowWarning");
            ret.transform.position = s.Position + s.Right * _targetLane + s.Up * 0.10f;
            ret.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            Color warnCol = kind == CombatProjectileKind.CrashHammer
                ? new Color(1.0f, 0.18f, 0.14f)
                : new Color(0.16f, 0.88f, 1.00f);

            var outer = BikeRunMeshKit.CreateMeshObj("WarnOuter", ret.transform, BikeRunMeshKit.GetThinTorusRim(), MakeGlowMat(warnCol, 2.8f), castShadows: false);
            outer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            outer.transform.localScale = Vector3.one * 1.45f;

            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.transform.SetParent(ret.transform, false);
            inner.transform.localScale = new Vector3(2.2f, 0.03f, 2.2f);
            inner.GetComponent<MeshRenderer>().sharedMaterial = MakeGlowMat(warnCol * 0.7f, 1.8f);
            Destroy(inner.GetComponent<Collider>());

            _warningReticle = ret.transform;
        }

        private void Update()
        {
            var gm = BikeRunGameManager.Instance;
            if (gm == null || gm.State != BikeRunState.Racing || _track == null)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;

            // Phase 2: Lingering Cryo Frost Zone on road after Cryo Bomb detonation!
            if (_detonatedIntoZone)
            {
                _zoneTimer -= dt;
                if (_zoneTimer <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }
                TickLingeringCryoZone(gm);
                return;
            }

            // Phase 1: Parabolic 3D Air Flight!
            _flightElapsed += dt;
            float t = Mathf.Clamp01(_flightElapsed / Mathf.Max(0.1f, _flightDuration));

            if (fromPlayer && _lockedRival != null && !_lockedRival.IsEliminated)
            {
                _targetDist = _lockedRival.DistanceAlongTrack;
                _targetLane = _lockedRival.LateralOffset;
            }
            else if (!fromPlayer && gm.PlayerBike != null && t < 0.48f)
            {
                // Rival lead-aims ahead of the moving player during the first half of the throw,
                // then locks the ground reticle for the final ~0.46s so player can cleanly swerve out!
                float leadMeters = Mathf.Max(8f, gm.PlayerBike.currentSpeed * (1f - t) * _flightDuration);
                _targetDist = gm.PlayerBike.DistanceAlongTrack + leadMeters;
            }

            TrackSample destSample = _track.SampleTrack(Mathf.Max(2f, _targetDist));
            Vector3 destWorld = destSample.Position + destSample.Right * _targetLane + destSample.Up * 0.45f;
            if (fromPlayer && _lockedRival != null)
                destWorld = _lockedRival.transform.position + Vector3.up * 0.75f;

            Vector3 flatPos = Vector3.Lerp(_startPos, destWorld, t);
            float parabola = Mathf.Sin(t * Mathf.PI) * _arcHeight;
            transform.position = flatPos + Vector3.up * parabola;

            if (_spinVisual != null)
                _spinVisual.Rotate(new Vector3(780f, 340f, 0f) * dt, Space.Self);

            if (_warningReticle != null)
            {
                _warningReticle.position = destSample.Position + destSample.Right * _targetLane + destSample.Up * 0.10f;
                _warningReticle.rotation = Quaternion.LookRotation(destSample.Forward, destSample.Up);
                float pulse = 1.15f + Mathf.Sin(Time.time * 22f) * 0.22f;
                _warningReticle.localScale = new Vector3(pulse, 1f, pulse);
            }

            if (t >= 1f)
            {
                ResolveImpact(gm, destWorld);
            }
        }

        private void ResolveImpact(BikeRunGameManager gm, Vector3 impactWorld)
        {
            if (_warningReticle != null)
            {
                Destroy(_warningReticle.gameObject);
                _warningReticle = null;
            }

            if (fromPlayer)
            {
                gm.ResolvePlayerProjectileImpact(this, impactWorld, _lockedRival, _targetDist, _targetLane, _blastRadius);
                if (kind == CombatProjectileKind.CryoSlowBomb)
                {
                    EnterLingeringFrostZone(impactWorld, _blastRadius * 0.75f, 3.2f);
                    return;
                }
                Destroy(gameObject);
            }
            else
            {
                if (kind == CombatProjectileKind.CryoSlowBomb)
                {
                    if (BikeRunVfxManager.Instance != null)
                        BikeRunVfxManager.Instance.SpawnRingOrGateBurst(impactWorld, Quaternion.Euler(90f, 0f, 0f), new Color(0.16f, 0.94f, 1.00f));
                    EnterLingeringFrostZone(impactWorld, _blastRadius, 3.0f);
                    TickLingeringCryoZone(gm);
                    return;
                }

                // Crash Hammer immediate impact check against Player!
                gm.ResolveRivalHammerImpactOnPlayer(senderName, impactWorld, _targetDist, _targetLane);
                Destroy(gameObject);
            }
        }

        private void EnterLingeringFrostZone(Vector3 worldPos, float radius, float duration)
        {
            _detonatedIntoZone = true;
            _zoneTimer = duration;
            if (_spinVisual != null) _spinVisual.gameObject.SetActive(false);

            TrackSample s = _track.SampleTrack(Mathf.Max(2f, _targetDist));
            transform.position = s.Position + s.Right * _targetLane + s.Up * 0.08f;
            transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            // 3D Sculpted Frost Mound + Protruding 3D Ice Crystal Clusters around the freeze perimeter!
            Material frostGround = (_track != null && _track.matSnowGround != null)
                ? _track.matSnowGround
                : MakeMetal3DMat(new Color(0.68f, 0.90f, 1.00f), new Color(0.18f, 0.42f, 0.65f), 0.20f, 0.88f, new Color(0.45f, 0.95f, 1.00f), 0.35f);
            var mound = BikeRunMeshKit.CreateMeshObj("CryoFrostMound3D", transform, BikeRunMeshKit.GetOrganicHazardMoundMesh(), frostGround, castShadows: false);
            mound.transform.localScale = new Vector3(radius * 0.62f, 0.65f, radius * 0.38f);

            Material iceSpikeMat = MakeMetal3DMat(
                new Color(0.46f, 0.92f, 1.00f),
                new Color(0.08f, 0.30f, 0.54f),
                0.35f, 0.96f,
                new Color(0.75f, 0.98f, 1.00f), 0.45f);
            Mesh crystalMesh = BikeRunMeshKit.GetHexCrate();
            for (int i = 0; i < 6; i++)
            {
                float ang = (i / 6f) * Mathf.PI * 2f;
                var shard = BikeRunMeshKit.CreateMeshObj($"IceShard_{i}", transform, crystalMesh, iceSpikeMat, castShadows: true);
                shard.transform.localPosition = new Vector3(Mathf.Cos(ang) * (radius * 0.58f), 0.24f, Mathf.Sin(ang) * (radius * 0.58f));
                shard.transform.localRotation = Quaternion.Euler(22f * Mathf.Sin(i * 2.1f), i * 60f, -24f * Mathf.Cos(i * 1.7f));
                shard.transform.localScale = new Vector3(0.42f, 0.82f, 0.42f);
            }

            var rim = BikeRunMeshKit.CreateMeshObj("CryoPerimeterRim", transform, BikeRunMeshKit.GetThinTorusRim(),
                MakeGlowMat(new Color(0.20f, 0.90f, 1.00f), 1.35f), castShadows: false);
            rim.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rim.transform.localScale = Vector3.one * (radius * 0.72f);
        }

        private void TickLingeringCryoZone(BikeRunGameManager gm)
        {
            if (fromPlayer)
            {
                gm.ApplyLingeringPlayerFrostToRivals(_targetDist, _targetLane, _blastRadius * 0.85f, arsenalLevel);
            }
            else if (!_playerResolvedInZone && gm.PlayerBike != null)
            {
                var bike = gm.PlayerBike;
                float dz = Mathf.Abs(bike.DistanceAlongTrack - _targetDist);
                float dl = Mathf.Abs(bike.LateralOffset - _targetLane);
                if (dz < 2.4f && dl < _blastRadius && bike.HeightAboveRoad < 1.3f)
                {
                    _playerResolvedInZone = true;
                    gm.ResolveRivalCryoHitOnPlayer(senderName, transform.position);
                }
                else if (bike.DistanceAlongTrack > _targetDist + 2.6f && dl < _blastRadius + 2.4f)
                {
                    _playerResolvedInZone = true;
                    bike.TriggerNearMiss();
                }
            }
        }

        private Material MakeMetal3DMat(Color baseCol, Color shadowCol, float metallic, float smoothness, Color rimCol, float rimStrength)
        {
            if (_metal3DShader == null && _track != null && _track.matPbrMetallicTemplate != null)
                _metal3DShader = _track.matPbrMetallicTemplate.shader;
            if (_metal3DShader == null) _metal3DShader = Shader.Find("BikeRun/PbrMetallic3D");
            if (_metal3DShader == null) _metal3DShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_metal3DShader == null) _metal3DShader = Shader.Find("Standard");
            var m = new Material(_metal3DShader);
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_ShadowTint", shadowCol);
            m.SetColor("_SpecTint", Color.Lerp(baseCol, Color.white, 0.65f));
            m.SetColor("_RimColor", rimCol);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_EnvReflect", 1.35f);
            m.SetFloat("_BrushStrength", 0.12f);
            m.SetFloat("_RimStrength", rimStrength);
            m.SetFloat("_EmissionBoost", 0f);
            return m;
        }

        private static Material MakeGlowMat(Color col, float intensity)
        {
            if (_litShader == null) _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Standard");
            var m = new Material(_litShader);
            m.SetColor("_BaseColor", col);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * intensity);
            return m;
        }
    }
}
