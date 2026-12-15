using BMXGame.Data;
using UnityEngine;

namespace BMXGame.Bike
{
    /// <summary>
    /// Mobile-friendly VFX Controller for BMX bike:
    /// - Rear Wheel Dust Spray (ParticleSystem)
    /// - Speed / Nitro / Tier Evolution Trail (TrailRenderer)
    /// - Clean Landing Spark Burst
    /// - Finish Line Confetti Fireworks
    /// </summary>
    [RequireComponent(typeof(BMXBikeController))]
    public class BMXBikeVFX : MonoBehaviour
    {
        private BMXBikeController _bike;
        private ParticleSystem _dustPs;
        private ParticleSystem _sparkPs;
        private ParticleSystem _fireworkPs;
        private TrailRenderer _nitroTrail;
        private Material _vfxMat;

        private void Awake()
        {
            _bike = GetComponent<BMXBikeController>();
            CreateParticleMaterial();
            BuildDustEmitter();
            BuildNitroTrail();
            BuildLandingSparks();
            BuildFinishFireworks();
        }

        private void Start()
        {
            RefreshTierTrailColor();
        }

        private void Update()
        {
            if (_bike == null) return;

            // Emit dust proportionally to grounded forward speed
            if (_dustPs != null)
            {
                var emission = _dustPs.emission;
                bool movingFastOnGround = _bike.IsGrounded && _bike.ForwardSpeed > 4.5f;
                emission.rateOverTime = movingFastOnGround ? Mathf.Lerp(6f, 28f, _bike.ForwardSpeed / 26f) : 0f;
            }

            // Show intense neon/gold trail when boosting, in mid-air, or at Rare+ Tier
            if (_nitroTrail != null)
            {
                bool highTier = BMXEconomySystem.CurrentTier >= BikeRarityTier.Rare;
                bool activeTrail = _bike.IsBoosting || !_bike.IsGrounded || (highTier && _bike.ForwardSpeed > 12f);
                _nitroTrail.emitting = activeTrail;
            }
        }

        public void RefreshTierTrailColor()
        {
            if (_nitroTrail == null) return;
            BikeRarityTier tier = BMXEconomySystem.CurrentTier;
            int paintIdx = Mathf.Clamp(BMXEconomySystem.SelectedPaintIndex, 0, BMXProceduralModel.ModularPaints.Length - 1);
            Color baseCol = tier == BikeRarityTier.Legendary
                ? new Color(1.0f, 0.82f, 0.14f)
                : (tier == BikeRarityTier.Epic ? new Color(0.84f, 0.26f, 1.0f) : BMXProceduralModel.ModularPaints[paintIdx].trail);

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(baseCol, 0f), new GradientColorKey(Color.white, 0.5f), new GradientColorKey(baseCol, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            _nitroTrail.colorGradient = grad;
        }

        public void PlayLandingSparks()
        {
            if (_sparkPs != null) _sparkPs.Emit(24);
        }

        public void PlayFinishFireworks()
        {
            if (_fireworkPs != null) _fireworkPs.Emit(55);
        }

        private void CreateParticleMaterial()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");
            _vfxMat = new Material(sh);
            if (_vfxMat.HasProperty("_BaseColor")) _vfxMat.SetColor("_BaseColor", Color.white);
            if (_vfxMat.HasProperty("_Color")) _vfxMat.SetColor("_Color", Color.white);
        }

        private void BuildDustEmitter()
        {
            GameObject go = new GameObject("VFX_WheelDust");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.14f, -0.72f);

            _dustPs = go.AddComponent<ParticleSystem>();
            var main = _dustPs.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            main.startColor = new Color(0.84f, 0.78f, 0.68f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var shape = _dustPs.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.12f;
            go.transform.localRotation = Quaternion.Euler(-22f, 180f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _vfxMat;
        }

        private void BuildNitroTrail()
        {
            GameObject go = new GameObject("VFX_NitroTrail");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.45f, -0.72f);

            _nitroTrail = go.AddComponent<TrailRenderer>();
            _nitroTrail.time = 0.42f;
            _nitroTrail.startWidth = 0.24f;
            _nitroTrail.endWidth = 0.02f;
            _nitroTrail.minVertexDistance = 0.12f;
            _nitroTrail.sharedMaterial = _vfxMat;
            _nitroTrail.emitting = false;
        }

        private void BuildLandingSparks()
        {
            GameObject go = new GameObject("VFX_LandingSparks");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.25f, -0.4f);

            _sparkPs = go.AddComponent<ParticleSystem>();
            var main = _sparkPs.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new Color(1.0f, 0.85f, 0.22f, 1f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = _sparkPs.emission;
            em.enabled = false;

            var shape = _sparkPs.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.35f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = _vfxMat;
        }

        private void BuildFinishFireworks()
        {
            GameObject go = new GameObject("VFX_FinishFireworks");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.2f, 0.5f);

            _fireworkPs = go.AddComponent<ParticleSystem>();
            var main = _fireworkPs.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.84f, 0.14f), new Color(0.18f, 0.94f, 1f));
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = _fireworkPs.emission;
            em.enabled = false;

            var shape = _fireworkPs.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.8f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = _vfxMat;
        }
    }
}
