using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Transforms the Bicycle.fbx rig dynamically into 6 distinct, unmistakable 3D Vehicle Classes
    /// while keeping rotating wheels, steering handlebars, and Rider IK 100% intact!
    /// - CityBMX: agile pegs, headlight, bar ends
    /// - MountainEnduro: fat knobby tires, gold inverted suspension forks, mudguards, trail rack
    /// - AeroTTRacer: solid carbon aero disc wheels, front nose fairing, tri-bars, racing plate
    /// - FatSnowEBike: oversized arctic snow tires, dual e-battery pack, snow deflector, twin fog lamps, frost rims
    /// - StreetMotorbike: wide moto tires, muscular fuel tank, V-twin engine block, streetfighter cowl, dual chrome exhausts
    /// - HyperCyberBike: futuristic Tron jet-cycle with glowing neon energy rims, armored shell, twin plasma thrusters & underglow!
    /// </summary>
    public class BikeRunVehicleVisuals : MonoBehaviour
    {
        public static GameObject SharedMotorcyclePrefab;
        public static GameObject SharedCyberSpeederPrefab;

        private Transform _frontWheel;
        private Transform _rearWheel;
        private Transform _handlePivot;
        private Transform _pedalier;
        private MeshRenderer _frameRenderer;

        private Vector3 _baseFrontScale = Vector3.one;
        private Vector3 _baseRearScale = Vector3.one;
        private bool _cached;

        private Transform _bodyKitRoot;
        private Transform _handleKitRoot;
        private Transform _frontWheelKitRoot;
        private Transform _rearWheelKitRoot;

        private GameObject _shieldDome;
        private Transform _shieldOrbitHub;
        private Transform _shieldCounterRing;
        private Transform _shieldFrontPlow;
        private readonly Transform[] _shieldDrones = new Transform[3];
        private readonly TrailRenderer[] _shieldTrails = new TrailRenderer[3];
        private MeshRenderer[] _shieldEnergyRenderers;
        private bool _shieldWasGolden;
        private GameObject _feverAura;
        private MaterialPropertyBlock _mpb;

        private static Shader _litShader;
        private static Shader _metal3DShader;
        private static Shader _particleShader;

        private void EnsureCached()
        {
            if (_cached) return;
            _cached = true;
            _mpb = new MaterialPropertyBlock();

            _frontWheel = FindDeepChild(transform, "FrontTyreShape");
            _rearWheel = FindDeepChild(transform, "RearTyreShape");
            _handlePivot = FindDeepChild(transform, "Handlepivot");
            _pedalier = FindDeepChild(transform, "Pedalier");
            var bikeModel = FindDeepChild(transform, "BikeModel");
            if (bikeModel != null)
                _frameRenderer = bikeModel.GetComponent<MeshRenderer>();

            if (_frontWheel != null) _baseFrontScale = _frontWheel.localScale;
            if (_rearWheel != null) _baseRearScale = _rearWheel.localScale;
        }

        public void ApplyVehicleStyle(VehicleBodyStyle style, Color primaryColor, Color accentColor)
        {
            EnsureCached();

            // 1. Tint primary bike frame
            if (_frameRenderer != null)
            {
                _frameRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", primaryColor);
                _mpb.SetColor("_Color", primaryColor);
                _frameRenderer.SetPropertyBlock(_mpb);
            }

            // 2. Clear previous body kit attachments
            ClearKit(ref _bodyKitRoot);
            ClearKit(ref _handleKitRoot);
            ClearKit(ref _frontWheelKitRoot);
            ClearKit(ref _rearWheelKitRoot);

            // Reset wheel scales & pedal visibility
            if (_frontWheel != null) _frontWheel.localScale = _baseFrontScale;
            if (_rearWheel != null) _rearWheel.localScale = _baseRearScale;
            if (_pedalier != null) _pedalier.gameObject.SetActive(true);

            // Create clean sockets
            _bodyKitRoot = CreateSocket("VehicleBodyKit", transform);
            if (_handlePivot != null) _handleKitRoot = CreateSocket("HandleKit", _handlePivot);
            if (_frontWheel != null) _frontWheelKitRoot = CreateSocket("FrontWheelKit", _frontWheel);
            if (_rearWheel != null) _rearWheelKitRoot = CreateSocket("RearWheelKit", _rearWheel);

            // Glossy Automotive Clearcoat PBR Materials!
            Material matBody = MakeMat(primaryColor, 0.42f, 0.88f);
            Material matCarbon = MakeMat(new Color(0.08f, 0.09f, 0.12f), 0.48f, 0.78f);
            Material matChrome = MakeMat(new Color(0.88f, 0.91f, 0.96f), 0.95f, 0.92f);
            Material matGold = MakeMat(new Color(1.00f, 0.78f, 0.18f), 0.88f, 0.90f);
            Material matAccent = MakeMat(accentColor, 0.40f, 0.88f);
            Material matGlow = MakeEmissiveMat(accentColor, 2.8f);
            Material matHeadlight = MakeEmissiveMat(new Color(1.0f, 0.98f, 0.88f), 2.8f);
            Material matTailGlow = MakeEmissiveMat(new Color(1.0f, 0.18f, 0.08f), 2.5f);

            switch (style)
            {
                case VehicleBodyStyle.CityBMX:
                    BuildCityBMX(matChrome, matCarbon, matAccent, matHeadlight);
                    break;

                case VehicleBodyStyle.MountainEnduro:
                    ScaleWheels(1.85f, 1.03f);
                    BuildMountainEnduro(matBody, matCarbon, matGold, matAccent, matHeadlight);
                    break;

                case VehicleBodyStyle.AeroTTRacer:
                    ScaleWheels(0.92f, 1.02f);
                    BuildAeroTTRacer(matBody, matCarbon, matAccent, matGlow, matTailGlow);
                    break;

                case VehicleBodyStyle.FatSnowEBike:
                    ScaleWheels(2.60f, 1.08f);
                    BuildFatSnowEBike(matBody, matCarbon, matChrome, matGlow, matHeadlight);
                    break;

                case VehicleBodyStyle.StreetMotorbike:
                    ScaleWheels(3.15f, 1.06f);
                    BuildStreetMotorbike(matBody, matCarbon, matChrome, matAccent, matHeadlight, matTailGlow);
                    break;

                case VehicleBodyStyle.HyperCyberBike:
                    ScaleWheels(2.85f, 1.07f);
                    BuildHyperCyberBike(matBody, matCarbon, matGlow, matAccent);
                    break;
            }
        }

        public void SetShieldVisual(bool active, bool goldenOverclock = false)
        {
            if (active && _shieldDome == null)
            {
                BuildTacticalAegisShieldRig();
            }

            if (_shieldDome != null)
            {
                if (_shieldDome.activeSelf != active)
                {
                    _shieldDome.SetActive(active);
                    if (active)
                    {
                        for (int i = 0; i < _shieldTrails.Length; i++)
                        {
                            if (_shieldTrails[i] != null) _shieldTrails[i].Clear();
                        }
                    }
                }

                if (active)
                {
                    if (goldenOverclock != _shieldWasGolden)
                    {
                        _shieldWasGolden = goldenOverclock;
                        ApplyShieldPalette(goldenOverclock);
                    }

                    float t = Time.time;
                    float dt = Time.deltaTime;

                    // Smooth high-speed orbital rotation for the 3 3D Guardian Wing-Plates!
                    if (_shieldOrbitHub != null)
                    {
                        _shieldOrbitHub.Rotate(Vector3.up, 250f * dt, Space.Self);
                        for (int i = 0; i < _shieldDrones.Length; i++)
                        {
                            if (_shieldDrones[i] == null) continue;
                            float phase = t * 4.8f + i * 2.094f;
                            Vector3 lp = _shieldDrones[i].localPosition;
                            lp.y = 0.06f * Mathf.Sin(phase);
                            _shieldDrones[i].localPosition = lp;
                        }
                    }

                    // Counter-rotating ground vortex ring under the wheels
                    if (_shieldCounterRing != null)
                        _shieldCounterRing.Rotate(Vector3.up, -140f * dt, Space.Self);

                    // Subtle aerodynamic pulse on the front shockwave V-deflector ahead of the front tire
                    if (_shieldFrontPlow != null)
                    {
                        float p = 1.0f + Mathf.Sin(t * 10f) * 0.05f;
                        _shieldFrontPlow.localScale = new Vector3(p, p, 1f + Mathf.Sin(t * 10f) * 0.08f);
                    }
                }
            }
        }

        private void BuildTacticalAegisShieldRig()
        {
            // Zero bubble-gum sphere! Crystal-clear view of rider & bike framed by 3 orbiting 3D Titanium-Chrome Guardian Drones,
            // a grounded road-level vortex ring, and a sleek forward aerodynamic V-deflector plow ahead of the front wheel!
            _shieldDome = new GameObject("PowerupAegisShieldRig");
            _shieldDome.transform.SetParent(transform, false);
            _shieldDome.transform.localPosition = Vector3.zero;

            Material chromeMat = MakeMetal3DMat(
                new Color(0.84f, 0.90f, 0.98f),
                new Color(0.18f, 0.24f, 0.34f),
                0.98f, 0.92f,
                new Color(0.35f, 0.92f, 1.00f), 0.28f);

            Material darkTitaniumMat = MakeMetal3DMat(
                new Color(0.18f, 0.22f, 0.28f),
                new Color(0.06f, 0.08f, 0.12f),
                0.94f, 0.82f,
                new Color(0.24f, 0.86f, 1.00f), 0.22f);

            Material plasmaMat = MakeEmissiveMat(new Color(0.12f, 0.88f, 1.00f), 1.85f);
            var energyRends = new System.Collections.Generic.List<MeshRenderer>(12);

            // 1. Grounded Road-Level Counter-Rotating Vortex Halo (underneath the wheels, never blocking the rider!)
            var groundHub = new GameObject("GroundVortexHalo");
            groundHub.transform.SetParent(_shieldDome.transform, false);
            groundHub.transform.localPosition = new Vector3(0f, -0.34f, 0.04f);
            _shieldCounterRing = groundHub.transform;

            var groundOuter = BikeRunMeshKit.CreateMeshObj("GroundTorus", groundHub.transform, BikeRunMeshKit.GetThinTorusRim(), plasmaMat, castShadows: false);
            groundOuter.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            groundOuter.transform.localScale = new Vector3(0.86f, 1.24f, 0.55f);
            energyRends.Add(groundOuter.GetComponent<MeshRenderer>());

            var groundInner = BikeRunMeshKit.CreateMeshObj("GroundChromeTrim", groundHub.transform, BikeRunMeshKit.GetThinTorusRim(), chromeMat, castShadows: false);
            groundInner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            groundInner.transform.localScale = new Vector3(0.72f, 1.06f, 0.45f);

            // 2. 3 Orbiting 3D Armored Guardian Wing-Drones + Crisp Short Aerodynamic Ribbon Trails!
            var orbitGo = new GameObject("OrbitingGuardianDrones");
            orbitGo.transform.SetParent(_shieldDome.transform, false);
            orbitGo.transform.localPosition = new Vector3(0f, 0.34f, 0.05f);
            // Slight forward aero rake matching the bike's sprint posture
            orbitGo.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
            _shieldOrbitHub = orbitGo.transform;

            if (_particleShader == null) _particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (_particleShader == null) _particleShader = Shader.Find("Sprites/Default");
            Texture2D streakTex = BikeRunBikeController.CreateWindStreakTexture(64, 16);

            const float orbitRadius = 0.96f;
            for (int i = 0; i < 3; i++)
            {
                float angRad = (i * 120f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(angRad) * orbitRadius, 0f, Mathf.Sin(angRad) * orbitRadius);
                Vector3 tangent = new Vector3(-Mathf.Sin(angRad), 0f, Mathf.Cos(angRad));

                var drone = new GameObject($"AegisWingDrone_{i}");
                drone.transform.SetParent(_shieldOrbitHub, false);
                drone.transform.localPosition = pos;
                drone.transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up) * Quaternion.Euler(0f, 0f, -24f);
                _shieldDrones[i] = drone.transform;

                // Sculpted 3D Brushed-Chrome Aero Buckler Shell + Dark Titanium Core + Beveled Plasma Fin!
                var buckler = BikeRunMeshKit.CreateMeshObj("BucklerShell3D", drone.transform, BikeRunMeshKit.GetAeroFairing(), chromeMat, castShadows: true);
                buckler.transform.localScale = new Vector3(0.20f, 0.26f, 0.56f);

                var core = BikeRunMeshKit.CreateMeshObj("BucklerCore3D", drone.transform, BikeRunMeshKit.GetHexCrate(), darkTitaniumMat, castShadows: false);
                core.transform.localPosition = new Vector3(0.03f, 0f, 0f);
                core.transform.localScale = new Vector3(0.14f, 0.18f, 0.28f);

                var fin = BikeRunMeshKit.CreateMeshObj("BucklerPlasmaChevron", drone.transform, BikeRunMeshKit.GetChevronArrow(), plasmaMat, castShadows: false);
                fin.transform.localPosition = new Vector3(0.055f, 0f, 0.02f);
                fin.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                fin.transform.localScale = new Vector3(0.22f, 0.35f, 0.28f);
                energyRends.Add(fin.GetComponent<MeshRenderer>());

                // Short sleek plasma wake ribbon behind each orbiting 3D wing-plate
                var trailGo = new GameObject("DroneRibbonTrail");
                trailGo.transform.SetParent(drone.transform, false);
                trailGo.transform.localPosition = new Vector3(0f, 0f, -0.22f);
                var tr = trailGo.AddComponent<TrailRenderer>();
                tr.time = 0.16f;
                tr.startWidth = 0.14f;
                tr.endWidth = 0.0f;
                tr.minVertexDistance = 0.06f;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (_particleShader != null)
                {
                    var tm = new Material(_particleShader);
                    tm.SetFloat("_Surface", 1f);
                    tm.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    tm.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); // Additive crisp light ribbon!
                    tm.SetInt("_ZWrite", 0);
                    tm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    tm.renderQueue = 3000;
                    tm.SetColor("_BaseColor", Color.white);
                    if (streakTex != null)
                    {
                        tm.SetTexture("_BaseMap", streakTex);
                        tm.mainTexture = streakTex;
                    }
                    tr.material = tm;
                }
                _shieldTrails[i] = tr;
            }

            // 3. Forward Aerodynamic Ram-Deflector V-Plow right ahead of the front tire!
            var plowGo = new GameObject("FrontAeroRamDeflector");
            plowGo.transform.SetParent(_shieldDome.transform, false);
            plowGo.transform.localPosition = new Vector3(0f, 0.18f, 1.08f);
            _shieldFrontPlow = plowGo.transform;

            var plowMetal = BikeRunMeshKit.CreateMeshObj("PlowChromeWing", plowGo.transform, BikeRunMeshKit.GetChevronArrow(), chromeMat, castShadows: true);
            plowMetal.transform.localRotation = Quaternion.Euler(68f, 0f, 0f);
            plowMetal.transform.localScale = new Vector3(0.62f, 0.85f, 0.56f);

            var plowEdge = BikeRunMeshKit.CreateMeshObj("PlowPlasmaEdge", plowGo.transform, BikeRunMeshKit.GetChevronArrow(), plasmaMat, castShadows: false);
            plowEdge.transform.localPosition = new Vector3(0f, 0.02f, 0.07f);
            plowEdge.transform.localRotation = Quaternion.Euler(68f, 0f, 0f);
            plowEdge.transform.localScale = new Vector3(0.54f, 0.65f, 0.46f);
            energyRends.Add(plowEdge.GetComponent<MeshRenderer>());

            _shieldEnergyRenderers = energyRends.ToArray();
            _shieldWasGolden = false;
            ApplyShieldPalette(false);
        }

        private void ApplyShieldPalette(bool golden)
        {
            Color mainCol = golden ? new Color(1.00f, 0.80f, 0.16f) : new Color(0.12f, 0.88f, 1.00f);
            Color hdrCol = mainCol * (golden ? 2.0f : 1.85f);

            if (_shieldEnergyRenderers != null)
            {
                var block = new MaterialPropertyBlock();
                for (int i = 0; i < _shieldEnergyRenderers.Length; i++)
                {
                    var r = _shieldEnergyRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor("_BaseColor", mainCol);
                    block.SetColor("_Color", mainCol);
                    block.SetColor("_EmissionColor", hdrCol);
                    r.SetPropertyBlock(block);
                }
            }

            for (int i = 0; i < _shieldTrails.Length; i++)
            {
                var tr = _shieldTrails[i];
                if (tr == null) continue;
                tr.startColor = new Color(mainCol.r, mainCol.g, mainCol.b, 0.85f);
                tr.endColor = new Color(mainCol.r, mainCol.g, mainCol.b, 0.0f);
            }
        }

        public void SetFeverVisual(bool active)
        {
            if (active && _feverAura == null)
            {
                _feverAura = new GameObject("FeverUnderglow");
                _feverAura.transform.SetParent(transform, false);
                var strip = AddPart(_feverAura.transform, PrimitiveType.Cube, new Vector3(0f, -0.32f, 0.0f), Vector3.zero, new Vector3(0.55f, 0.04f, 1.65f),
                    MakeEmissiveMat(new Color(1.0f, 0.78f, 0.10f), 3.0f));
                strip.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (_feverAura != null)
                _feverAura.SetActive(active);
        }

        // =========================================================================
        // 1. CITY BMX — Agile street stunt bike
        // =========================================================================
        private void BuildCityBMX(Material matChrome, Material matCarbon, Material matAccent, Material matLight)
        {
            // Rear stunt axle pegs
            AddPart(_bodyKitRoot, PrimitiveType.Cylinder, new Vector3(-0.20f, -0.14f, -0.56f), new Vector3(0f, 0f, 90f), new Vector3(0.05f, 0.11f, 0.05f), matChrome);
            AddPart(_bodyKitRoot, PrimitiveType.Cylinder, new Vector3(0.20f, -0.14f, -0.56f), new Vector3(0f, 0f, 90f), new Vector3(0.05f, 0.11f, 0.05f), matChrome);

            // Compact urban LED headlight on handlebar
            if (_handleKitRoot != null)
            {
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0.07f), new Vector3(90f, 0f, 0f), new Vector3(0.09f, 0.06f, 0.09f), matCarbon);
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0.11f), new Vector3(90f, 0f, 0f), new Vector3(0.07f, 0.015f, 0.07f), matLight);
            }
            // Frame accent stripe bag
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.34f, -0.02f), new Vector3(-12f, 0f, 0f), new Vector3(0.09f, 0.14f, 0.38f), matAccent);
        }

        // =========================================================================
        // 2. TRAIL ENDURO — Downhill Mountain Bike (Fat Knobby Tires + Gold Forks + Fenders)
        // =========================================================================
        private void BuildMountainEnduro(Material matBody, Material matCarbon, Material matGold, Material matAccent, Material matLight)
        {
            // Rear high-clearance dirt mudguard fender + reinforced trail rack
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.34f, -0.62f), new Vector3(-18f, 0f, 0f), new Vector3(0.18f, 0.04f, 0.56f), matCarbon);
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.28f, -0.66f), new Vector3(-18f, 0f, 0f), new Vector3(0.14f, 0.03f, 0.42f), matAccent);
            // Mid-frame coil shock absorber (gold!)
            AddPart(_bodyKitRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.24f, -0.14f), new Vector3(52f, 0f, 0f), new Vector3(0.075f, 0.18f, 0.075f), matGold);
            // Rugged under-frame skid plate
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.12f), new Vector3(44f, 0f, 0f), new Vector3(0.15f, 0.05f, 0.55f), matCarbon);

            // Beefy gold inverted dual suspension fork + front mudguard + off-road LED bar
            if (_handleKitRoot != null)
            {
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(-0.11f, -0.22f, 0.04f), new Vector3(-16f, 0f, 0f), new Vector3(0.055f, 0.34f, 0.055f), matGold);
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(0.11f, -0.22f, 0.04f), new Vector3(-16f, 0f, 0f), new Vector3(0.055f, 0.34f, 0.055f), matGold);
                // Front motocross dirt fender
                AddPart(_handleKitRoot, PrimitiveType.Cube, new Vector3(0f, -0.14f, 0.20f), new Vector3(14f, 0f, 0f), new Vector3(0.18f, 0.04f, 0.44f), matBody);
                // Off-road LED light bar
                AddPart(_handleKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.19f, 0.09f), Vector3.zero, new Vector3(0.26f, 0.07f, 0.08f), matCarbon);
                AddPart(_handleKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.19f, 0.135f), Vector3.zero, new Vector3(0.22f, 0.045f, 0.02f), matLight);
            }
        }

        // =========================================================================
        // 3. AERO TT RACER — Carbon Disc Wheels + Sleek Front Fairing + Tri-Bars
        // =========================================================================
        private void BuildAeroTTRacer(Material matBody, Material matCarbon, Material matAccent, Material matGlow, Material matTailGlow)
        {
            // Solid aerodynamic carbon-fiber disc wheel covers on BOTH wheels!
            if (_frontWheelKitRoot != null)
            {
                AddPart(_frontWheelKitRoot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.56f, 0.025f, 0.56f), matCarbon);
                AddPart(_frontWheelKitRoot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.42f, 0.032f, 0.42f), matAccent);
            }
            if (_rearWheelKitRoot != null)
            {
                AddPart(_rearWheelKitRoot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.58f, 0.025f, 0.58f), matCarbon);
                AddPart(_rearWheelKitRoot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.44f, 0.032f, 0.44f), matBody);
            }

            // Sculpted aero frame infill blade (deep-section time-trial carbon monocoque!)
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0.02f), new Vector3(-6f, 0f, 0f), new Vector3(0.08f, 0.28f, 0.72f), matBody);
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.36f, -0.36f), new Vector3(-14f, 0f, 0f), new Vector3(0.10f, 0.08f, 0.34f), matCarbon);
            // Red aero tail strip light
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.40f, -0.56f), Vector3.zero, new Vector3(0.05f, 0.14f, 0.04f), matTailGlow);

            // Pointed aerodynamic front nose fairing & forward tri-bars on Handlepivot
            if (_handleKitRoot != null)
            {
                AddMeshPart(_handleKitRoot, BikeRunMeshKit.GetAeroFairing(), new Vector3(0f, 0.10f, 0.20f), new Vector3(12f, 0f, 0f), new Vector3(0.42f, 0.38f, 0.68f), matBody);
                AddPart(_handleKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.17f, 0.16f), new Vector3(-24f, 0f, 0f), new Vector3(0.18f, 0.03f, 0.30f), matGlow);
                // Forward aero tri-bars
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(-0.08f, 0.20f, 0.22f), new Vector3(84f, 0f, 0f), new Vector3(0.025f, 0.18f, 0.025f), matCarbon);
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(0.08f, 0.20f, 0.22f), new Vector3(84f, 0f, 0f), new Vector3(0.025f, 0.18f, 0.025f), matCarbon);
            }
        }

        // =========================================================================
        // 4. SNOW TRACKER — Arctic Fat-Tire E-Cross Bike (Massive Tires + Battery + Frost Rims)
        // =========================================================================
        private void BuildFatSnowEBike(Material matBody, Material matCarbon, Material matChrome, Material matGlow, Material matLight)
        {
            // Silky Smooth Glowing Ice-Blue Neon Torus Rim Rings on massive fat tires!
            if (_frontWheelKitRoot != null)
            {
                AddMeshPart(_frontWheelKitRoot, BikeRunMeshKit.GetThinTorusRim(), new Vector3(-0.04f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.25f, matGlow);
                AddMeshPart(_frontWheelKitRoot, BikeRunMeshKit.GetThinTorusRim(), new Vector3(0.04f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.25f, matGlow);
            }
            if (_rearWheelKitRoot != null)
            {
                AddMeshPart(_rearWheelKitRoot, BikeRunMeshKit.GetThinTorusRim(), new Vector3(-0.04f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.25f, matGlow);
                AddMeshPart(_rearWheelKitRoot, BikeRunMeshKit.GetThinTorusRim(), new Vector3(0.04f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.25f, matGlow);
            }

            // Chunky Dual E-Bike Lithium Battery Pack in frame triangle + glowing charge bar
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.06f), new Vector3(36f, 0f, 0f), new Vector3(0.22f, 0.18f, 0.54f), matCarbon);
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.20f, 0.07f), new Vector3(36f, 0f, 0f), new Vector3(0.24f, 0.045f, 0.44f), matGlow);
            // Heavy arctic rear snow fender + cargo rack
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.36f, -0.58f), new Vector3(-10f, 0f, 0f), new Vector3(0.28f, 0.05f, 0.56f), matBody);

            // Wide front snow deflector shield + twin bright fog lamps
            if (_handleKitRoot != null)
            {
                AddPart(_handleKitRoot, PrimitiveType.Cube, new Vector3(0f, 0.16f, 0.14f), new Vector3(-22f, 0f, 0f), new Vector3(0.36f, 0.28f, 0.04f), matBody);
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(-0.12f, 0.10f, 0.19f), new Vector3(90f, 0f, 0f), new Vector3(0.11f, 0.05f, 0.11f), matLight);
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(0.12f, 0.10f, 0.19f), new Vector3(90f, 0f, 0f), new Vector3(0.11f, 0.05f, 0.11f), matLight);
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(-0.13f, -0.22f, 0.04f), new Vector3(-15f, 0f, 0f), new Vector3(0.06f, 0.34f, 0.06f), matChrome);
                AddPart(_handleKitRoot, PrimitiveType.Cylinder, new Vector3(0.13f, -0.22f, 0.04f), new Vector3(-15f, 0f, 0f), new Vector3(0.06f, 0.34f, 0.06f), matChrome);
            }
        }

        // =========================================================================
        // 5. STREET MOTO — Muscular Naked Streetfighter Superbike!
        // =========================================================================
        // =========================================================================
        // 5. STREET MOTO — Real 3D Imported Motorcycle Bodywork + Dual Exhausts!
        // =========================================================================
        private void BuildStreetMotorbike(Material matBody, Material matCarbon, Material matChrome, Material matAccent, Material matLight, Material matTailGlow)
        {
            if (SharedMotorcyclePrefab != null)
            {
                // Mount REAL 3D Motorcycle Mesh Shell cleanly onto the frame!
                GameObject motoShell = Instantiate(SharedMotorcyclePrefab, _bodyKitRoot);
                motoShell.name = "Real3DMotorcycleShell";
                NormalizeAndAlignImportedShell(motoShell, targetLength: 1.72f, localOffset: new Vector3(0f, -0.38f, 0.02f), primaryTint: matBody.GetColor("_BaseColor"));
            }
            else
            {
                AddMeshPart(_bodyKitRoot, BikeRunMeshKit.GetAeroFairing(), new Vector3(0f, 0.43f, 0.16f), new Vector3(14f, 0f, 0f), new Vector3(0.84f, 0.68f, 0.88f), matBody);
                AddMeshPart(_bodyKitRoot, BikeRunMeshKit.GetAeroFairing(), new Vector3(0f, -0.13f, 0.12f), new Vector3(-6f, 0f, 0f), new Vector3(0.66f, 0.36f, 0.82f), matBody);
            }

            // Dual Angled Chrome Exhaust Mufflers + Glowing Tips!
            AddPart(_bodyKitRoot, PrimitiveType.Cylinder, new Vector3(-0.24f, 0.05f, -0.52f), new Vector3(72f, -6f, 0f), new Vector3(0.10f, 0.36f, 0.10f), matChrome);
            AddPart(_bodyKitRoot, PrimitiveType.Cylinder, new Vector3(0.24f, 0.05f, -0.52f), new Vector3(72f, 6f, 0f), new Vector3(0.10f, 0.36f, 0.10f), matChrome);
            AddPart(_bodyKitRoot, PrimitiveType.Cylinder, new Vector3(-0.27f, 0.15f, -0.85f), new Vector3(72f, -6f, 0f), new Vector3(0.08f, 0.03f, 0.08f), matTailGlow);
            AddPart(_bodyKitRoot, PrimitiveType.Cylinder, new Vector3(0.27f, 0.15f, -0.85f), new Vector3(72f, 6f, 0f), new Vector3(0.08f, 0.03f, 0.08f), matTailGlow);
        }

        // =========================================================================
        // 6. HYPER CYBER-BIKE — Real 3D Sci-Fi Jet-Speeder Body + Glowing Tron Torus Wheels!
        // =========================================================================
        private void BuildHyperCyberBike(Material matBody, Material matCarbon, Material matGlow, Material matAccent)
        {
            // True Smooth Glowing Tron-Style Neon Torus Energy Wheels!
            if (_frontWheelKitRoot != null)
            {
                AddMeshPart(_frontWheelKitRoot, BikeRunMeshKit.GetTorusRing(), new Vector3(-0.045f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.28f, matGlow);
                AddMeshPart(_frontWheelKitRoot, BikeRunMeshKit.GetTorusRing(), new Vector3(0.045f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.28f, matGlow);
            }
            if (_rearWheelKitRoot != null)
            {
                AddMeshPart(_rearWheelKitRoot, BikeRunMeshKit.GetTorusRing(), new Vector3(-0.045f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.29f, matGlow);
                AddMeshPart(_rearWheelKitRoot, BikeRunMeshKit.GetTorusRing(), new Vector3(0.045f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.29f, matGlow);
            }

            if (SharedCyberSpeederPrefab != null)
            {
                // Mount REAL 3D Sci-Fi Jet Speeder Fuselage cleanly around the rider!
                GameObject cyberShell = Instantiate(SharedCyberSpeederPrefab, _bodyKitRoot);
                cyberShell.name = "Real3DCyberSpeederShell";
                NormalizeAndAlignImportedShell(cyberShell, targetLength: 2.05f, localOffset: new Vector3(0f, -0.10f, 0.05f), primaryTint: Color.white);
            }
            else
            {
                AddMeshPart(_bodyKitRoot, BikeRunMeshKit.GetAeroFairing(), new Vector3(0f, 0.34f, 0.16f), new Vector3(12f, 0f, 0f), new Vector3(0.88f, 0.68f, 1.15f), matBody);
            }

            // Neon ground underglow bar + Twin Plasma Thruster Cores!
            AddPart(_bodyKitRoot, PrimitiveType.Cube, new Vector3(0f, -0.20f, 0.02f), Vector3.zero, new Vector3(0.32f, 0.04f, 1.05f), matGlow);
            AddMeshPart(_bodyKitRoot, BikeRunMeshKit.GetThinTorusRim(), new Vector3(-0.22f, 0.34f, -0.92f), Vector3.zero, Vector3.one * 0.16f, matGlow);
            AddMeshPart(_bodyKitRoot, BikeRunMeshKit.GetThinTorusRim(), new Vector3(0.22f, 0.34f, -0.92f), Vector3.zero, Vector3.one * 0.16f, matGlow);
        }

        private void NormalizeAndAlignImportedShell(GameObject shell, float targetLength, Vector3 localOffset, Color primaryTint)
        {
            foreach (var c in shell.GetComponentsInChildren<Collider>(true))
                Destroy(c);

            shell.transform.localPosition = Vector3.zero;
            shell.transform.localRotation = Quaternion.identity;
            shell.transform.localScale = Vector3.one;

            var rends = shell.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxHorizontal = Mathf.Max(b.size.z, b.size.x, 0.25f);
                // If model faces +X instead of +Z, rotate 90 deg
                if (b.size.x > b.size.z * 1.35f)
                    shell.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                float scale = Mathf.Clamp(targetLength / maxHorizontal, 0.15f, 8.0f);
                shell.transform.localScale = Vector3.one * scale;
            }
            shell.transform.localPosition = localOffset;
        }

        private void ScaleWheels(float widthMult, float diamMult)
        {
            if (_frontWheel != null)
                _frontWheel.localScale = new Vector3(_baseFrontScale.x * widthMult, _baseFrontScale.y * diamMult, _baseFrontScale.z * diamMult);
            if (_rearWheel != null)
                _rearWheel.localScale = new Vector3(_baseRearScale.x * widthMult, _baseRearScale.y * diamMult, _baseRearScale.z * diamMult);
        }

        private static Transform CreateSocket(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void ClearKit(ref Transform root)
        {
            if (root != null)
            {
                Destroy(root.gameObject);
                root = null;
            }
        }

        private static GameObject AddMeshPart(Transform parent, Mesh mesh, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = BikeRunMeshKit.CreateMeshObj("KitPart", parent, mesh, mat, castShadows: true);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            return go;
        }

        private static GameObject AddPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            DestroyCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        private static void DestroyCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }

        private static Shader GetLitShader()
        {
            if (_litShader == null) _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Standard");
            return _litShader;
        }

        private static Material MakeMetal3DMat(Color baseCol, Color shadowCol, float metallic, float smoothness, Color rimCol, float rimStrength)
        {
            if (_metal3DShader == null) _metal3DShader = Shader.Find("BikeRun/PbrMetallic3D");
            if (_metal3DShader == null) _metal3DShader = GetLitShader();
            var m = new Material(_metal3DShader);
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_ShadowTint", shadowCol);
            m.SetColor("_SpecTint", Color.Lerp(baseCol, Color.white, 0.65f));
            m.SetColor("_RimColor", rimCol);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_EnvReflect", 1.45f);
            m.SetFloat("_BrushStrength", 0.10f);
            m.SetFloat("_RimStrength", rimStrength);
            m.SetFloat("_EmissionBoost", 0f);
            return m;
        }

        private static Material MakeMat(Color c, float metallic, float smoothness)
        {
            var m = new Material(GetLitShader());
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static Material MakeEmissiveMat(Color c, float intensity)
        {
            var m = MakeMat(c, 0.1f, 0.9f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            return m;
        }

        private static Material MakeTransparentGlowMat(Color baseCol, Color emission)
        {
            var m = new Material(GetLitShader());
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_Color", baseCol);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            return m;
        }

        private static Transform FindDeepChild(Transform root, string targetName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t;
            }
            return null;
        }
    }
}
