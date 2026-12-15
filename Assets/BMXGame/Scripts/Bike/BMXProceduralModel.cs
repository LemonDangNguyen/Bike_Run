using System.Collections.Generic;
using BMXGame.Data;
using UnityEngine;

namespace BMXGame.Bike
{
    /// <summary>
    /// High-detail Modular 3D BMX Bicycle + Rider with:
    /// - Smooth Torus Tire Mesh + Alloy Rim + Disc Brake + 6 Spokes
    /// - Detailed BMX Frame, Suspension Fork, High Handlebar, Full-Face Helmet & Visor
    /// - Modular Frame/Wheel/Paint customization & Rarity Tier metallic/emissive aura
    /// - Dedicated CameraTargets (LookAt, Chase, Helmet, Handlebar) + First-Person Head visibility toggle
    /// </summary>
    public class BMXProceduralModel : MonoBehaviour
    {
        [Header("Real 3D GLB Hero Prefab & Fallback PBR Maps")]
        public GameObject heroBikePrefab;
        public Transform customModelOverride;
        public Mesh torusTireMesh;
        public Texture2D metalAlbedoMap;
        public Texture2D metalNormalMap;
        public Texture2D tireAlbedoMap;
        public Texture2D tireNormalMap;
        public Texture2D fabricAlbedoMap;
        public Texture2D fabricNormalMap;

        [Header("Animated Pivots & Modular Sockets")]
        public Transform visualLeanRoot;
        public Transform steeringPivot;
        public Transform frontWheelHub;
        public Transform rearWheelHub;
        public Transform crankHub;
        public Transform riderHeadGroup;

        [Header("Camera Anchor Targets (GDD Section 8.2)")]
        public Transform targetLookAt;
        public Transform targetChase;
        public Transform targetHelmet;
        public Transform targetHandlebar;

        [SerializeField] private List<Renderer> _frameRenderers = new List<Renderer>();
        [SerializeField] private List<Renderer> _riderRenderers = new List<Renderer>();
        [SerializeField] private List<Renderer> _darkMetalRenderers = new List<Renderer>();
        [SerializeField] private List<Renderer> _tireRenderers = new List<Renderer>();
        [SerializeField] private List<Renderer> _skinRenderers = new List<Renderer>();
        [SerializeField] private List<Renderer> _visorRenderers = new List<Renderer>();
        [SerializeField] private List<Renderer> _headRenderers = new List<Renderer>();

        private Material _frameMat;
        private Material _riderMat;
        private Material _darkMetalMat;
        private Material _tireMat;
        private Material _skinMat;
        private Material _visorMat;

        private static Mesh _runtimeTorusFallback;

        public static readonly (string name, Color frame, Color rider, Color trail)[] ModularPaints =
        {
            ("Crimson Racing", new Color(0.92f, 0.18f, 0.14f), new Color(0.14f, 0.45f, 0.90f), new Color(1.0f, 0.45f, 0.14f)),
            ("Amber Flame", new Color(0.98f, 0.62f, 0.10f), new Color(0.15f, 0.18f, 0.25f), new Color(1.0f, 0.72f, 0.14f)),
            ("Emerald Neon", new Color(0.08f, 0.82f, 0.54f), new Color(0.12f, 0.18f, 0.28f), new Color(0.10f, 0.95f, 0.62f)),
            ("Cyber Cyan", new Color(0.08f, 0.86f, 0.96f), new Color(0.16f, 0.18f, 0.26f), new Color(0.12f, 0.96f, 1.0f)),
            ("Neon Violet", new Color(0.68f, 0.24f, 0.96f), new Color(0.12f, 0.88f, 0.82f), new Color(0.88f, 0.22f, 1.0f)),
            ("Arctic Pearl", new Color(0.95f, 0.97f, 1.00f), new Color(0.88f, 0.16f, 0.28f), new Color(0.65f, 0.92f, 1.0f))
        };

        public static readonly string[] ModularFrameNames = { "Alloy Street", "Aero Carbon", "Pro Titanium" };
        public static readonly string[] ModularWheelNames = { "Street Slick", "Trail Knobby", "Fat Extreme" };

