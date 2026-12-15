using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    public enum BikeRunTerrainType
    {
        Asphalt = 0,
        GravelDirt = 1,
        DesertSand = 2,
        SnowIce = 3,
        WoodRamp = 4,
        MudHazard = 5
    }

    public struct TerrainPhysicsProfile
    {
        public string DisplayName;
        public float SpeedMultiplier;
        public float GripMultiplier;      // Affects lateral responsiveness & drift slip
        public float DragMultiplier;
        public Color UiAccentColor;
    }

    public struct TrackSample
    {
        public float Distance;
        public Vector3 Position;
        public Vector3 Forward;
        public Vector3 Right;
        public Vector3 Up;
        public float BankAngleDeg;
        public float Curvature;           // Signed horizontal curvature (rad/m): + right turn, - left turn
        public float SlopePitchDeg;       // Pitch angle of road surface
        public BikeRunTerrainType Terrain;
        public bool IsRampLip;
    }

    /// <summary>
    /// Arc-length parameterized 3D Curved Track Spline inspired by SebLague/Path-Creator (VertexPath)
    /// and Alan-Baylis/Unity-Road-Generator (Catmull-Rom).
    /// Supports winding S-curves, banked corners, rolling hills, smooth stunt jump ramps,
    /// and per-segment terrain physics conditions (Asphalt, Gravel, Sand, Snow/Ice, Wood, Mud).
    /// </summary>
    public class BikeRunSplineTrack
    {
        public readonly List<TrackSample> Samples = new List<TrackSample>();
        public readonly List<RampFeature> Ramps = new List<RampFeature>();

        public float TotalLength { get; private set; }
        public float FinishDistance { get; private set; }
        public float SampleSpacing { get; private set; } = 1.25f;

        public static TerrainPhysicsProfile GetTerrainProfile(BikeRunTerrainType terrain)
        {
            switch (terrain)
            {
                case BikeRunTerrainType.GravelDirt:
                    return new TerrainPhysicsProfile
                    {
                        DisplayName = BikeRunLocalization.Tr("ĐƯỜNG SỎI", "GRAVEL"),
                        SpeedMultiplier = 0.94f,
                        GripMultiplier = 0.84f,
                        DragMultiplier = 1.10f,
                        UiAccentColor = new Color(0.68f, 0.54f, 0.36f)
                    };
                case BikeRunTerrainType.DesertSand:
                    return new TerrainPhysicsProfile
                    {
                        DisplayName = BikeRunLocalization.Tr("CÁT SA MẠC", "DESERT SAND"),
                        SpeedMultiplier = 0.89f,
                        GripMultiplier = 0.74f,
                        DragMultiplier = 1.22f,
                        UiAccentColor = new Color(0.95f, 0.72f, 0.30f)
                    };
                case BikeRunTerrainType.SnowIce:
                    return new TerrainPhysicsProfile
                    {
                        DisplayName = BikeRunLocalization.Tr("BĂNG TUYẾT", "SNOW & ICE"),
                        SpeedMultiplier = 0.96f,
                        GripMultiplier = 0.52f, // Slippery carving drift!
                        DragMultiplier = 0.85f,
                        UiAccentColor = new Color(0.55f, 0.88f, 1.00f)
                    };
                case BikeRunTerrainType.WoodRamp:
                    return new TerrainPhysicsProfile
                    {
                        DisplayName = BikeRunLocalization.Tr("DỐC PHÓNG", "AERO RAMP"),
                        SpeedMultiplier = 1.06f,
                        GripMultiplier = 0.95f,
                        DragMultiplier = 0.92f,
                        UiAccentColor = new Color(0.94f, 0.60f, 0.24f)
                    };
                case BikeRunTerrainType.MudHazard:
                    return new TerrainPhysicsProfile
                    {
                        DisplayName = BikeRunLocalization.Tr("BÙN LẦY", "MUD HAZARD"),
                        SpeedMultiplier = 0.68f,
                        GripMultiplier = 0.45f,
                        DragMultiplier = 1.75f,
                        UiAccentColor = new Color(0.52f, 0.36f, 0.20f)
                    };
                default:
                    return new TerrainPhysicsProfile
                    {
                        DisplayName = BikeRunLocalization.Tr("NHỰA ĐƯỜNG", "ASPHALT"),
                        SpeedMultiplier = 1.00f,
                        GripMultiplier = 1.00f,
                        DragMultiplier = 1.00f,
                        UiAccentColor = new Color(0.20f, 0.84f, 0.62f)
                    };
            }
        }

        public static BikeRunTerrainType GetDefaultTerrainForBiome(BikeRunBiome biome)
        {
            switch (biome)
            {
                case BikeRunBiome.MountainPineForest:
                case BikeRunBiome.MedievalCastleKingdom:
                case BikeRunBiome.HauntedGraveyardHollow:
                    return BikeRunTerrainType.GravelDirt;
                case BikeRunBiome.DesertCanyonRally:
                case BikeRunBiome.PirateIslandLagoon:
                case BikeRunBiome.TropicalCoastalCliff:
                    return BikeRunTerrainType.DesertSand;
                case BikeRunBiome.SnowyAlpinePeak:
                    return BikeRunTerrainType.SnowIce;
                default:
                    return BikeRunTerrainType.Asphalt;
            }
        }

        public void Generate(BikeRunLevelData level, float spacing = 1.25f)
        {
            Samples.Clear();
            Ramps.Clear();
            SampleSpacing = Mathf.Max(0.5f, spacing);

            TotalLength = level.TrackLength;
            FinishDistance = TotalLength - 32f;

            var rng = new System.Random(level.LevelNumber * 7919 + (int)level.Biome * 1237 + 51);
            BikeRunTerrainType baseTerrain = GetDefaultTerrainForBiome(level.Biome);

            // 1. Plan Stunt Jump Ramps along arc-length distance (generous spacing for smooth recovery!)
            float usableStart = 65f;
            float usableEnd = FinishDistance - 65f;
            int rampCount = Mathf.Clamp(level.RampCount, 7, 28);
            float rampSpacing = (usableEnd - usableStart) / rampCount;

            for (int i = 0; i < rampCount; i++)
            {
                float segStart = usableStart + i * rampSpacing;
                bool isMega = (i % 2 == 1)
                    || (level.Biome == BikeRunBiome.GoldenRooftopSkypark)
                    || (level.Biome == BikeRunBiome.CarnivalCoasterPark)
                    || (level.Biome == BikeRunBiome.LunarSpaceStation);
                float riseLen = isMega ? 18.0f : 15.0f;
                float landLen = isMega ? 26.0f : 20.0f;
                float height = isMega
                    ? Mathf.Lerp(4.4f, 6.0f, (float)rng.NextDouble())
                    : Mathf.Lerp(2.8f, 3.8f, (float)rng.NextDouble());

                float startS = segStart + Mathf.Lerp(4f, Mathf.Max(4.5f, rampSpacing - riseLen - landLen - 6f), 0.35f);
                float peakS = startS + riseLen;
                float endS = Mathf.Min(peakS + landLen, usableEnd);

                if (endS > peakS + 8f)
                {
                    Ramps.Add(new RampFeature
                    {
                        StartZ = startS,
                        PeakZ = peakS,
                        EndZ = endS,
                        Height = height,
                        IsMegaJump = isMega
                    });
                }
            }

            // 2. Build wide, graceful, sweeping 3D Catmull-Rom curves (48m segments — smooth scenic arcs, NO sharp zig-zags!)
            float ctrlStepLen = 48f;
            int ctrlCount = Mathf.CeilToInt(TotalLength / ctrlStepLen) + 4;
            var ctrlPts = new List<Vector3>(ctrlCount);

            Vector3 cursor = new Vector3(0f, 0f, -20f);
            float headingRad = 0f;
            float elev = 0f;

            // Dramatic Asphalt 9 / Descenders rollercoaster elevation & sweeping banked curves!
            float maxTurnStepRad = (level.Biome == BikeRunBiome.MountainPineForest || level.Biome == BikeRunBiome.SnowyAlpinePeak || level.Biome == BikeRunBiome.HauntedGraveyardHollow)
                ? 0.36f
                : (level.Biome == BikeRunBiome.DesertCanyonRally || level.Biome == BikeRunBiome.PirateIslandLagoon || level.Biome == BikeRunBiome.MedievalCastleKingdom ? 0.32f : 0.27f);
            float elevAmp = (level.Biome == BikeRunBiome.CarnivalCoasterPark || level.Biome == BikeRunBiome.MountainPineForest || level.Biome == BikeRunBiome.SnowyAlpinePeak)
                ? 12.2f
                : (level.Biome == BikeRunBiome.GoldenRooftopSkypark || level.Biome == BikeRunBiome.LunarSpaceStation ? 10.2f : 8.0f);

            float curveWaveSign = (level.LevelNumber % 2 == 0) ? 1f : -1f;

            for (int i = 0; i < ctrlCount; i++)
            {
                ctrlPts.Add(cursor);

                if (i >= 2 && i < ctrlCount - 2)
                {
                    if (i % 3 == 0)
                        curveWaveSign = -curveWaveSign;

                    float turnAmt = curveWaveSign * Mathf.Lerp(maxTurnStepRad * 0.45f, maxTurnStepRad, (float)rng.NextDouble());
                    headingRad = Mathf.Clamp(headingRad + turnAmt, -0.98f, 0.98f);

                    // Crest climbs followed by thrilling steep downhill plunges!
                    float wave = Mathf.Sin(i * 0.72f + level.LevelNumber * 1.1f);
                    float slopeDelta = wave * elevAmp;
                    elev = Mathf.Clamp(elev + slopeDelta * 0.55f, -14f, 26f);
                }
                else if (i >= ctrlCount - 2)
                {
                    headingRad *= 0.35f;
                }

                Vector3 dir = new Vector3(Mathf.Sin(headingRad), 0f, Mathf.Cos(headingRad));
                cursor = new Vector3(cursor.x + dir.x * ctrlStepLen, elev, cursor.z + dir.z * ctrlStepLen);
            }

            // 3. Oversample Catmull-Rom curve & re-parameterize uniformly by arc length (exact VertexPath method!)
            var densePts = new List<Vector3>(ctrlCount * 24);
            for (int i = 0; i < ctrlPts.Count - 1; i++)
            {
                Vector3 p0 = ctrlPts[Mathf.Max(0, i - 1)];
                Vector3 p1 = ctrlPts[i];
                Vector3 p2 = ctrlPts[i + 1];
                Vector3 p3 = ctrlPts[Mathf.Min(ctrlPts.Count - 1, i + 2)];

                int sub = 24;
                for (int j = 0; j < sub; j++)
                {
                    float t = j / (float)sub;
                    densePts.Add(EvalCatmullRom(p0, p1, p2, p3, t));
                }
            }
            densePts.Add(ctrlPts[ctrlPts.Count - 1]);

            // Walk densePts at exact SampleSpacing intervals starting from s = -20m (so s = 0 is the exact start line!)
            var rawPositions = new List<Vector3>();
            var rawDistances = new List<float>();

            float accum = -20f;
            float nextSampleS = -20f;
            Vector3 prev = densePts[0];

            rawPositions.Add(prev);
            rawDistances.Add(nextSampleS);
            nextSampleS += SampleSpacing;

            for (int i = 1; i < densePts.Count && nextSampleS <= TotalLength + 34f; i++)
            {
                Vector3 cur = densePts[i];
                float seg = Vector3.Distance(prev, cur);
                if (seg < 0.0001f) continue;

                while (accum + seg >= nextSampleS && nextSampleS <= TotalLength + 34f)
                {
                    float frac = (nextSampleS - accum) / seg;
                    Vector3 pos = Vector3.Lerp(prev, cur, frac);
                    // Overlay stunt jump ramp elevation smoothly onto the curved spline!
                    pos.y += EvaluateRampHeightOffset(nextSampleS);
                    rawPositions.Add(pos);
                    rawDistances.Add(nextSampleS);
                    nextSampleS += SampleSpacing;
                }

                accum += seg;
                prev = cur;
            }

            // 4. Compute Smooth Tangents, Curvature, Banked Corner Roll Angles, and Terrain Types!
            int count = rawPositions.Count;
            for (int i = 0; i < count; i++)
            {
                float s = rawDistances[i];
                Vector3 pPrev = rawPositions[Mathf.Max(0, i - 1)];
                Vector3 pNext = rawPositions[Mathf.Min(count - 1, i + 1)];
                Vector3 fwd = (pNext - pPrev).normalized;
                if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;

                // Horizontal curvature (signed): + right turn, - left turn
                Vector3 pPrev2 = rawPositions[Mathf.Max(0, i - 3)];
                Vector3 pCur = rawPositions[i];
                Vector3 pNext2 = rawPositions[Mathf.Min(count - 1, i + 3)];
                Vector3 d1 = new Vector3(pCur.x - pPrev2.x, 0f, pCur.z - pPrev2.z).normalized;
                Vector3 d2 = new Vector3(pNext2.x - pCur.x, 0f, pNext2.z - pCur.z).normalized;
                float signedTurnDeg = (d1.sqrMagnitude > 0.01f && d2.sqrMagnitude > 0.01f)
                    ? Vector3.SignedAngle(d1, d2, Vector3.up)
                    : 0f;
                float curvature = (signedTurnDeg * Mathf.Deg2Rad) / Mathf.Max(1f, SampleSpacing * 6f);

                // Bank road inward into turns (up to 16 deg — feels AWESOME carving curves!)
                bool onRamp = IsOnRamp(s, out bool isRampLip);
                float bankDeg = onRamp ? 0f : Mathf.Clamp(-signedTurnDeg * 0.55f, -15f, 15f);

                Vector3 flatRight = Vector3.Cross(Vector3.up, fwd).normalized;
                if (flatRight.sqrMagnitude < 0.0001f) flatRight = Vector3.right;
                Vector3 baseUp = Vector3.Cross(fwd, flatRight).normalized;

                Quaternion bankRot = Quaternion.AngleAxis(bankDeg, fwd);
                Vector3 right = (bankRot * flatRight).normalized;
                Vector3 up = (bankRot * baseUp).normalized;

                float slopePitch = -Mathf.Asin(Mathf.Clamp(fwd.y, -0.95f, 0.95f)) * Mathf.Rad2Deg;

                // Assign terrain condition per segment
                BikeRunTerrainType terrain = baseTerrain;
                if (onRamp)
                {
                    terrain = BikeRunTerrainType.WoodRamp;
                }
                else if ((level.Biome == BikeRunBiome.MountainPineForest || level.Biome == BikeRunBiome.HauntedGraveyardHollow) && Mathf.Sin(s * 0.045f) > 0.72f && s > 40f)
                {
                    terrain = BikeRunTerrainType.MudHazard;
                }
                else if ((level.Biome == BikeRunBiome.SunnySkateCity || level.Biome == BikeRunBiome.IndustrialFoundryDock) && Mathf.Sin(s * 0.035f) > 0.75f && s > 55f)
                {
                    terrain = BikeRunTerrainType.GravelDirt;
                }

                Samples.Add(new TrackSample
                {
                    Distance = s,
                    Position = rawPositions[i],
                    Forward = fwd,
                    Right = right,
                    Up = up,
                    BankAngleDeg = bankDeg,
                    Curvature = curvature,
                    SlopePitchDeg = slopePitch,
                    Terrain = terrain,
                    IsRampLip = isRampLip
                });
            }
        }

        /// <summary>
        /// O(1) interpolated sample at any arc-length distance along the curved 3D track.
        /// </summary>
        public TrackSample SampleAtDistance(float s)
        {
            if (Samples.Count == 0)
            {
                return new TrackSample
                {
                    Distance = s,
                    Position = new Vector3(0f, 0f, s),
                    Forward = Vector3.forward,
                    Right = Vector3.right,
                    Up = Vector3.up,
                    Terrain = BikeRunTerrainType.Asphalt
                };
            }

            float minS = Samples[0].Distance;
            float idxF = (s - minS) / SampleSpacing;
            int i0 = Mathf.Clamp(Mathf.FloorToInt(idxF), 0, Samples.Count - 1);
            int i1 = Mathf.Clamp(i0 + 1, 0, Samples.Count - 1);
            float t = Mathf.Clamp01(idxF - i0);

            TrackSample a = Samples[i0];
            TrackSample b = Samples[i1];

            Vector3 fwd = Vector3.Slerp(a.Forward, b.Forward, t).normalized;
            Vector3 up = Vector3.Slerp(a.Up, b.Up, t).normalized;
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            up = Vector3.Cross(fwd, right).normalized;

            return new TrackSample
            {
                Distance = s,
                Position = Vector3.Lerp(a.Position, b.Position, t),
                Forward = fwd,
                Right = right,
                Up = up,
                BankAngleDeg = Mathf.Lerp(a.BankAngleDeg, b.BankAngleDeg, t),
                Curvature = Mathf.Lerp(a.Curvature, b.Curvature, t),
                SlopePitchDeg = Mathf.Lerp(a.SlopePitchDeg, b.SlopePitchDeg, t),
                Terrain = t < 0.5f ? a.Terrain : b.Terrain,
                IsRampLip = a.IsRampLip || b.IsRampLip
            };
        }

        public Vector3 GetWorldPoint(float s, float lateralOffset, float heightOffset = 0f)
        {
            TrackSample sample = SampleAtDistance(s);
            return sample.Position + sample.Right * lateralOffset + sample.Up * heightOffset;
        }

        /// <summary>
        /// O(1) local window search along the curved spline to find the closest TrackSample
        /// and signed lateral offset for a free-driving 3D Rigidbody bike!
        /// </summary>
        public TrackSample FindClosestSample(Vector3 worldPos, float hintDistance, out float signedLateralOffset)
        {
            signedLateralOffset = 0f;
            if (Samples.Count == 0)
                return SampleAtDistance(hintDistance);

            float minS = Samples[0].Distance;
            int hintIdx = Mathf.Clamp(Mathf.RoundToInt((hintDistance - minS) / SampleSpacing), 0, Samples.Count - 1);

            // Search local window [-18, +26] samples (~55m range) for fast O(1) tracking without jumping across curves
            int startIdx = Mathf.Max(0, hintIdx - 18);
            int endIdx = Mathf.Min(Samples.Count - 1, hintIdx + 26);

            int bestIdx = hintIdx;
            float bestSqr = float.MaxValue;
            for (int i = startIdx; i <= endIdx; i++)
            {
                Vector3 d = worldPos - Samples[i].Position;
                float sqr = d.x * d.x + d.z * d.z + d.y * d.y * 0.25f;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    bestIdx = i;
                }
            }

            // Refine smoothly by projecting onto local tangent segment
            TrackSample baseSample = Samples[bestIdx];
            Vector3 toBike = worldPos - baseSample.Position;
            float along = Vector3.Dot(toBike, baseSample.Forward);
            float refinedDist = Mathf.Clamp(baseSample.Distance + along, minS, Samples[Samples.Count - 1].Distance);

            TrackSample exact = SampleAtDistance(refinedDist);
            signedLateralOffset = Vector3.Dot(worldPos - exact.Position, exact.Right);
            return exact;
        }

        private float EvaluateRampHeightOffset(float s)
        {
            if (s < 12f || s > FinishDistance - 14f) return 0f;
            float y = 0f;
            for (int i = 0; i < Ramps.Count; i++)
            {
                RampFeature r = Ramps[i];
                if (s >= r.StartZ && s <= r.EndZ)
                {
                    if (s <= r.PeakZ)
                    {
                        float t = Mathf.Clamp01((s - r.StartZ) / Mathf.Max(0.01f, r.PeakZ - r.StartZ));
                        y += r.Height * (t * t * (2.35f - 1.35f * t));
                    }
                    else
                    {
                        float t = Mathf.Clamp01((s - r.PeakZ) / Mathf.Max(0.01f, r.EndZ - r.PeakZ));
                        if (r.IsMegaJump)
                        {
                            if (t < 0.28f)
                            {
                                float dropT = t / 0.28f;
                                y += r.Height * Mathf.Lerp(1f, 0.25f, dropT * dropT);
                            }
                            else if (t < 0.55f)
                            {
                                float riseT = (t - 0.28f) / 0.27f;
                                y += r.Height * Mathf.Lerp(0.25f, 0.72f, Mathf.SmoothStep(0f, 1f, riseT));
                            }
                            else
                            {
                                float downT = (t - 0.55f) / 0.45f;
                                y += r.Height * 0.72f * (1f - Mathf.SmoothStep(0f, 1f, downT));
                            }
                        }
                        else
                        {
                            y += r.Height * (1f - Mathf.SmoothStep(0f, 1f, t));
                        }
                    }
                }
            }
            return y;
        }

        private bool IsOnRamp(float s, out bool isLip)
        {
            isLip = false;
            for (int i = 0; i < Ramps.Count; i++)
            {
                RampFeature r = Ramps[i];
                if (s >= r.StartZ && s <= r.PeakZ + 1.0f)
                {
                    if (Mathf.Abs(s - r.PeakZ) <= 1.6f) isLip = true;
                    return true;
                }
            }
            return false;
        }

        private static Vector3 EvalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }
    }
}
