using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Glowing Shock Mine dropped live on the road by Chapter Bosses & Trickster Rivals!
    /// Features a bright pulsing hazard ring so players can swerve cleanly for a Near-Miss Nitro bonus,
    /// smash straight through it with Shield/Nitro, or get jolted if they hit it raw!
    /// </summary>
    public class BikeRunBossMine : MonoBehaviour
    {
        public float distanceAlongTrack;
        public float lateralOffset;
        public string ownerName = "BOSS";

        private float _lifeTimer = 10f;
        private bool _resolved;
        private Transform _ringVisual;
        private static Shader _litShader;

        public static BikeRunBossMine SpawnAt(Vector3 pos, Quaternion rot, float dist, float lat, string owner, bool isBoss)
        {
            var root = new GameObject("ShockMineHazard");
            root.transform.position = pos + Vector3.up * 0.22f;
            root.transform.rotation = rot;

            var mine = root.AddComponent<BikeRunBossMine>();
            mine.distanceAlongTrack = dist;
            mine.lateralOffset = lat;
            mine.ownerName = owner;

            Color mainCol = isBoss ? new Color(1.0f, 0.22f, 0.14f) : new Color(0.76f, 0.22f, 1.0f);
            Color ringCol = isBoss ? new Color(1.0f, 0.82f, 0.14f) : new Color(1.0f, 0.28f, 0.55f);

            // Real 20-Facet Gunmetal Naval Mine Casing + 12 Split-Normal Spikes + Crisp Torus Hazard Rim (NO rubber sphere!)
            BikeRunMeshKit.GetSpikedCryoMineMeshes(out Mesh shellMesh, out Mesh spikesMesh);
            Shader metalSh = Shader.Find("BikeRun/PbrMetallic3D");
            if (metalSh == null) metalSh = Shader.Find("Universal Render Pipeline/Lit");

            var gunmetal = new Material(metalSh);
            gunmetal.SetColor("_BaseColor", new Color(0.20f, 0.23f, 0.28f));
            gunmetal.SetColor("_ShadowTint", new Color(0.06f, 0.08f, 0.11f));
            gunmetal.SetColor("_SpecTint", new Color(0.85f, 0.90f, 0.98f));
            gunmetal.SetColor("_RimColor", mainCol);
            gunmetal.SetFloat("_Metallic", 0.94f);
            gunmetal.SetFloat("_Smoothness", 0.82f);
            gunmetal.SetFloat("_EnvReflect", 1.35f);
            gunmetal.SetFloat("_RimStrength", 0.28f);

            var spikeMat = new Material(metalSh);
            spikeMat.SetColor("_BaseColor", mainCol);
            spikeMat.SetColor("_ShadowTint", mainCol * 0.22f);
            spikeMat.SetColor("_SpecTint", Color.white);
            spikeMat.SetColor("_RimColor", ringCol);
            spikeMat.SetFloat("_Metallic", 0.72f);
            spikeMat.SetFloat("_Smoothness", 0.90f);
            spikeMat.SetFloat("_EnvReflect", 1.40f);
            spikeMat.SetFloat("_RimStrength", 0.35f);
            spikeMat.SetFloat("_EmissionBoost", 0.32f);

            var core = BikeRunMeshKit.CreateMeshObj("MineSteelShell3D", root.transform, shellMesh, gunmetal, castShadows: true);
            core.transform.localScale = new Vector3(0.88f, 0.62f, 0.88f);
            var spikes = BikeRunMeshKit.CreateMeshObj("MineSpikes3D", root.transform, spikesMesh, spikeMat, castShadows: true);
            spikes.transform.localScale = new Vector3(0.88f, 0.62f, 0.88f);

            // Crisp 3D Torus Warning Ring on ground so it's 100% readable at 120 km/h without a solid plastic pancake!
            var ring = BikeRunMeshKit.CreateMeshObj("MineHazardRim", root.transform, BikeRunMeshKit.GetThinTorusRim(), MakeGlowMat(ringCol, 1.85f), castShadows: false);
            ring.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * 1.35f;
            mine._ringVisual = ring.transform;

            return mine;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _lifeTimer -= dt;
            if (_lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_ringVisual != null)
            {
                float pulse = 1.28f + Mathf.Sin(Time.time * 14f) * 0.14f;
                _ringVisual.localScale = Vector3.one * pulse;
            }

            if (_resolved) return;

            var gm = BikeRunGameManager.Instance;
            if (gm == null || gm.State != BikeRunState.Racing || gm.PlayerBike == null) return;
            var bike = gm.PlayerBike;

            float dz = bike.DistanceAlongTrack - distanceAlongTrack;
            if (Mathf.Abs(dz) < 1.65f)
            {
                float dLat = Mathf.Abs(bike.LateralOffset - lateralOffset);
                if (dLat < 1.65f && bike.isGrounded)
                {
                    _resolved = true;
                    bike.ApplyObstacleImpact();
                    Destroy(gameObject);
                }
            }
            else if (dz >= 1.65f && dz < 4.5f)
            {
                _resolved = true;
                float dLat = Mathf.Abs(bike.LateralOffset - lateralOffset);
                if (dLat < 3.6f)
                    bike.TriggerNearMiss();
            }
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