        public void BuildIfNeeded(Color frameColor, Color riderColor)
        {
            if (customModelOverride != null)
            {
                if (visualLeanRoot == null) visualLeanRoot = customModelOverride;
                EnsureCameraTargets();
                return;
            }

            // Use Real 3D Downloaded GLB Bicycle + Rigged Cyclist Prefab when assigned!
            if (heroBikePrefab != null)
            {
                if (visualLeanRoot == null)
                {
                    visualLeanRoot = CreateNode("VisualLeanRoot", transform, Vector3.zero, Quaternion.identity);
                    GameObject inst = Instantiate(heroBikePrefab, visualLeanRoot, false);
                    inst.name = "HeroBMX_3DModel";
                    CacheRealHeroReferences(inst.transform);
                }
                EnsureCameraTargets();
                ApplyHeroPaintTint(frameColor);
                return;
            }

            if (visualLeanRoot != null)
            {
                if (_frameRenderers.Count > 0 && _visorRenderers.Count > 0)
                {
                    EnsureCameraTargets();
                    ApplyColors(frameColor, riderColor);
                    return;
                }
                if (Application.isPlaying) Destroy(visualLeanRoot.gameObject);
                else DestroyImmediate(visualLeanRoot.gameObject);
                visualLeanRoot = null;
            }

            _frameRenderers.Clear();
            _riderRenderers.Clear();
            _darkMetalRenderers.Clear();
            _tireRenderers.Clear();
            _skinRenderers.Clear();
            _visorRenderers.Clear();
            _headRenderers.Clear();

            CreateMaterials(frameColor, riderColor, 0.72f, 0.78f, Color.black);

            visualLeanRoot = CreateNode("VisualLeanRoot", transform, Vector3.zero, Quaternion.identity);

            Vector3 rearPos = new Vector3(0f, 0.35f, -0.54f);
            Vector3 frontPos = new Vector3(0f, 0.35f, 0.54f);
            Vector3 crankPos = new Vector3(0f, 0.33f, -0.07f);
            Vector3 seatTopPos = new Vector3(0f, 0.76f, -0.27f);
            Vector3 headTubePos = new Vector3(0f, 0.80f, 0.39f);

            // 1. Rear Wheel (Smooth Torus + Disc Brake + 6 Spokes)
            rearWheelHub = CreateWheel("RearWheel", visualLeanRoot, rearPos);

            // 2. BMX Diamond Frame + Gusset + Suspension Accent
            CreateTube("DownTube", visualLeanRoot, crankPos, headTubePos, 0.048f, _frameMat, _frameRenderers);
            CreateTube("TopTube", visualLeanRoot, seatTopPos + Vector3.down * 0.05f, headTubePos + Vector3.up * 0.02f, 0.042f, _frameMat, _frameRenderers);
            CreateTube("SeatTube", visualLeanRoot, crankPos, seatTopPos, 0.044f, _frameMat, _frameRenderers);
            CreateTube("HeadTube", visualLeanRoot, headTubePos + new Vector3(0f, -0.09f, 0.03f), headTubePos + new Vector3(0f, 0.09f, -0.02f), 0.055f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("ChainStayL", visualLeanRoot, crankPos + Vector3.left * 0.055f, rearPos + Vector3.left * 0.068f, 0.028f, _frameMat, _frameRenderers);
            CreateTube("ChainStayR", visualLeanRoot, crankPos + Vector3.right * 0.055f, rearPos + Vector3.right * 0.068f, 0.028f, _frameMat, _frameRenderers);
            CreateTube("SeatStayL", visualLeanRoot, seatTopPos + Vector3.down * 0.08f, rearPos + Vector3.left * 0.068f, 0.026f, _frameMat, _frameRenderers);
            CreateTube("SeatStayR", visualLeanRoot, seatTopPos + Vector3.down * 0.08f, rearPos + Vector3.right * 0.068f, 0.026f, _frameMat, _frameRenderers);

            // Sculpted Saddle
            CreatePart("SeatBase", PrimitiveType.Cube, visualLeanRoot, seatTopPos + new Vector3(0f, 0.04f, -0.03f),
                Quaternion.Euler(10f, 0f, 0f), new Vector3(0.14f, 0.055f, 0.28f), _tireMat, _tireRenderers);

            // 3. Crank, Chainring & Pedals
            crankHub = CreateNode("CrankHub", visualLeanRoot, crankPos, Quaternion.identity);
            CreatePart("Sprocket", PrimitiveType.Cylinder, crankHub, new Vector3(0.06f, 0f, 0f),
                Quaternion.Euler(0f, 0f, 90f), new Vector3(0.18f, 0.014f, 0.18f), _darkMetalMat, _darkMetalRenderers);
            CreatePart("CrankArmL", PrimitiveType.Cube, crankHub, new Vector3(-0.085f, 0.08f, 0f),
                Quaternion.identity, new Vector3(0.028f, 0.19f, 0.038f), _darkMetalMat, _darkMetalRenderers);
            CreatePart("CrankArmR", PrimitiveType.Cube, crankHub, new Vector3(0.085f, -0.08f, 0f),
                Quaternion.identity, new Vector3(0.028f, 0.19f, 0.038f), _darkMetalMat, _darkMetalRenderers);
            CreatePart("PedalL", PrimitiveType.Cube, crankHub, new Vector3(-0.14f, 0.17f, 0f),
                Quaternion.identity, new Vector3(0.10f, 0.028f, 0.09f), _tireMat, _tireRenderers);
            CreatePart("PedalR", PrimitiveType.Cube, crankHub, new Vector3(0.14f, -0.17f, 0f),
                Quaternion.identity, new Vector3(0.10f, 0.028f, 0.09f), _tireMat, _tireRenderers);

            // 4. Steering Assembly (Dual Crown Suspension Fork + Wide Handlebar + Front Wheel)
            steeringPivot = CreateNode("SteeringPivot", visualLeanRoot, headTubePos, Quaternion.identity);
            Vector3 localFrontWheel = frontPos - headTubePos;

            CreateTube("ForkUpperL", steeringPivot, new Vector3(-0.068f, 0.02f, 0f), localFrontWheel * 0.55f + Vector3.left * 0.068f, 0.038f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("ForkUpperR", steeringPivot, new Vector3(0.068f, 0.02f, 0f), localFrontWheel * 0.55f + Vector3.right * 0.068f, 0.038f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("ForkLowerL", steeringPivot, localFrontWheel * 0.52f + Vector3.left * 0.068f, localFrontWheel + Vector3.left * 0.068f, 0.030f, _frameMat, _frameRenderers);
            CreateTube("ForkLowerR", steeringPivot, localFrontWheel * 0.52f + Vector3.right * 0.068f, localFrontWheel + Vector3.right * 0.068f, 0.030f, _frameMat, _frameRenderers);

            Vector3 barTopL = new Vector3(-0.20f, 0.24f, 0.03f);
            Vector3 barTopR = new Vector3(0.20f, 0.24f, 0.03f);
            CreateTube("BarRiseL", steeringPivot, new Vector3(-0.055f, 0.02f, 0f), barTopL, 0.028f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("BarRiseR", steeringPivot, new Vector3(0.055f, 0.02f, 0f), barTopR, 0.028f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("BarCross", steeringPivot, new Vector3(-0.14f, 0.15f, 0.015f), new Vector3(0.14f, 0.15f, 0.015f), 0.022f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("GripL", steeringPivot, barTopL, new Vector3(-0.37f, 0.25f, 0.01f), 0.038f, _frameMat, _frameRenderers);
            CreateTube("GripR", steeringPivot, barTopR, new Vector3(0.37f, 0.25f, 0.01f), 0.038f, _frameMat, _frameRenderers);

            frontWheelHub = CreateWheel("FrontWheel", steeringPivot, localFrontWheel);

            // 5. Stylized Pro Rider + Detachable Head Group (for First-Person Camera)
            BuildStylizedRider(visualLeanRoot, seatTopPos, headTubePos + new Vector3(0f, 0.24f, 0.02f), crankPos);

            // 6. Camera Anchor Targets (GDD 8.2)
            EnsureCameraTargets();
        }

        private void EnsureCameraTargets()
        {
            Transform targetsRoot = transform.Find("CameraTargets");
            if (targetsRoot == null)
            {
                targetsRoot = CreateNode("CameraTargets", transform, Vector3.zero, Quaternion.identity);
            }

            if (targetLookAt == null) targetLookAt = CreateOrFindTarget(targetsRoot, "Target_LookAt", new Vector3(0f, 1.15f, 2.2f));
            if (targetChase == null) targetChase = CreateOrFindTarget(targetsRoot, "Target_Chase", new Vector3(0f, 0.72f, 0f));
            // Helmet Cam mounted cleanly to bike frame (not head bone) per GDD 8.4 to prevent motion sickness!
            if (targetHelmet == null) targetHelmet = CreateOrFindTarget(targetsRoot, "Target_Helmet", new Vector3(0f, 1.50f, 0.16f));
            if (targetHandlebar == null) targetHandlebar = CreateOrFindTarget(targetsRoot, "Target_Handlebar", new Vector3(0f, 1.12f, 0.44f));
        }

        private static Transform CreateOrFindTarget(Transform parent, string name, Vector3 localPos)
        {
            Transform t = parent.Find(name);
            if (t == null) t = CreateNode(name, parent, localPos, Quaternion.identity);
            else t.localPosition = localPos;
            return t;
        }

        private Transform CreateWheel(string name, Transform parent, Vector3 localPos)
        {
            Transform hub = CreateNode(name, parent, localPos, Quaternion.identity);

            // Smooth Torus Rubber Tire
            GameObject tireObj = new GameObject("TorusTire");
            tireObj.transform.SetParent(hub, false);
            MeshFilter mf = tireObj.AddComponent<MeshFilter>();
            mf.sharedMesh = GetTorusMesh();
            MeshRenderer mr = tireObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _tireMat;
            _tireRenderers.Add(mr);

            // Inner Colored Alloy Rim
            CreatePart("RimRing", PrimitiveType.Cylinder, hub, Vector3.zero,
                Quaternion.Euler(0f, 0f, 90f), new Vector3(0.50f, 0.036f, 0.50f), _frameMat, _frameRenderers);

            // Brake Disc Rotor + Hub
            CreatePart("DiscRotor", PrimitiveType.Cylinder, hub, new Vector3(-0.048f, 0f, 0f),
                Quaternion.Euler(0f, 0f, 90f), new Vector3(0.22f, 0.008f, 0.22f), _visorMat, _visorRenderers);
            CreatePart("HubCenter", PrimitiveType.Cylinder, hub, Vector3.zero,
                Quaternion.Euler(0f, 0f, 90f), new Vector3(0.11f, 0.085f, 0.11f), _darkMetalMat, _darkMetalRenderers);

            // 3 Crossed Spoke Bars (6 visible spokes spinning cleanly!)
            for (int i = 0; i < 3; i++)
            {
                CreatePart($"Spoke_{i}", PrimitiveType.Cube, hub, Vector3.zero,
                    Quaternion.Euler(i * 60f, 0f, 0f), new Vector3(0.022f, 0.52f, 0.022f), _darkMetalMat, _darkMetalRenderers);
            }

            return hub;
        }

        private Mesh GetTorusMesh()
        {
            if (torusTireMesh != null) return torusTireMesh;
            if (_runtimeTorusFallback != null) return _runtimeTorusFallback;

            const float majorR = 0.295f;
            const float minorR = 0.055f;
            const int majorSegs = 20;
            const int minorSegs = 10;

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int i = 0; i <= majorSegs; i++)
            {
                float u = (float)i / majorSegs * Mathf.PI * 2f;
                float cosU = Mathf.Cos(u);
                float sinU = Mathf.Sin(u);
                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = (float)j / minorSegs * Mathf.PI * 2f;
                    float cosV = Mathf.Cos(v);
                    float sinV = Mathf.Sin(v);
                    verts.Add(new Vector3(minorR * sinV, (majorR + minorR * cosV) * sinU, (majorR + minorR * cosV) * cosU));
                }
            }

            int stride = minorSegs + 1;
            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + j + 1;
                    int d = i * stride + j + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }

            _runtimeTorusFallback = new Mesh { name = "RuntimeTorusTire" };
            _runtimeTorusFallback.SetVertices(verts);
            _runtimeTorusFallback.SetTriangles(tris, 0);
            _runtimeTorusFallback.RecalculateNormals();
            _runtimeTorusFallback.RecalculateBounds();
            return _runtimeTorusFallback;
        }

        private void BuildStylizedRider(Transform root, Vector3 seatPos, Vector3 handsCenter, Vector3 crankPos)
        {
            Transform rider = CreateNode("StylizedRider", root, Vector3.zero, Quaternion.identity);

            Vector3 hipPos = seatPos + new Vector3(0f, 0.18f, -0.02f);
            Vector3 shoulderPos = hipPos + new Vector3(0f, 0.45f, 0.25f);
            Vector3 headPos = shoulderPos + new Vector3(0f, 0.22f, 0.08f);

            // Athletic Jersey Torso + Back Armor Pack
            CreateTube("Torso", rider, hipPos, shoulderPos, 0.23f, _riderMat, _riderRenderers);
            CreatePart("BackPack", PrimitiveType.Cube, rider, (hipPos + shoulderPos) * 0.5f + new Vector3(0f, 0.06f, -0.14f),
                Quaternion.Euler(26f, 0f, 0f), new Vector3(0.24f, 0.30f, 0.11f), _darkMetalMat, _darkMetalRenderers);

            // Dedicated RiderHead group (hidden automatically during First-Person Helmet Cam)
            riderHeadGroup = CreateNode("RiderHeadGroup", rider, headPos, Quaternion.identity);
            GameObject headObj = CreatePart("Head", PrimitiveType.Sphere, riderHeadGroup, Vector3.zero, Quaternion.identity,
                new Vector3(0.21f, 0.22f, 0.22f), _skinMat, _skinRenderers);
            GameObject helmetObj = CreatePart("HelmetShell", PrimitiveType.Sphere, riderHeadGroup, new Vector3(0f, 0.03f, -0.01f),
                Quaternion.Euler(-10f, 0f, 0f), new Vector3(0.28f, 0.25f, 0.31f), _frameMat, _frameRenderers);
            GameObject chinObj = CreatePart("HelmetChin", PrimitiveType.Cube, riderHeadGroup, new Vector3(0f, -0.055f, 0.11f),
                Quaternion.Euler(14f, 0f, 0f), new Vector3(0.20f, 0.09f, 0.14f), _darkMetalMat, _darkMetalRenderers);
            GameObject visorObj = CreatePart("GogglesVisor", PrimitiveType.Cube, riderHeadGroup, new Vector3(0f, 0.025f, 0.14f),
                Quaternion.Euler(5f, 0f, 0f), new Vector3(0.21f, 0.085f, 0.06f), _visorMat, _visorRenderers);
            GameObject peakObj = CreatePart("HelmetPeak", PrimitiveType.Cube, riderHeadGroup, new Vector3(0f, 0.105f, 0.13f),
                Quaternion.Euler(14f, 0f, 0f), new Vector3(0.21f, 0.025f, 0.13f), _tireMat, _tireRenderers);

            _headRenderers.Add(headObj.GetComponent<Renderer>());
            _headRenderers.Add(helmetObj.GetComponent<Renderer>());
            _headRenderers.Add(chinObj.GetComponent<Renderer>());
            _headRenderers.Add(visorObj.GetComponent<Renderer>());
            _headRenderers.Add(peakObj.GetComponent<Renderer>());

            // Arms & Gloves reaching handlebars
            CreateTube("ArmL", rider, shoulderPos + Vector3.left * 0.15f, handsCenter + Vector3.left * 0.28f, 0.08f, _riderMat, _riderRenderers);
            CreateTube("ArmR", rider, shoulderPos + Vector3.right * 0.15f, handsCenter + Vector3.right * 0.28f, 0.08f, _riderMat, _riderRenderers);

            // Legs & Shoes reaching pedals
            Vector3 kneeL = hipPos + new Vector3(-0.13f, -0.10f, 0.22f);
            Vector3 kneeR = hipPos + new Vector3(0.13f, -0.22f, 0.14f);
            CreateTube("ThighL", rider, hipPos + Vector3.left * 0.10f, kneeL, 0.105f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("ShinL", rider, kneeL, crankPos + new Vector3(-0.14f, 0.17f, 0f), 0.085f, _riderMat, _riderRenderers);
            CreateTube("ThighR", rider, hipPos + Vector3.right * 0.10f, kneeR, 0.105f, _darkMetalMat, _darkMetalRenderers);
            CreateTube("ShinR", rider, kneeR, crankPos + new Vector3(0.14f, -0.17f, 0f), 0.085f, _riderMat, _riderRenderers);
        }

        public void SetHeadVisible(bool visible)
        {
            if (riderHeadGroup != null)
            {
                riderHeadGroup.gameObject.SetActive(visible);
                return;
            }
            foreach (Renderer r in _headRenderers)
            {
                if (r != null) r.enabled = visible;
            }
        }

        private void CacheRealHeroReferences(Transform modelRoot)
        {
            _frameRenderers.Clear();
            _headRenderers.Clear();

            Transform bikeRoot = modelRoot.Find("RealBike_Mesh");
            if (bikeRoot != null)
            {
                foreach (Renderer r in bikeRoot.GetComponentsInChildren<Renderer>(true))
                    _frameRenderers.Add(r);
            }

            Transform riderRoot = modelRoot.Find("RealRider_Mesh");
            if (riderRoot != null)
            {
                foreach (Transform t in riderRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.ToLowerInvariant().Contains("head"))
                    {
                        riderHeadGroup = t;
                        break;
                    }
                }
            }
        }

        private void ApplyHeroPaintTint(Color frameColor)
        {
            if (heroBikePrefab == null || _frameRenderers.Count == 0) return;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            float userMetal = BMXMetaProgress.CustomMetallic;
            // Subtle realistic metallic sheen tint without destroying original GLB textures
            Color subtleTint = Color.Lerp(Color.white, frameColor, 0.35f);
            foreach (Renderer r in _frameRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", subtleTint);
                mpb.SetFloat("_Metallic", Mathf.Lerp(0.25f, 0.85f, userMetal));
                mpb.SetFloat("_Smoothness", Mathf.Lerp(0.45f, 0.88f, userMetal));
                r.SetPropertyBlock(mpb);
            }
        }

        public void ApplyModularStyle(int frameIdx, int wheelIdx, int paintIdx, BikeRarityTier tier)
        {
            int safePaint = Mathf.Clamp(paintIdx, 0, ModularPaints.Length - 1);
            var p = ModularPaints[safePaint];

            if (heroBikePrefab != null)
            {
                BuildIfNeeded(p.frame, p.rider);
                ApplyHeroPaintTint(p.frame);
                return;
            }

            // Metallic & Emissive visual evolution per Rarity Tier + User Metallic Slider (Screen 6)
            float userMetal = BMXMetaProgress.CustomMetallic;
            float metallic = Mathf.Clamp01(Mathf.Lerp(0.25f, 0.96f, userMetal));
            float smooth = Mathf.Clamp01(Mathf.Lerp(0.45f, 0.94f, userMetal));
            Color emission = tier == BikeRarityTier.Legendary
                ? new Color(1.0f, 0.75f, 0.12f) * 0.42f
                : (tier == BikeRarityTier.Epic ? new Color(0.62f, 0.20f, 0.95f) * 0.30f
                : (tier == BikeRarityTier.Rare ? new Color(0.12f, 0.68f, 1.0f) * 0.18f : Color.black));

            BuildIfNeeded(p.frame, p.rider);
            CreateMaterials(p.frame, p.rider, metallic, smooth, emission);
            ApplyAllMaterials();

            // Wheel thickness visual modulation
            float wheelWidthScale = wheelIdx == 2 ? 1.45f : (wheelIdx == 1 ? 1.18f : 0.92f);
            if (frontWheelHub != null) frontWheelHub.localScale = new Vector3(wheelWidthScale, 1f, 1f);
            if (rearWheelHub != null) rearWheelHub.localScale = new Vector3(wheelWidthScale, 1f, 1f);
        }

        public void AnimateVisuals(float forwardSpeed, float steerInput, float currentLeanAngle, float dt)
        {
            if (visualLeanRoot != null)
            {
                visualLeanRoot.localRotation = Quaternion.Euler(0f, 0f, -currentLeanAngle);
            }
            if (steeringPivot != null)
            {
                steeringPivot.localRotation = Quaternion.Euler(0f, steerInput * 28f, 0f);
            }

            float wheelSpinDeg = (forwardSpeed / 0.35f) * Mathf.Rad2Deg * dt;
            if (frontWheelHub != null) frontWheelHub.Rotate(Vector3.right, wheelSpinDeg, Space.Self);
            if (rearWheelHub != null) rearWheelHub.Rotate(Vector3.right, wheelSpinDeg, Space.Self);
            if (crankHub != null && forwardSpeed > 0.1f) crankHub.Rotate(Vector3.right, wheelSpinDeg * 0.45f, Space.Self);
        }

        public void ApplyColors(Color frameColor, Color riderColor)
        {
            if (_frameMat == null || _riderMat == null || _darkMetalMat == null || _tireMat == null || _skinMat == null || _visorMat == null)
            {
                CreateMaterials(frameColor, riderColor, 0.68f, 0.76f, Color.black);
            }
            else
            {
                SetMatColor(_frameMat, frameColor);
                SetMatColor(_riderMat, riderColor);
            }
            ApplyAllMaterials();
        }

        private void ApplyAllMaterials()
        {
            ApplyMatToList(_frameRenderers, _frameMat);
            ApplyMatToList(_riderRenderers, _riderMat);
            ApplyMatToList(_darkMetalRenderers, _darkMetalMat);
            ApplyMatToList(_tireRenderers, _tireMat);
            ApplyMatToList(_skinRenderers, _skinMat);
            ApplyMatToList(_visorRenderers, _visorMat);
        }

        private static void ApplyMatToList(List<Renderer> list, Material mat)
        {
            if (list == null || mat == null) return;
            foreach (Renderer r in list)
            {
                if (r != null) r.sharedMaterial = mat;
            }
        }

        private void CreateMaterials(Color frameColor, Color riderColor, float frameMetal, float frameSmooth, Color frameEmission)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            _frameMat = MakeMat(shader, frameColor, frameMetal, frameSmooth, frameEmission, metalAlbedoMap, metalNormalMap, new Vector2(2f, 2f), 0.75f);
            _riderMat = MakeMat(shader, riderColor, 0.04f, 0.22f, Color.black, fabricAlbedoMap, fabricNormalMap, new Vector2(3f, 3f), 1.0f);
            _darkMetalMat = MakeMat(shader, new Color(0.24f, 0.26f, 0.30f), 0.82f, 0.62f, Color.black, metalAlbedoMap, metalNormalMap, new Vector2(2f, 2f), 0.9f);
            _tireMat = MakeMat(shader, new Color(0.20f, 0.20f, 0.22f), 0.02f, 0.16f, Color.black, tireAlbedoMap, tireNormalMap, new Vector2(6f, 2f), 1.4f);
            _skinMat = MakeMat(shader, new Color(0.92f, 0.74f, 0.60f), 0.0f, 0.22f, Color.black, null, null, Vector2.one, 1f);
            _visorMat = MakeMat(shader, new Color(0.14f, 0.80f, 0.98f), 0.95f, 0.96f, new Color(0.08f, 0.40f, 0.55f), null, null, Vector2.one, 1f);
        }

        private static Material MakeMat(Shader shader, Color col, float metallic, float smoothness, Color emission,
            Texture2D albedo, Texture2D normal, Vector2 tiling, float bumpScale)
        {
            Material m = new Material(shader);
            m.enableInstancing = true;
            SetMatColor(m, col);
            if (albedo != null && m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", albedo);
                m.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", tiling);
                m.EnableKeyword("_NORMALMAP");
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
            }
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0.01f)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            }
            return m;
        }

        private static void SetMatColor(Material m, Color col)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        }

        private static Transform CreateNode(string name, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            return go.transform;
        }

        private static GameObject CreatePart(string name, PrimitiveType type, Transform parent,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat, List<Renderer> trackList)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && mat != null)
            {
                rend.sharedMaterial = mat;
                trackList?.Add(rend);
            }
            return go;
        }

        private static void CreateTube(string name, Transform parent, Vector3 startLocal, Vector3 endLocal,
            float diameter, Material mat, List<Renderer> trackList)
        {
            Vector3 dir = endLocal - startLocal;
            float len = dir.magnitude;
            if (len < 0.001f) return;

            Vector3 mid = (startLocal + endLocal) * 0.5f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            CreatePart(name, PrimitiveType.Cylinder, parent, mid, rot,
                new Vector3(diameter, len * 0.5f, diameter), mat, trackList);
        }
    }
}
