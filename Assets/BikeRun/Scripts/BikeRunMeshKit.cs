using System.Collections.Generic;
using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Precision 3D Split-Normal & Baked Cavity-AO Mesh Library:
    /// - Uses crisp split-vertex flat normals on all machined bevels, minted coin reliefs, crystals & chevrons
    ///   (eliminating averaged-normal "rubber/plastic" shading artifacts!).
    /// - Bakes geometric Cavity Ambient Occlusion into vertex Color.a for deep 3D relief underBikeRun/PbrMetallic3D.
    /// </summary>
    public static class BikeRunMeshKit
    {
        private static Mesh _torusRing;
        private static Mesh _thinTorusRim;
        private static Mesh _chevronArrow;
        private static Mesh _aeroFairing;
        private static Mesh _hexCrate;
        private static Mesh _coinRimStarMesh;
        private static Mesh _coinDishMesh;
        private static Mesh _magnetRedBodyMesh;
        private static Mesh _magnetChromeTipsMesh;
        private static Mesh _cryoSteelShellMesh;
        private static Mesh _cryoIceSpikesMesh;
        private static Mesh _organicHazardMoundMesh;
        private static readonly Dictionary<int, Mesh> _archCache = new Dictionary<int, Mesh>();

        public static Mesh GetTorusRing()
        {
            if (_torusRing == null)
                _torusRing = BuildTorus(1.0f, 0.115f, 36, 14);
            return _torusRing;
        }

        public static Mesh GetThinTorusRim()
        {
            if (_thinTorusRim == null)
                _thinTorusRim = BuildTorus(1.0f, 0.062f, 32, 12);
            return _thinTorusRim;
        }

        public static Mesh GetChevronArrow()
        {
            if (_chevronArrow == null)
                _chevronArrow = BuildBeveledChevronMesh();
            return _chevronArrow;
        }

        public static Mesh GetAeroFairing()
        {
            if (_aeroFairing == null)
                _aeroFairing = BuildAeroFairingMesh();
            return _aeroFairing;
        }

        public static Mesh GetHexCrate()
        {
            if (_hexCrate == null)
                _hexCrate = BuildFacetedDiamondCrystal();
            return _hexCrate;
        }

        public static Mesh GetSculptedCoinRimAndStar()
        {
            if (_coinRimStarMesh == null)
                _coinRimStarMesh = BuildMinted3DCoinRimAndStar(48);
            return _coinRimStarMesh;
        }

        public static Mesh GetSculptedCoinInnerDish()
        {
            if (_coinDishMesh == null)
                _coinDishMesh = BuildMinted3DCoinInnerDish(48);
            return _coinDishMesh;
        }

        public static void GetHorseshoeMagnetMeshes(out Mesh redBody, out Mesh chromeTips)
        {
            if (_magnetRedBodyMesh == null || _magnetChromeTipsMesh == null)
                BuildHorseshoeMagnetMeshes(out _magnetRedBodyMesh, out _magnetChromeTipsMesh);
            redBody = _magnetRedBodyMesh;
            chromeTips = _magnetChromeTipsMesh;
        }

        public static void GetSpikedCryoMineMeshes(out Mesh steelShell, out Mesh iceSpikes)
        {
            if (_cryoSteelShellMesh == null || _cryoIceSpikesMesh == null)
                BuildSpikedCryoMineMeshes(out _cryoSteelShellMesh, out _cryoIceSpikesMesh);
            steelShell = _cryoSteelShellMesh;
            iceSpikes = _cryoIceSpikesMesh;
        }

        public static Mesh GetOrganicHazardMoundMesh()
        {
            if (_organicHazardMoundMesh == null)
                _organicHazardMoundMesh = BuildOrganicHazardMound();
            return _organicHazardMoundMesh;
        }

        public static Mesh GetCurvedArchTube(float halfSpan, float height, float tubeRadius = 0.42f)
        {
            int key = Mathf.RoundToInt(halfSpan * 100f) * 10000 + Mathf.RoundToInt(height * 100f) * 10 + Mathf.RoundToInt(tubeRadius * 10f);
            if (_archCache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            Mesh m = BuildCurvedArch(halfSpan, height, tubeRadius, 28, 12);
            _archCache[key] = m;
            return m;
        }

        public static GameObject CreateMeshObj(string name, Transform parent, Mesh mesh, Material mat, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // =========================================================================
        // CRISP SPLIT-VERTEX FLAT NORMAL BUILDERS (Zero averaged rubber normals!)
        // =========================================================================
        private static void AddTriFlat(
            List<Vector3> verts, List<Vector3> norms, List<Color32> cols, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 outwardHint,
            Color32 colA, Color32 colB, Color32 colC)
        {
            Vector3 rawN = Vector3.Cross(b - a, c - a);
            if (rawN.sqrMagnitude < 1e-10f) return;

            bool flip = Vector3.Dot(rawN, outwardHint) < 0f;
            Vector3 n = (flip ? -rawN : rawN).normalized;

            int i0 = verts.Count;
            if (!flip)
            {
                verts.Add(a); verts.Add(b); verts.Add(c);
                cols.Add(colA); cols.Add(colB); cols.Add(colC);
                uvs.Add(new Vector2(a.x, a.y)); uvs.Add(new Vector2(b.x, b.y)); uvs.Add(new Vector2(c.x, c.y));
            }
            else
            {
                verts.Add(a); verts.Add(c); verts.Add(b);
                cols.Add(colA); cols.Add(colC); cols.Add(colB);
                uvs.Add(new Vector2(a.x, a.y)); uvs.Add(new Vector2(c.x, c.y)); uvs.Add(new Vector2(b.x, b.y));
            }
            norms.Add(n); norms.Add(n); norms.Add(n);
            tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
        }

        private static void AddQuadFlat(
            List<Vector3> verts, List<Vector3> norms, List<Color32> cols, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outwardHint,
            Color32 colAB, Color32 colCD)
        {
            AddTriFlat(verts, norms, cols, uvs, tris, a, b, c, outwardHint, colAB, colAB, colCD);
            AddTriFlat(verts, norms, cols, uvs, tris, a, c, d, outwardHint, colAB, colCD, colCD);
        }

        private static Color32 MakeVCol(float brightness, float ao)
        {
            byte rgb = (byte)Mathf.Clamp(Mathf.RoundToInt(brightness * 255f), 0, 255);
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(ao * 255f), 0, 255);
            return new Color32(rgb, rgb, rgb, a);
        }

        private static Mesh BakeFlatMesh(string name, List<Vector3> verts, List<Vector3> norms, List<Color32> cols, List<Vector2> uvs, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetColors(cols);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        // =========================================================================
        // 1. MINTED 3D 24K GOLD COIN (48-Tooth Reeded Rim + Deep Bevel + 10-Facet High-Relief Star!)
        // =========================================================================
        private static Mesh BuildMinted3DCoinRimAndStar(int segs)
        {
            var verts = new List<Vector3>(2400);
            var norms = new List<Vector3>(2400);
            var cols = new List<Color32>(2400);
            var uvs = new List<Vector2>(2400);
            var tris = new List<int>(2400);

            const float rToothPeak = 0.590f;
            const float rToothValley = 0.562f;
            const float rOuter = 0.575f;
            const float rChamfer = 0.505f;
            const float rInnerRim = 0.405f;
            const float zEdge = 0.092f;
            const float zFace = 0.136f;
            const float zDish = 0.048f;

            Color32 brightRidge = MakeVCol(1.00f, 1.00f);
            Color32 milledGroove = MakeVCol(0.76f, 0.44f);
            Color32 bezelTop = MakeVCol(1.00f, 0.98f);
            Color32 innerCrease = MakeVCol(0.72f, 0.36f);

            // 48-Tooth Milled / Reeded Cylindrical Coin Edge (flashes crisp metallic teeth while spinning!)
            int milledCount = segs * 2;
            for (int i = 0; i < milledCount; i++)
            {
                float a0 = (i / (float)milledCount) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)milledCount) * Mathf.PI * 2f;
                bool peak0 = (i % 2) == 0;
                float r0 = peak0 ? rToothPeak : rToothValley;
                float r1 = peak0 ? rToothValley : rToothPeak;
                Color32 c0 = peak0 ? brightRidge : milledGroove;
                Color32 c1 = peak0 ? milledGroove : brightRidge;

                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                Vector2 d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                Vector3 radOut = new Vector3((d0.x + d1.x) * 0.5f, (d0.y + d1.y) * 0.5f, 0f).normalized;

                Vector3 p0B = new Vector3(d0.x * r0, d0.y * r0, -zEdge);
                Vector3 p1B = new Vector3(d1.x * r1, d1.y * r1, -zEdge);
                Vector3 p1F = new Vector3(d1.x * r1, d1.y * r1, zEdge);
                Vector3 p0F = new Vector3(d0.x * r0, d0.y * r0, zEdge);

                AddTriFlat(verts, norms, cols, uvs, tris, p0B, p1B, p1F, radOut, c0, c1, c1);
                AddTriFlat(verts, norms, cols, uvs, tris, p0B, p1F, p0F, radOut, c0, c1, c0);
            }

            // Front (+1) and Back (-1) 45-deg Diamond-Cut Outer Chamfer + Wide Raised Bezel + Deep Inner Step Wall
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                Vector2 d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                Vector3 radOut = new Vector3((d0.x + d1.x) * 0.5f, (d0.y + d1.y) * 0.5f, 0f).normalized;

                for (int side = -1; side <= 1; side += 2)
                {
                    float sz = side;
                    Vector3 faceOut = new Vector3(0f, 0f, sz);

                    // Outer diamond-cut chamfer
                    AddQuadFlat(verts, norms, cols, uvs, tris,
                        new Vector3(d0.x * rOuter, d0.y * rOuter, sz * zEdge),
                        new Vector3(d1.x * rOuter, d1.y * rOuter, sz * zEdge),
                        new Vector3(d1.x * rChamfer, d1.y * rChamfer, sz * zFace),
                        new Vector3(d0.x * rChamfer, d0.y * rChamfer, sz * zFace),
                        (radOut + faceOut).normalized,
                        MakeVCol(0.92f, 0.86f), bezelTop);

                    // Wide raised polished bezel ring
                    AddQuadFlat(verts, norms, cols, uvs, tris,
                        new Vector3(d0.x * rChamfer, d0.y * rChamfer, sz * zFace),
                        new Vector3(d1.x * rChamfer, d1.y * rChamfer, sz * zFace),
                        new Vector3(d1.x * rInnerRim, d1.y * rInnerRim, sz * zFace),
                        new Vector3(d0.x * rInnerRim, d0.y * rInnerRim, sz * zFace),
                        faceOut,
                        bezelTop, bezelTop);

                    // Steep inner step wall dropping into recessed bronze-gold dish (dark AO crease at base!)
                    AddQuadFlat(verts, norms, cols, uvs, tris,
                        new Vector3(d0.x * rInnerRim, d0.y * rInnerRim, sz * zFace),
                        new Vector3(d1.x * rInnerRim, d1.y * rInnerRim, sz * zFace),
                        new Vector3(d1.x * rInnerRim, d1.y * rInnerRim, sz * zDish),
                        new Vector3(d0.x * rInnerRim, d0.y * rInnerRim, sz * zDish),
                        (-radOut + faceOut * 0.35f).normalized,
                        bezelTop, innerCrease);
                }
            }

            // High-Relief 10-Facet 3D 5-Pointed Star Crest + Minted Studs on BOTH Front (+Z) & Back (-Z)!
            const float starOuterR = 0.345f;
            const float starInnerR = 0.145f;
            const float zStarApex = 0.205f;
            Color32 starPeakCol = MakeVCol(1.00f, 1.00f);
            Color32 starBaseCol = MakeVCol(0.84f, 0.52f);

            for (int side = -1; side <= 1; side += 2)
            {
                float sz = side;
                Vector3 apex = new Vector3(0f, 0f, sz * zStarApex);
                Vector3 faceOut = new Vector3(0f, 0f, sz);

                var pts = new Vector3[10];
                for (int k = 0; k < 10; k++)
                {
                    float ang = Mathf.PI * 0.5f + k * (Mathf.PI / 5f);
                    float r = (k % 2 == 0) ? starOuterR : starInnerR;
                    pts[k] = new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, sz * (zDish - 0.002f));
                }

                for (int k = 0; k < 10; k++)
                {
                    Vector3 pA = pts[k];
                    Vector3 pB = pts[(k + 1) % 10];
                    Vector3 midDir = ((pA + pB) * 0.5f);
                    midDir.z = 0f;
                    AddTriFlat(verts, norms, cols, uvs, tris, apex, pA, pB, (faceOut + midDir.normalized * 0.65f).normalized,
                        starPeakCol, starBaseCol, starBaseCol);
                }

                // 5 Raised Diamond Minted Pips between the 5 Star Arms for authentic coin relief!
                for (int p = 0; p < 5; p++)
                {
                    float ang = Mathf.PI * 0.5f + (p * 2 + 1) * (Mathf.PI / 5f);
                    Vector2 c = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.305f;
                    float pr = 0.036f;
                    Vector3 top = new Vector3(c.x, c.y, sz * (zDish + 0.048f));
                    Vector3 u0 = new Vector3(c.x + pr, c.y, sz * zDish);
                    Vector3 u1 = new Vector3(c.x, c.y + pr, sz * zDish);
                    Vector3 u2 = new Vector3(c.x - pr, c.y, sz * zDish);
                    Vector3 u3 = new Vector3(c.x, c.y - pr, sz * zDish);
                    AddTriFlat(verts, norms, cols, uvs, tris, top, u0, u1, faceOut, starPeakCol, starBaseCol, starBaseCol);
                    AddTriFlat(verts, norms, cols, uvs, tris, top, u1, u2, faceOut, starPeakCol, starBaseCol, starBaseCol);
                    AddTriFlat(verts, norms, cols, uvs, tris, top, u2, u3, faceOut, starPeakCol, starBaseCol, starBaseCol);
                    AddTriFlat(verts, norms, cols, uvs, tris, top, u3, u0, faceOut, starPeakCol, starBaseCol, starBaseCol);
                }
            }

            return BakeFlatMesh("BikeRun_Minted3DCoinRimStar", verts, norms, cols, uvs, tris);
        }

        private static Mesh BuildMinted3DCoinInnerDish(int segs)
        {
            var verts = new List<Vector3>(segs * 6);
            var norms = new List<Vector3>(segs * 6);
            var cols = new List<Color32>(segs * 6);
            var uvs = new List<Vector2>(segs * 6);
            var tris = new List<int>(segs * 6);

            const float rDish = 0.412f;
            const float zDish = 0.048f;
            Color32 centerCol = MakeVCol(0.92f, 0.78f);
            Color32 rimCreaseCol = MakeVCol(0.68f, 0.34f); // Deep cavity AO ring around recessed edge!

            for (int side = -1; side <= 1; side += 2)
            {
                float sz = side;
                Vector3 center = new Vector3(0f, 0f, sz * zDish);
                Vector3 faceOut = new Vector3(0f, 0f, sz);
                for (int i = 0; i < segs; i++)
                {
                    float a0 = (i / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * rDish, Mathf.Sin(a0) * rDish, sz * zDish);
                    Vector3 p1 = new Vector3(Mathf.Cos(a1) * rDish, Mathf.Sin(a1) * rDish, sz * zDish);
                    AddTriFlat(verts, norms, cols, uvs, tris, center, p0, p1, faceOut, centerCol, rimCreaseCol, rimCreaseCol);
                }
            }

            return BakeFlatMesh("BikeRun_Minted3DCoinDish", verts, norms, cols, uvs, tris);
        }

        // =========================================================================
        // 2. SCULPTED 3D HORSESHOE MAGNET (Crimson Enameled U-Body + Brushed Chrome Pole Tips!)
        // =========================================================================
        private static void BuildHorseshoeMagnetMeshes(out Mesh redBody, out Mesh chromeTips)
        {
            var rV = new List<Vector3>(512); var rN = new List<Vector3>(512); var rC = new List<Color32>(512); var rU = new List<Vector2>(512); var rT = new List<int>(512);
            var cV = new List<Vector3>(256); var cN = new List<Vector3>(256); var cC = new List<Color32>(256); var cU = new List<Vector2>(256); var cT = new List<int>(256);

            // U-bend opening downwards/upwards: arch on top (0..180 deg) + straight legs down to y = -0.46!
            const int arcSegs = 14;
            const float rOuter = 0.46f;
            const float rInner = 0.24f;
            const float halfDepth = 0.125f;
            const float legSplitY = -0.18f;
            const float tipBottomY = -0.46f;

            Color32 hi = MakeVCol(1.0f, 0.98f);
            Color32 innerAO = MakeVCol(0.76f, 0.52f);

            // Top semicircular red U-arch (angle 0 -> PI)
            for (int i = 0; i < arcSegs; i++)
            {
                float a0 = (i / (float)arcSegs) * Mathf.PI;
                float a1 = ((i + 1) / (float)arcSegs) * Mathf.PI;
                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                Vector2 d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                Vector2 mid = ((d0 + d1) * 0.5f).normalized;

                AddExtrudedSectionQuad(rV, rN, rC, rU, rT,
                    new Vector2(d0.x * rInner, d0.y * rInner + 0.06f),
                    new Vector2(d0.x * rOuter, d0.y * rOuter + 0.06f),
                    new Vector2(d1.x * rInner, d1.y * rInner + 0.06f),
                    new Vector2(d1.x * rOuter, d1.y * rOuter + 0.06f),
                    halfDepth, new Vector3(mid.x, mid.y, 0f), hi, innerAO);
            }

            // Left (-1) and Right (+1) straight upper red legs (y = +0.06 down to legSplitY) + Chrome Pole Tips (legSplitY down to tipBottomY)
            for (int side = -1; side <= 1; side += 2)
            {
                float xIn = side * rInner;
                float xOut = side * rOuter;
                Vector2 topIn = new Vector2(xIn, 0.06f);
                Vector2 topOut = new Vector2(xOut, 0.06f);
                Vector2 midIn = new Vector2(xIn, legSplitY);
                Vector2 midOut = new Vector2(xOut, legSplitY);
                Vector2 botIn = new Vector2(xIn, tipBottomY);
                Vector2 botOut = new Vector2(xOut, tipBottomY);

                if (side > 0)
                {
                    AddExtrudedSectionQuad(rV, rN, rC, rU, rT, midIn, midOut, topIn, topOut, halfDepth, new Vector3(side, 0f, 0f), hi, innerAO);
                    AddExtrudedSectionQuad(cV, cN, cC, cU, cT, botIn, botOut, midIn, midOut, halfDepth * 1.04f, new Vector3(side, 0f, 0f), hi, innerAO);
                }
                else
                {
                    AddExtrudedSectionQuad(rV, rN, rC, rU, rT, topIn, topOut, midIn, midOut, halfDepth, new Vector3(side, 0f, 0f), hi, innerAO);
                    AddExtrudedSectionQuad(cV, cN, cC, cU, cT, midIn, midOut, botIn, botOut, halfDepth * 1.04f, new Vector3(side, 0f, 0f), hi, innerAO);
                }

                // Bottom flat chrome pole cap
                float xMin = Mathf.Min(xIn, xOut);
                float xMax = Mathf.Max(xIn, xOut);
                float hd = halfDepth * 1.04f;
                AddQuadFlat(cV, cN, cC, cU, cT,
                    new Vector3(xMin, tipBottomY, -hd),
                    new Vector3(xMax, tipBottomY, -hd),
                    new Vector3(xMax, tipBottomY, hd),
                    new Vector3(xMin, tipBottomY, hd),
                    Vector3.down, hi, hi);
            }

            redBody = BakeFlatMesh("BikeRun_HorseshoeMagnetBody", rV, rN, rC, rU, rT);
            chromeTips = BakeFlatMesh("BikeRun_HorseshoeMagnetTips", cV, cN, cC, cU, cT);
        }

        private static void AddExtrudedSectionQuad(
            List<Vector3> verts, List<Vector3> norms, List<Color32> cols, List<Vector2> uvs, List<int> tris,
            Vector2 in0, Vector2 out0, Vector2 in1, Vector2 out1, float halfZ, Vector3 radOutHint, Color32 hi, Color32 innerAO)
        {
            // Front (+Z)
            AddQuadFlat(verts, norms, cols, uvs, tris,
                new Vector3(in0.x, in0.y, halfZ), new Vector3(out0.x, out0.y, halfZ),
                new Vector3(out1.x, out1.y, halfZ), new Vector3(in1.x, in1.y, halfZ),
                Vector3.forward, innerAO, hi);
            // Back (-Z)
            AddQuadFlat(verts, norms, cols, uvs, tris,
                new Vector3(in0.x, in0.y, -halfZ), new Vector3(out0.x, out0.y, -halfZ),
                new Vector3(out1.x, out1.y, -halfZ), new Vector3(in1.x, in1.y, -halfZ),
                Vector3.back, innerAO, hi);
            // Outer wall
            AddQuadFlat(verts, norms, cols, uvs, tris,
                new Vector3(out0.x, out0.y, -halfZ), new Vector3(out0.x, out0.y, halfZ),
                new Vector3(out1.x, out1.y, halfZ), new Vector3(out1.x, out1.y, -halfZ),
                radOutHint, hi, hi);
            // Inner U cavity wall
            AddQuadFlat(verts, norms, cols, uvs, tris,
                new Vector3(in0.x, in0.y, -halfZ), new Vector3(in0.x, in0.y, halfZ),
                new Vector3(in1.x, in1.y, halfZ), new Vector3(in1.x, in1.y, -halfZ),
                -radOutHint, innerAO, innerAO);
        }

        // =========================================================================
        // 3. SPIKED 3D CRYO NAVAL MINE (Faceted Gunmetal Icosa-Casing + 12 Split-Normal Ice Crystal Spikes!)
        // =========================================================================
        private static void BuildSpikedCryoMineMeshes(out Mesh steelShell, out Mesh iceSpikes)
        {
            var sV = new List<Vector3>(256); var sN = new List<Vector3>(256); var sC = new List<Color32>(256); var sU = new List<Vector2>(256); var sT = new List<int>(256);
            var iV = new List<Vector3>(512); var iN = new List<Vector3>(512); var iC = new List<Color32>(512); var iU = new List<Vector2>(512); var iT = new List<int>(512);

            // Golden-ratio Icosahedron vertices for sharp 20-facet machined steel mine core!
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            const float coreR = 0.36f;
            Vector3[] ico =
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized, new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized, new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized, new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };
            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            Color32 shellCol = MakeVCol(0.95f, 0.92f);
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = ico[faces[f]] * coreR;
                Vector3 b = ico[faces[f + 1]] * coreR;
                Vector3 c = ico[faces[f + 2]] * coreR;
                AddTriFlat(sV, sN, sC, sU, sT, a, b, c, (a + b + c).normalized, shellCol, shellCol, shellCol);
            }

            // 12 Protruding 5-Facet Sharp Crystalline Ice Spikes at every Icosahedron vertex!
            Color32 spikeTip = MakeVCol(1.00f, 1.00f);
            Color32 spikeRoot = MakeVCol(0.75f, 0.42f);
            for (int v = 0; v < ico.Length; v++)
            {
                Vector3 dir = ico[v];
                Vector3 upRef = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
                Vector3 uAxis = Vector3.Cross(dir, upRef).normalized;
                Vector3 vAxis = Vector3.Cross(dir, uAxis).normalized;

                Vector3 tip = dir * 0.66f;
                Vector3 baseCenter = dir * (coreR * 0.86f);
                const int sides = 5;
                const float baseR = 0.105f;

                for (int k = 0; k < sides; k++)
                {
                    float a0 = (k / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((k + 1) / (float)sides) * Mathf.PI * 2f;
                    Vector3 p0 = baseCenter + (uAxis * Mathf.Cos(a0) + vAxis * Mathf.Sin(a0)) * baseR;
                    Vector3 p1 = baseCenter + (uAxis * Mathf.Cos(a1) + vAxis * Mathf.Sin(a1)) * baseR;
                    Vector3 outDir = ((p0 + p1) * 0.5f - baseCenter).normalized + dir * 0.35f;
                    AddTriFlat(iV, iN, iC, iU, iT, tip, p0, p1, outDir, spikeTip, spikeRoot, spikeRoot);
                }
            }

            steelShell = BakeFlatMesh("BikeRun_CryoMineSteelShell", sV, sN, sC, sU, sT);
            iceSpikes = BakeFlatMesh("BikeRun_CryoMineIceSpikes", iV, iN, iC, iU, iT);
        }

        // =========================================================================
        // 4. BEVELED SPLIT-NORMAL CHEVRON & FACETED DIAMOND CRYSTAL
        // =========================================================================
        private static Mesh BuildBeveledChevronMesh()
        {
            var verts = new List<Vector3>(96);
            var norms = new List<Vector3>(96);
            var cols = new List<Color32>(96);
            var uvs = new List<Vector2>(96);
            var tris = new List<int>(96);

            // Top inset bevel vs wider bottom base so angled 45-deg side bevels catch real 3D specular highlights!
            Vector2[] topPts =
            {
                new Vector2(0f, 0.62f),
                new Vector2(0.78f, -0.24f),
                new Vector2(0.52f, -0.50f),
                new Vector2(0f, 0.08f),
                new Vector2(-0.52f, -0.50f),
                new Vector2(-0.78f, -0.24f)
            };
            Vector2[] botPts =
            {
                new Vector2(0f, 0.72f),
                new Vector2(0.90f, -0.26f),
                new Vector2(0.56f, -0.60f),
                new Vector2(0f, -0.02f),
                new Vector2(-0.56f, -0.60f),
                new Vector2(-0.90f, -0.26f)
            };

            const float yTop = 0.11f;
            const float yBot = 0.0f;
            Color32 cTop = MakeVCol(1.0f, 1.0f);
            Color32 cBase = MakeVCol(0.72f, 0.42f);

            // Crisp flat top chevron face
            Vector3 T(int idx) => new Vector3(topPts[idx].x, yTop, topPts[idx].y);
            Vector3 B(int idx) => new Vector3(botPts[idx].x, yBot, botPts[idx].y);

            AddTriFlat(verts, norms, cols, uvs, tris, T(0), T(1), T(2), Vector3.up, cTop, cTop, cTop);
            AddTriFlat(verts, norms, cols, uvs, tris, T(0), T(2), T(3), Vector3.up, cTop, cTop, cTop);
            AddTriFlat(verts, norms, cols, uvs, tris, T(0), T(3), T(4), Vector3.up, cTop, cTop, cTop);
            AddTriFlat(verts, norms, cols, uvs, tris, T(0), T(4), T(5), Vector3.up, cTop, cTop, cTop);

            // 6 Chamfered 45-deg beveled side walls
            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                Vector2 edge = topPts[next] - topPts[i];
                Vector3 sideOut = new Vector3(edge.y, 0.65f, -edge.x).normalized;
                AddQuadFlat(verts, norms, cols, uvs, tris, T(i), T(next), B(next), B(i), sideOut, cTop, cBase);
            }

            return BakeFlatMesh("BikeRun_BeveledChevron3D", verts, norms, cols, uvs, tris);
        }

        private static Mesh BuildFacetedDiamondCrystal()
        {
            var verts = new List<Vector3>(120);
            var norms = new List<Vector3>(120);
            var cols = new List<Color32>(120);
            var uvs = new List<Vector2>(120);
            var tris = new List<int>(120);

            const int sides = 8;
            const float yApex = 0.60f;
            const float yCrown = 0.24f;
            const float rCrown = 0.42f;
            const float rGirdle = 0.48f;

            Color32 cPeak = MakeVCol(1.0f, 1.0f);
            Color32 cMid = MakeVCol(0.92f, 0.85f);

            Vector3 topApex = new Vector3(0f, yApex, 0f);
            Vector3 botApex = new Vector3(0f, -yApex, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 u0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 u1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 rad = ((u0 + u1) * 0.5f).normalized;

                Vector3 c0 = u0 * rCrown + Vector3.up * yCrown;
                Vector3 c1 = u1 * rCrown + Vector3.up * yCrown;
                Vector3 g0 = u0 * rGirdle;
                Vector3 g1 = u1 * rGirdle;
                Vector3 b0 = u0 * rCrown - Vector3.up * yCrown;
                Vector3 b1 = u1 * rCrown - Vector3.up * yCrown;

                AddTriFlat(verts, norms, cols, uvs, tris, topApex, c0, c1, (rad + Vector3.up).normalized, cPeak, cMid, cMid);
                AddQuadFlat(verts, norms, cols, uvs, tris, c0, c1, g1, g0, (rad + Vector3.up * 0.25f).normalized, cMid, cPeak);
                AddQuadFlat(verts, norms, cols, uvs, tris, g0, g1, b1, b0, (rad - Vector3.up * 0.25f).normalized, cPeak, cMid);
                AddTriFlat(verts, norms, cols, uvs, tris, botApex, b1, b0, (rad - Vector3.up).normalized, cPeak, cMid, cMid);
            }

            return BakeFlatMesh("BikeRun_FacetedCrystal3D", verts, norms, cols, uvs, tris);
        }

        // =========================================================================
        // 5. ORGANIC 3D MUD / GRAVEL / ICE TERRAIN HAZARD MOUND (Flush perimeter + 3D ruts!)
        // =========================================================================
        private static Mesh BuildOrganicHazardMound()
        {
            const int nx = 10;
            const int nz = 14;
            const float halfW = 2.05f;
            const float halfL = 3.85f;

            var verts = new Vector3[(nx + 1) * (nz + 1)];
            var uvs = new Vector2[(nx + 1) * (nz + 1)];
            var tris = new int[nx * nz * 6];

            int vi = 0;
            for (int iz = 0; iz <= nz; iz++)
            {
                float vz = iz / (float)nz;
                float zNorm = vz * 2f - 1f;
                for (int ix = 0; ix <= nx; ix++)
                {
                    float vx = ix / (float)nx;
                    float xNorm = vx * 2f - 1f;

                    // Organic wavy outline instead of a sharp rectangular brick!
                    float edgeWave = 1f + 0.14f * Mathf.Sin(zNorm * 5.2f) + 0.10f * Mathf.Cos(xNorm * 4.4f);
                    float x = xNorm * halfW * edgeWave;
                    float z = zNorm * halfL;

                    float radial = Mathf.Sqrt(xNorm * xNorm * 0.92f + zNorm * zNorm * 0.88f);
                    float falloff = Mathf.Clamp01(1f - radial);
                    falloff = falloff * falloff * (3f - 2f * falloff);

                    // 3D tire-rut ridges & lumpy terrain relief (0.005m at feathered edge -> 0.16m 3D mud/gravel ridges!)
                    float ruts = 0.55f + 0.45f * Mathf.Cos(xNorm * 6.8f) * Mathf.Cos(zNorm * 4.2f);
                    float y = 0.004f + falloff * (0.085f + 0.085f * ruts);

                    verts[vi] = new Vector3(x, y, z);
                    uvs[vi] = new Vector2(vx * 2.4f, vz * 4.2f);
                    vi++;
                }
            }

            int ti = 0;
            int stride = nx + 1;
            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int a = iz * stride + ix;
                    int b = (iz + 1) * stride + ix;
                    int c = (iz + 1) * stride + (ix + 1);
                    int d = iz * stride + (ix + 1);
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var m = new Mesh { name = "BikeRun_OrganicHazardMound3D" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        // =========================================================================
        // SMOOTH TUBULAR RINGS, ARCHES & AERO FAIRINGS
        // =========================================================================
        private static Mesh BuildTorus(float majorR, float minorR, int majSegs, int minSegs)
        {
            int vCount = (majSegs + 1) * (minSegs + 1);
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var tris = new int[majSegs * minSegs * 6];

            int vi = 0;
            for (int i = 0; i <= majSegs; i++)
            {
                float u = i / (float)majSegs;
                float theta = u * Mathf.PI * 2f;
                float cosT = Mathf.Cos(theta);
                float sinT = Mathf.Sin(theta);
                Vector3 center = new Vector3(cosT * majorR, sinT * majorR, 0f);

                for (int j = 0; j <= minSegs; j++)
                {
                    float v = j / (float)minSegs;
                    float phi = v * Mathf.PI * 2f;
                    float cosP = Mathf.Cos(phi);
                    float sinP = Mathf.Sin(phi);

                    Vector3 n = new Vector3(cosT * cosP, sinT * cosP, sinP);
                    verts[vi] = center + n * minorR;
                    norms[vi] = n;
                    uvs[vi] = new Vector2(u * 4f, v);
                    vi++;
                }
            }

            int ti = 0;
            int stride = minSegs + 1;
            for (int i = 0; i < majSegs; i++)
            {
                for (int j = 0; j < minSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var m = new Mesh { name = "BikeRun_SmoothTorus" };
            m.vertices = verts;
            m.normals = norms;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCurvedArch(float halfSpan, float height, float tubeRadius, int archSegs, int ringSegs)
        {
            int vCount = (archSegs + 1) * (ringSegs + 1);
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var tris = new int[archSegs * ringSegs * 6];

            int vi = 0;
            for (int i = 0; i <= archSegs; i++)
            {
                float t = i / (float)archSegs;
                float ang = t * Mathf.PI;
                Vector3 center = new Vector3(Mathf.Cos(ang) * halfSpan, Mathf.Sin(ang) * height, 0f);
                Vector3 tangent = new Vector3(-Mathf.Sin(ang) * halfSpan, Mathf.Cos(ang) * height, 0f).normalized;
                Vector3 radialOut = Vector3.Cross(Vector3.forward, tangent).normalized;
                Vector3 binorm = Vector3.forward;

                for (int j = 0; j <= ringSegs; j++)
                {
                    float v = j / (float)ringSegs;
                    float phi = v * Mathf.PI * 2f;
                    Vector3 n = (radialOut * Mathf.Cos(phi) + binorm * Mathf.Sin(phi)).normalized;
                    verts[vi] = center + n * tubeRadius;
                    norms[vi] = n;
                    uvs[vi] = new Vector2(t * 6f, v);
                    vi++;
                }
            }

            int ti = 0;
            int stride = ringSegs + 1;
            for (int i = 0; i < archSegs; i++)
            {
                for (int j = 0; j < ringSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
            }

            var m = new Mesh { name = "BikeRun_CurvedArch" };
            m.vertices = verts;
            m.normals = norms;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildAeroFairingMesh()
        {
            const int lenSegs = 10;
            const int radSegs = 14;
            int vCount = (lenSegs + 1) * (radSegs + 1);
            var verts = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var tris = new int[lenSegs * radSegs * 6];

            int vi = 0;
            for (int i = 0; i <= lenSegs; i++)
            {
                float t = i / (float)lenSegs;
                float z = Mathf.Lerp(-0.5f, 0.5f, t);
                float radiusProfile = Mathf.Sin(Mathf.Pow(t, 0.72f) * Mathf.PI);
                float rx = radiusProfile * 0.50f;
                float ry = radiusProfile * 0.44f;
                float yShift = Mathf.Sin(t * Mathf.PI) * 0.08f;

                for (int j = 0; j <= radSegs; j++)
                {
                    float v = j / (float)radSegs;
                    float ang = v * Mathf.PI * 2f;
                    float x = Mathf.Cos(ang) * rx;
                    float y = Mathf.Sin(ang) * ry + yShift;
                    if (y < -0.18f) y = Mathf.Lerp(y, -0.18f, 0.55f);
                    verts[vi] = new Vector3(x, y, z);
                    uvs[vi] = new Vector2(v, t);
                    vi++;
                }
            }

            int ti = 0;
            int stride = radSegs + 1;
            for (int i = 0; i < lenSegs; i++)
            {
                for (int j = 0; j < radSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
            }

            var m = new Mesh { name = "BikeRun_AeroFairing" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
