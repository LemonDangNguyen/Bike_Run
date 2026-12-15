using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Modern Mobile Arcade Additive-HDR VFX Suite (Asphalt / Mario Kart / Subway Surfers style):
    /// - Pooled zero-GC HDR Star-Spark Bursts + Expanding 3D Shockwave Rings on Coins, Sky Rings,
    ///   Turbo Gates, Crate/Barrier Smashes, Powerups, Takedowns, and Nitro Sonic-Boom launches!
    /// - Uses Additive Blending (SrcAlpha + One) with HDR colors (> 1.5) so URP Bloom glows vividly!
    /// </summary>
    public class BikeRunVfxManager : MonoBehaviour
    {
        public static BikeRunVfxManager Instance { get; private set; }

        private struct ShockwaveRing
        {
            public Transform Root;
            public MeshRenderer Renderer;
            public float Timer;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public Color BaseColor;
        }

        private ParticleSystem _starSparkEmitter;
        private ParticleSystem _streakBurstEmitter;
        private Material _additiveStarMat;
        private Material _additiveStreakMat;
        private Material _additiveRingMat;
        private MaterialPropertyBlock _mpb;

        private readonly List<ShockwaveRing> _rings = new List<ShockwaveRing>(16);

        private void Awake()
        {
            Instance = this;
            _mpb = new MaterialPropertyBlock();
            InitializeMaterialsAndEmitters();
        }

        public static BikeRunVfxManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("BikeRun_VfxManager");
            return go.AddComponent<BikeRunVfxManager>();
        }

        private void InitializeMaterialsAndEmitters()
        {
            Shader ps = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (ps == null) ps = Shader.Find("Sprites/Default");

            Texture2D starTex = CreateFourPointStarTexture(128);
            Texture2D streakTex = BikeRunBikeController.CreateWindStreakTexture(128, 32);

            _additiveStarMat = CreateAdditiveParticleMaterial(ps, starTex);
            _additiveStreakMat = CreateAdditiveParticleMaterial(ps, streakTex);

            Shader lit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null) lit = ps;
            _additiveRingMat = CreateAdditiveParticleMaterial(lit, null);

            // 1. Global Pooled HDR 4-Point Star Sparkle Emitter
            var starGo = new GameObject("PooledStarSparks");
            starGo.transform.SetParent(transform, false);
            _starSparkEmitter = starGo.AddComponent<ParticleSystem>();
            var sm = _starSparkEmitter.main;
            sm.playOnAwake = false;
            sm.loop = false;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 600;
            sm.gravityModifier = 0.55f;
            var se = _starSparkEmitter.emission;
            se.enabled = false;
            var colLife = _starSparkEmitter.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;
            var szLife = _starSparkEmitter.sizeOverLifetime;
            szLife.enabled = true;
            szLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.05f));
            var spr = starGo.GetComponent<ParticleSystemRenderer>();
            spr.sharedMaterial = _additiveStarMat;

            // 2. Global Pooled High-Velocity HDR Streak Explosion Emitter
            var stGo = new GameObject("PooledStreakSparks");
            stGo.transform.SetParent(transform, false);
            _streakBurstEmitter = stGo.AddComponent<ParticleSystem>();
            var stm = _streakBurstEmitter.main;
            stm.playOnAwake = false;
            stm.loop = false;
            stm.simulationSpace = ParticleSystemSimulationSpace.World;
            stm.maxParticles = 500;
            stm.gravityModifier = 0.35f;
            var ste = _streakBurstEmitter.emission;
            ste.enabled = false;
            var stCol = _streakBurstEmitter.colorOverLifetime;
            stCol.enabled = true;
            stCol.color = grad;
            var stPr = stGo.GetComponent<ParticleSystemRenderer>();
            stPr.renderMode = ParticleSystemRenderMode.Stretch;
            stPr.velocityScale = 0.06f;
            stPr.lengthScale = 2.4f;
            stPr.sharedMaterial = _additiveStreakMat;

            // 3. Pre-warm pool of 14 Expanding 3D Shockwave Torus Rings
            Mesh ringMesh = BikeRunMeshKit.GetThinTorusRim();
            for (int i = 0; i < 14; i++)
            {
                var rGo = BikeRunMeshKit.CreateMeshObj($"ShockwaveRing_{i}", transform, ringMesh, _additiveRingMat, castShadows: false);
                rGo.SetActive(false);
                _rings.Add(new ShockwaveRing
                {
                    Root = rGo.transform,
                    Renderer = rGo.GetComponent<MeshRenderer>(),
                    Timer = 0f
                });
            }
        }

        public void SpawnCoinBurst(Vector3 pos)
        {
            EmitStars(pos, new Color(1.0f, 0.85f, 0.18f) * 2.0f, count: 12, minSpd: 3.5f, maxSpd: 8.5f, minSz: 0.24f, maxSz: 0.45f, life: 0.40f);
            SpawnShockwave(pos, Quaternion.identity, new Color(1.0f, 0.86f, 0.20f) * 2.1f, 0.35f, 1.70f, 0.28f);
        }

        public void SpawnRingOrGateBurst(Vector3 pos, Quaternion rot, Color baseCol)
        {
            Color hdr = baseCol * 2.2f;
            EmitStars(pos, hdr, count: 22, minSpd: 6f, maxSpd: 15f, minSz: 0.32f, maxSz: 0.68f, life: 0.55f);
            EmitStreaks(pos, hdr, count: 20, minSpd: 9f, maxSpd: 21f, sz: 0.20f, life: 0.44f);
            SpawnShockwave(pos, rot, hdr, 1.4f, 5.0f, 0.40f);
        }

        public void SpawnSmashOrTakedownExplosion(Vector3 pos, Color baseCol)
        {
            Color hdr = baseCol * 2.3f;
            EmitStars(pos + Vector3.up * 0.4f, hdr, count: 24, minSpd: 6f, maxSpd: 16f, minSz: 0.35f, maxSz: 0.72f, life: 0.58f);
            EmitStreaks(pos + Vector3.up * 0.4f, new Color(1.0f, 0.90f, 0.42f) * 2.3f, count: 24, minSpd: 11f, maxSpd: 24f, sz: 0.22f, life: 0.46f);
            SpawnShockwave(pos + Vector3.up * 0.3f, Quaternion.Euler(90f, 0f, 0f), hdr, 0.6f, 4.6f, 0.36f);
        }

        public void SpawnNitroSonicBoom(Vector3 pos, Vector3 forward, Color baseCol)
        {
            Color hdr = baseCol * 2.3f;
            Quaternion rot = forward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(forward, Vector3.up) : Quaternion.identity;
            SpawnShockwave(pos, rot, hdr, 0.55f, 3.8f, 0.35f);
            EmitStreaks(pos, hdr, count: 22, minSpd: 8f, maxSpd: 17f, sz: 0.19f, life: 0.36f);
        }

        public void SpawnEmpDomeBlast(Vector3 center)
        {
            Color cyanHdr = new Color(0.14f, 0.94f, 1.00f) * 2.5f;
            Color magHdr = new Color(0.88f, 0.24f, 1.00f) * 2.4f;
            SpawnShockwave(center + Vector3.up * 0.35f, Quaternion.Euler(90f, 0f, 0f), cyanHdr, 1.2f, 14.5f, 0.48f);
            SpawnShockwave(center + Vector3.up * 0.85f, Quaternion.Euler(90f, 0f, 0f), magHdr, 0.8f, 10.5f, 0.40f);
            EmitStars(center + Vector3.up * 0.6f, cyanHdr, count: 36, minSpd: 10f, maxSpd: 26f, minSz: 0.38f, maxSz: 0.82f, life: 0.56f);
            EmitStreaks(center + Vector3.up * 0.6f, magHdr, count: 34, minSpd: 14f, maxSpd: 30f, sz: 0.26f, life: 0.48f);
        }

        public void SpawnSonicPulseBeam(Vector3 fromPos, Vector3 toPos)
        {
            Color pulseHdr = new Color(0.16f, 0.98f, 0.76f) * 2.4f;
            Vector3 delta = toPos - fromPos;
            Quaternion rot = delta.sqrMagnitude > 0.05f ? Quaternion.LookRotation(delta.normalized, Vector3.up) : Quaternion.identity;
            for (int i = 1; i <= 3; i++)
            {
                Vector3 p = Vector3.Lerp(fromPos, toPos, i * 0.28f) + Vector3.up * 0.6f;
                SpawnShockwave(p, rot, pulseHdr, 0.5f, 2.8f + i * 0.45f, 0.34f);
            }
            SpawnSmashOrTakedownExplosion(toPos + Vector3.up * 0.4f, new Color(0.18f, 0.98f, 0.82f));
        }

        private void EmitStars(Vector3 pos, Color hdrColor, int count, float minSpd, float maxSpd, float minSz, float maxSz, float life)
        {
            if (_starSparkEmitter == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.85f + 0.2f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = dir.normalized * Random.Range(minSpd, maxSpd),
                    startSize = Random.Range(minSz, maxSz),
                    startLifetime = life * Random.Range(0.75f, 1.15f),
                    startColor = hdrColor,
                    rotation = Random.Range(0f, 360f)
                };
                _starSparkEmitter.Emit(ep, 1);
            }
        }

        private void EmitStreaks(Vector3 pos, Color hdrColor, int count, float minSpd, float maxSpd, float sz, float life)
        {
            if (_streakBurstEmitter == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.7f + 0.15f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = dir.normalized * Random.Range(minSpd, maxSpd),
                    startSize = sz * Random.Range(0.8f, 1.25f),
                    startLifetime = life * Random.Range(0.75f, 1.15f),
                    startColor = hdrColor
                };
                _streakBurstEmitter.Emit(ep, 1);
            }
        }

        private void SpawnShockwave(Vector3 pos, Quaternion rot, Color hdrCol, float startScale, float endScale, float duration)
        {
            for (int i = 0; i < _rings.Count; i++)
            {
                if (_rings[i].Timer <= 0f)
                {
                    var r = _rings[i];
                    r.Timer = duration;
                    r.Duration = duration;
                    r.StartScale = startScale;
                    r.EndScale = endScale;
                    r.BaseColor = hdrCol;
                    r.Root.position = pos;
                    r.Root.rotation = rot;
                    r.Root.localScale = Vector3.one * startScale;
                    r.Root.gameObject.SetActive(true);
                    _rings[i] = r;
                    return;
                }
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _rings.Count; i++)
            {
                var r = _rings[i];
                if (r.Timer <= 0f) continue;
                r.Timer -= dt;
                if (r.Timer <= 0f)
                {
                    r.Timer = 0f;
                    r.Root.gameObject.SetActive(false);
                }
                else
                {
                    float t = 1f - Mathf.Clamp01(r.Timer / r.Duration);
                    float ease = 1f - Mathf.Pow(1f - t, 2.4f);
                    r.Root.localScale = Vector3.one * Mathf.Lerp(r.StartScale, r.EndScale, ease);
                    Color c = r.BaseColor;
                    c.a = 1f - t;
                    r.Renderer.GetPropertyBlock(_mpb);
                    _mpb.SetColor("_BaseColor", c);
                    _mpb.SetColor("_Color", c);
                    r.Renderer.SetPropertyBlock(_mpb);
                }
                _rings[i] = r;
            }
        }

        public static Material CreateAdditiveParticleMaterial(Shader sh, Texture2D tex)
        {
            var mat = new Material(sh);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // URP Additive!
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); // True Additive Glow!
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", Color.white);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            return mat;
        }

        /// <summary>
        /// Generates a crisp 4-point diamond/star flare sprite with a bright hot core & soft radial glow!
        /// </summary>
        public static Texture2D CreateFourPointStarTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    float core = Mathf.Exp(-r * r * 14f);
                    float rayX = Mathf.Exp(-Mathf.Abs(ny) * 11f) * Mathf.Clamp01(1f - Mathf.Abs(nx));
                    float rayY = Mathf.Exp(-Mathf.Abs(nx) * 11f) * Mathf.Clamp01(1f - Mathf.Abs(ny));
                    float halo = Mathf.Clamp01(1f - r) * 0.35f;

                    float a = Mathf.Clamp01(core + (rayX + rayY) * 0.75f + halo * halo);
                    byte b = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, b);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}
