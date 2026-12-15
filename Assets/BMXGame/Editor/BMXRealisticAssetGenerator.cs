#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BMXGame.EditorTools
{
    /// <summary>
    /// Procedural PBR Texture (Albedo + Normal + Metallic/Smoothness + Emission),
    /// Catmull-Rom Spline Road Mesh, Multi-Octave Valley Terrain Mesh,
    /// LOD Pine Trees, Natural Displaced Rocks, and Smooth Torus Tire Mesh Generator.
    /// Everything is saved cleanly to Assets/BMXGame/{Textures,Materials,Meshes} for mobile URP performance.
    /// </summary>
    public static class BMXRealisticAssetGenerator
    {
        public const string TexFolder = "Assets/BMXGame/Textures";
        public const string MatFolder = "Assets/BMXGame/Materials";
        public const string MeshFolder = "Assets/BMXGame/Meshes";

        public struct PBRMaterialPack
        {
            public Material asphaltDay;
            public Material asphaltSunset;
            public Material asphaltNight;
            public Material woodBridge;
            public Material rampDay;
            public Material rampSunset;
            public Material rampNeon;
            public Material railSteel;
            public Material railNeon;
            public Material boostPad;
            public Material pillarConcrete;
            public Material terrainDay;
            public Material terrainSunset;
            public Material terrainNight;
            public Material rockDay;
            public Material rockSunset;
            public Material rockNight;
            public Material pineTrunk;
            public Material pineFoliageDay;
            public Material pineFoliageSunset;
            public Material pineFoliageNight;
            public Material cloudMat;
            public Material checkpointIdle;
            public Material finishWhite;
            public Material finishBlack;
            public Material garageStage;
            public Material garageRing;
            public Material skyboxDay;
            public Material skyboxSunset;
            public Material skyboxNight;
        }

        public struct RealisticMeshPack
        {
            public Mesh torusTire;
            public Mesh pineTrunkLOD0;
            public Mesh pineFoliageLOD0;
            public Mesh pineFoliageLOD1;
            public Mesh pineFoliageLOD2;
            public Mesh naturalRock;
            public Mesh cloudCluster;
        }

        public static PBRMaterialPack GenerateAllPBRMaterials()
        {
            EnsureFolder("Assets/BMXGame");
            EnsureFolder(TexFolder);
            EnsureFolder(MatFolder);
            EnsureFolder(MeshFolder);

            // 1. Asphalt Road PBR Textures (512x512)
            GenerateAsphaltTextureSet("Tex_Asphalt_Day",
                new Color(0.18f, 0.19f, 0.22f), new Color(0.95f, 0.78f, 0.16f), new Color(0.92f, 0.94f, 0.96f),
                out Texture2D aspDayAlb, out Texture2D aspDayNrm, out Texture2D aspDayMet);

            GenerateAsphaltTextureSet("Tex_Asphalt_Sunset",
                new Color(0.24f, 0.19f, 0.21f), new Color(1.0f, 0.68f, 0.20f), new Color(0.96f, 0.88f, 0.80f),
                out Texture2D aspSunAlb, out Texture2D aspSunNrm, out Texture2D aspSunMet);

            GenerateAsphaltTextureSet("Tex_Asphalt_Night",
                new Color(0.10f, 0.12f, 0.18f), new Color(0.12f, 0.95f, 1.0f), new Color(0.88f, 0.24f, 0.95f),
                out Texture2D aspNightAlb, out Texture2D aspNightNrm, out Texture2D aspNightMet);

            // 2. Wood Bridge Planks PBR Textures
            GenerateWoodPlankTextureSet("Tex_WoodPlanks",
                out Texture2D woodAlb, out Texture2D woodNrm, out Texture2D woodMet);

            // 3. Stunt Ramp Chevron PBR Textures
            GenerateRampTextureSet("Tex_Ramp_Day", new Color(0.92f, 0.42f, 0.10f), new Color(1.0f, 0.92f, 0.30f),
                out Texture2D rampDayAlb, out Texture2D rampDayNrm, out Texture2D rampDayEmi);

            GenerateRampTextureSet("Tex_Ramp_Sunset", new Color(0.88f, 0.22f, 0.16f), new Color(1.0f, 0.78f, 0.25f),
                out Texture2D rampSunAlb, out Texture2D rampSunNrm, out Texture2D rampSunEmi);

            GenerateRampTextureSet("Tex_Ramp_Neon", new Color(0.16f, 0.08f, 0.28f), new Color(1.0f, 0.18f, 0.86f),
                out Texture2D rampNeonAlb, out Texture2D rampNeonNrm, out Texture2D rampNeonEmi);

            // 4. Boost Pad Chevron Texture
            GenerateRampTextureSet("Tex_BoostPad", new Color(0.06f, 0.45f, 0.62f), new Color(0.15f, 1.0f, 1.0f),
                out Texture2D boostAlb, out Texture2D boostNrm, out Texture2D boostEmi);

            // 5. Terrain / Rock PBR Textures
            GenerateRockTerrainTextureSet("Tex_Rock_Alpine",
                new Color(0.24f, 0.36f, 0.25f), new Color(0.38f, 0.37f, 0.36f), new Color(0.88f, 0.92f, 0.96f),
                out Texture2D rockDayAlb, out Texture2D rockDayNrm);

            GenerateRockTerrainTextureSet("Tex_Rock_Mesa",
                new Color(0.62f, 0.30f, 0.18f), new Color(0.46f, 0.22f, 0.15f), new Color(0.86f, 0.56f, 0.32f),
                out Texture2D rockSunAlb, out Texture2D rockSunNrm);

            GenerateRockTerrainTextureSet("Tex_Rock_Night",
                new Color(0.11f, 0.13f, 0.22f), new Color(0.18f, 0.16f, 0.30f), new Color(0.32f, 0.42f, 0.65f),
                out Texture2D rockNightAlb, out Texture2D rockNightNrm);

            // 6. Concrete Pillar Texture
            GenerateConcreteTextureSet("Tex_Concrete", out Texture2D concAlb, out Texture2D concNrm);

            AssetDatabase.Refresh();

            PBRMaterialPack pack = new PBRMaterialPack();
            pack.asphaltDay = CreatePBRMat("Mat_PBR_Asphalt_Day", Color.white, aspDayAlb, aspDayNrm, aspDayMet, null, 0.15f, 0.52f, Vector2.one);
            pack.asphaltSunset = CreatePBRMat("Mat_PBR_Asphalt_Sunset", Color.white, aspSunAlb, aspSunNrm, aspSunMet, null, 0.18f, 0.56f, Vector2.one);
            pack.asphaltNight = CreatePBRMat("Mat_PBR_Asphalt_Night", Color.white, aspNightAlb, aspNightNrm, aspNightMet, null, 0.25f, 0.72f, Vector2.one);

            pack.woodBridge = CreatePBRMat("Mat_PBR_WoodBridge", Color.white, woodAlb, woodNrm, woodMet, null, 0.05f, 0.32f, Vector2.one);

            pack.rampDay = CreatePBRMat("Mat_PBR_Ramp_Day", Color.white, rampDayAlb, rampDayNrm, null, rampDayEmi, 0.35f, 0.62f, Vector2.one, new Color(1.0f, 0.75f, 0.20f) * 1.1f);
            pack.rampSunset = CreatePBRMat("Mat_PBR_Ramp_Sunset", Color.white, rampSunAlb, rampSunNrm, null, rampSunEmi, 0.35f, 0.65f, Vector2.one, new Color(1.0f, 0.50f, 0.15f) * 1.3f);
            pack.rampNeon = CreatePBRMat("Mat_PBR_Ramp_Neon", Color.white, rampNeonAlb, rampNeonNrm, null, rampNeonEmi, 0.45f, 0.80f, Vector2.one, new Color(1.0f, 0.20f, 0.88f) * 2.2f);

            pack.boostPad = CreatePBRMat("Mat_PBR_BoostPad", Color.white, boostAlb, boostNrm, null, boostEmi, 0.4f, 0.85f, Vector2.one, new Color(0.12f, 0.96f, 1.0f) * 2.4f);

            pack.railSteel = CreatePBRMat("Mat_PBR_RailSteel", new Color(0.92f, 0.76f, 0.18f), concAlb, concNrm, null, null, 0.65f, 0.68f, new Vector2(1f, 4f));
            pack.railNeon = CreatePBRMat("Mat_PBR_RailNeon", new Color(0.12f, 0.92f, 1.0f), null, null, null, null, 0.5f, 0.9f, Vector2.one, new Color(0.10f, 0.92f, 1.0f) * 2.2f);
            pack.pillarConcrete = CreatePBRMat("Mat_PBR_PillarConcrete", new Color(0.76f, 0.78f, 0.82f), concAlb, concNrm, null, null, 0.05f, 0.25f, new Vector2(2f, 6f));

            pack.terrainDay = CreatePBRMat("Mat_PBR_Terrain_Day", Color.white, rockDayAlb, rockDayNrm, null, null, 0.02f, 0.22f, new Vector2(26f, 26f));
            pack.terrainSunset = CreatePBRMat("Mat_PBR_Terrain_Sunset", Color.white, rockSunAlb, rockSunNrm, null, null, 0.02f, 0.24f, new Vector2(26f, 26f));
            pack.terrainNight = CreatePBRMat("Mat_PBR_Terrain_Night", Color.white, rockNightAlb, rockNightNrm, null, null, 0.08f, 0.35f, new Vector2(26f, 26f));

            pack.rockDay = CreatePBRMat("Mat_PBR_Rock_Day", new Color(0.86f, 0.88f, 0.90f), rockDayAlb, rockDayNrm, null, null, 0.05f, 0.28f, new Vector2(2f, 2f));
            pack.rockSunset = CreatePBRMat("Mat_PBR_Rock_Sunset", new Color(0.95f, 0.84f, 0.78f), rockSunAlb, rockSunNrm, null, null, 0.05f, 0.26f, new Vector2(2f, 2f));
            pack.rockNight = CreatePBRMat("Mat_PBR_Rock_Night", new Color(0.75f, 0.80f, 0.96f), rockNightAlb, rockNightNrm, null, null, 0.12f, 0.38f, new Vector2(2f, 2f));

            pack.pineTrunk = CreatePBRMat("Mat_PBR_PineTrunk", new Color(0.42f, 0.28f, 0.18f), woodAlb, woodNrm, null, null, 0.0f, 0.18f, new Vector2(1f, 3f));
            pack.pineFoliageDay = CreateWindFoliageMat("Mat_WindFoliage_Day", new Color(0.11f, 0.34f, 0.15f), new Color(0.28f, 0.56f, 0.22f));
            pack.pineFoliageSunset = CreateWindFoliageMat("Mat_WindFoliage_Sunset", new Color(0.22f, 0.30f, 0.14f), new Color(0.68f, 0.44f, 0.16f));
            pack.pineFoliageNight = CreateWindFoliageMat("Mat_WindFoliage_Night", new Color(0.06f, 0.18f, 0.22f), new Color(0.14f, 0.42f, 0.52f));

            pack.cloudMat = CreatePBRMat("Mat_PBR_Cloud", new Color(0.97f, 0.98f, 1.0f), null, null, null, null, 0.0f, 0.12f, Vector2.one);
            pack.checkpointIdle = CreatePBRMat("Mat_PBR_CheckpointIdle", new Color(1.0f, 0.58f, 0.12f), null, null, null, null, 0.4f, 0.75f, Vector2.one, new Color(1.0f, 0.50f, 0.08f) * 1.4f);
            pack.finishWhite = CreatePBRMat("Mat_PBR_FinishWhite", new Color(0.96f, 0.96f, 0.98f), null, null, null, null, 0.1f, 0.55f, Vector2.one);
            pack.finishBlack = CreatePBRMat("Mat_PBR_FinishBlack", new Color(0.08f, 0.08f, 0.10f), null, null, null, null, 0.2f, 0.55f, Vector2.one);

            pack.garageStage = CreatePBRMat("Mat_PBR_GarageStage", new Color(0.18f, 0.20f, 0.26f), aspNightAlb, aspNightNrm, aspNightMet, null, 0.62f, 0.76f, new Vector2(2f, 2f));
            pack.garageRing = CreatePBRMat("Mat_PBR_GarageRing", new Color(0.15f, 0.88f, 1.0f), null, null, null, null, 0.5f, 0.9f, Vector2.one, new Color(0.15f, 0.88f, 1.0f) * 2.5f);

            pack.skyboxDay = CreateProceduralSkybox("Mat_Sky_Day", new Color(0.32f, 0.58f, 0.94f), new Color(0.38f, 0.44f, 0.50f), 1.05f, 1.32f, 0.055f);
            pack.skyboxSunset = CreateProceduralSkybox("Mat_Sky_Sunset", new Color(0.95f, 0.48f, 0.24f), new Color(0.28f, 0.18f, 0.22f), 2.1f, 1.18f, 0.09f);
            pack.skyboxNight = CreateProceduralSkybox("Mat_Sky_Night", new Color(0.05f, 0.09f, 0.22f), new Color(0.03f, 0.04f, 0.09f), 0.42f, 0.65f, 0.03f);

            return pack;
        }

        public static RealisticMeshPack GenerateAllRealisticMeshes()
        {
            EnsureFolder(MeshFolder);
            RealisticMeshPack m = new RealisticMeshPack();
            m.torusTire = SaveOrReplaceMesh("Mesh_BMX_TorusTire.asset", BuildTorusMesh(0.295f, 0.055f, 24, 12));
            m.pineTrunkLOD0 = SaveOrReplaceMesh("Mesh_PineTrunk_LOD0.asset", BuildTaperedCylinderMesh(0.24f, 0.12f, 3.2f, 7));
            m.pineFoliageLOD0 = SaveOrReplaceMesh("Mesh_PineFoliage_LOD0.asset", BuildLayeredPineFoliageMesh(3, 8));
            m.pineFoliageLOD1 = SaveOrReplaceMesh("Mesh_PineFoliage_LOD1.asset", BuildLayeredPineFoliageMesh(2, 6));
            m.pineFoliageLOD2 = SaveOrReplaceMesh("Mesh_PineFoliage_LOD2.asset", BuildLayeredPineFoliageMesh(1, 4));
            m.naturalRock = SaveOrReplaceMesh("Mesh_NaturalRock.asset", BuildNaturalRockMesh(1.0f, 2));
            m.cloudCluster = SaveOrReplaceMesh("Mesh_CloudCluster.asset", BuildCloudClusterMesh());
            return m;
        }

        // =========================================================================
        // SPLINE ROAD MESH BUILDER (Smooth Catmull-Rom Curved Road + Curbs)
        // =========================================================================
        public static Mesh BuildSplineRoadMesh(string assetName, Vector3[] controlPts, float width, float thickness, int subdivisionsPerSeg)
        {
            List<Vector3> spine = SampleCatmullRom(controlPts, subdivisionsPerSeg);
            int count = spine.Count;
            if (count < 2) return null;

            // Cross section per ring (6 vertices: outerL-bot, curbL-top, roadL, roadR, curbR-top, outerR-bot)
            float halfW = width * 0.5f;
            float curbW = 0.42f;
            float curbH = 0.14f;

            Vector3[] verts = new Vector3[count * 10];
            Vector2[] uvs = new Vector2[count * 10];
            List<int> tris = new List<int>();

            float cumDist = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = spine[i];
                if (i > 0) cumDist += Vector3.Distance(spine[i - 1], pos);

                Vector3 tangent = i == 0
                    ? (spine[1] - spine[0]).normalized
                    : (i == count - 1 ? (spine[count - 1] - spine[count - 2]).normalized : (spine[i + 1] - spine[i - 1]).normalized);

                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                if (right.sqrMagnitude < 0.001f) right = Vector3.right;
                Vector3 up = Vector3.Cross(tangent, right).normalized;

                float vCoord = cumDist * 0.14f;
                int b = i * 10;

                // Top road surface (clean UV 0..1 across width)
                verts[b + 0] = pos - right * halfW;
                uvs[b + 0] = new Vector2(0f, vCoord);
                verts[b + 1] = pos + right * halfW;
                uvs[b + 1] = new Vector2(1f, vCoord);

                // Left curb & outer skirt
                verts[b + 2] = pos - right * (halfW + curbW) + up * curbH;
                uvs[b + 2] = new Vector2(0f, vCoord);
                verts[b + 3] = pos - right * halfW;
                uvs[b + 3] = new Vector2(0.08f, vCoord);

                // Right curb & outer skirt
                verts[b + 4] = pos + right * halfW;
                uvs[b + 4] = new Vector2(0.92f, vCoord);
                verts[b + 5] = pos + right * (halfW + curbW) + up * curbH;
                uvs[b + 5] = new Vector2(1f, vCoord);

                // Left side wall (downwards)
                verts[b + 6] = pos - right * (halfW + curbW) + up * curbH;
                uvs[b + 6] = new Vector2(0f, vCoord);
                verts[b + 7] = pos - right * (halfW + 0.15f) - up * thickness;
                uvs[b + 7] = new Vector2(0.25f, vCoord);

                // Right side wall (downwards)
                verts[b + 8] = pos + right * (halfW + curbW) + up * curbH;
                uvs[b + 8] = new Vector2(0.75f, vCoord);
                verts[b + 9] = pos + right * (halfW + 0.15f) - up * thickness;
                uvs[b + 9] = new Vector2(1f, vCoord);

                if (i < count - 1)
                {
                    int n = (i + 1) * 10;
                    // Top surface
                    AddQuad(tris, b + 0, n + 0, n + 1, b + 1);
                    // Left curb bevel
                    AddQuad(tris, b + 2, n + 2, n + 3, b + 3);
                    // Right curb bevel
                    AddQuad(tris, b + 4, n + 4, n + 5, b + 5);
                    // Left outer wall
                    AddQuad(tris, b + 7, n + 7, n + 6, b + 6);
                    // Right outer wall
                    AddQuad(tris, b + 8, n + 8, n + 9, b + 9);
                    // Bottom deck
                    AddQuad(tris, b + 9, n + 9, n + 7, b + 7);
                }
            }

            Mesh mesh = new Mesh { name = assetName };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return SaveOrReplaceMesh(assetName + ".asset", mesh);
        }

        // =========================================================================
        // NATURAL VALLEY TERRAIN MESH (Multi-Octave Perlin Noise Mountains)
        // =========================================================================
        public static Mesh BuildValleyTerrainMesh(string assetName, float widthX, float lengthZ, int resX, int resZ, float seed)
        {
            Vector3[] verts = new Vector3[(resX + 1) * (resZ + 1)];
            Vector2[] uvs = new Vector2[verts.Length];
            int[] tris = new int[resX * resZ * 6];

            int vi = 0;
            for (int z = 0; z <= resZ; z++)
            {
                float tz = (float)z / resZ;
                float worldZ = -120f + tz * lengthZ;
                for (int x = 0; x <= resX; x++)
                {
                    float tx = (float)x / resX;
                    float worldX = (tx - 0.5f) * widthX;

                    // Canyon depression in the center under the sky-track, dramatic alpine ridges on both sides
                    float distFromCenter = Mathf.Abs(worldX);
                    float ridgeMask = Mathf.SmoothStep(28f, 185f, distFromCenter);

                    float n1 = Mathf.PerlinNoise((worldX + seed) * 0.008f, (worldZ + seed) * 0.008f);
                    float n2 = Mathf.PerlinNoise((worldX - seed) * 0.022f, (worldZ + seed) * 0.022f) * 0.45f;
                    float n3 = Mathf.PerlinNoise((worldX + seed) * 0.055f, (worldZ - seed) * 0.055f) * 0.16f;
                    float ridgeNoise = Mathf.Pow(Mathf.Clamp01(n1 + n2 * 0.6f), 1.45f);

                    float baseValleyY = -36f + n1 * 9f + n3 * 5f;
                    float mountainH = ridgeMask * (110f * ridgeNoise + 18f * n2);
                    float y = baseValleyY + mountainH;

                    verts[vi] = new Vector3(worldX, y, worldZ);
                    uvs[vi] = new Vector2(tx, tz);
                    vi++;
                }
            }

            int ti = 0;
            for (int z = 0; z < resZ; z++)
            {
                for (int x = 0; x < resX; x++)
                {
                    int i0 = z * (resX + 1) + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + (resX + 1);
                    int i3 = i2 + 1;

                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            Mesh mesh = new Mesh { name = assetName };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return SaveOrReplaceMesh(assetName + ".asset", mesh);
        }

        // =========================================================================
        // PROCEDURAL PBR TEXTURES (ALBEDO + NORMAL + METALLIC/SMOOTHNESS + EMISSION)
        // =========================================================================
        private static void GenerateAsphaltTextureSet(string prefix, Color baseCol, Color centerLineCol, Color edgeLineCol,
            out Texture2D alb, out Texture2D nrm, out Texture2D met)
        {
            const int size = 512;
            Texture2D aTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D mTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] height = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float grain = Mathf.PerlinNoise(u * 64f, v * 64f) * 0.55f + Mathf.PerlinNoise(u * 140f, v * 140f) * 0.45f;
                    float patch = Mathf.PerlinNoise(u * 7f + 3.1f, v * 7f + 1.7f);

                    // Tire track wear slightly darker & smoother near u=0.28 and u=0.72
                    float wear = Mathf.Exp(-Mathf.Pow((u - 0.28f) * 10f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.72f) * 10f, 2f));

                    // Subtle road cracks
                    float crackNoise = Mathf.Abs(Mathf.PerlinNoise(u * 16f + 9f, v * 16f) - 0.5f);
                    float crack = crackNoise < 0.014f ? (1f - crackNoise / 0.014f) : 0f;

                    Color col = baseCol * (0.78f + grain * 0.34f - wear * 0.14f - crack * 0.35f);
                    col *= (0.90f + patch * 0.18f);

                    // Double dashed center lines & crisp outer white edge lines
                    bool centerDash = (v % 0.25f) < 0.14f;
                    if (centerDash && (Mathf.Abs(u - 0.486f) < 0.008f || Mathf.Abs(u - 0.514f) < 0.008f))
                    {
                        col = Color.Lerp(col, centerLineCol, 0.88f);
                    }
                    if (Mathf.Abs(u - 0.055f) < 0.012f || Mathf.Abs(u - 0.945f) < 0.012f)
                    {
                        col = Color.Lerp(col, edgeLineCol, 0.90f);
                    }

                    aTex.SetPixel(x, y, col);

                    float hVal = grain * 0.7f - crack * 0.55f - wear * 0.12f;
                    height[x, y] = hVal;

                    // Channel packed Metallic (R) + Smoothness (A)
                    float smooth = Mathf.Clamp01(0.28f + wear * 0.32f + (patch > 0.72f ? 0.22f : 0f) - grain * 0.15f);
                    mTex.SetPixel(x, y, new Color(0.08f, 0f, 0f, smooth));
                }
            }

            Texture2D nTex = BuildNormalMapFromHeight(height, size, 3.2f);
            alb = SaveTexturePNG($"{TexFolder}/{prefix}_Albedo.png", aTex, isNormal: false);
            nrm = SaveTexturePNG($"{TexFolder}/{prefix}_Normal.png", nTex, isNormal: true);
            met = SaveTexturePNG($"{TexFolder}/{prefix}_MetSmooth.png", mTex, isNormal: false);
        }

        private static void GenerateWoodPlankTextureSet(string prefix, out Texture2D alb, out Texture2D nrm, out Texture2D met)
        {
            const int size = 512;
            Texture2D aTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D mTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] height = new float[size, size];

            int plankCount = 12;
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                float plankF = v * plankCount;
                int plankId = Mathf.FloorToInt(plankF);
                float localV = plankF - plankId;
                float gap = (localV < 0.045f || localV > 0.955f) ? 1f : 0f;

                float plankTint = 0.85f + Mathf.PerlinNoise(plankId * 3.7f, 1.2f) * 0.30f;

                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float grain = Mathf.PerlinNoise(u * 12f + plankId * 5.3f, v * 90f);
                    float fineGrain = Mathf.PerlinNoise(u * 40f, v * 180f) * 0.35f;

                    Color woodBase = new Color(0.54f, 0.35f, 0.19f) * plankTint;
                    Color col = woodBase * (0.75f + grain * 0.38f + fineGrain * 0.12f);

                    // Darken plank seams & bolt rivets on edges
                    if (gap > 0.5f) col *= 0.25f;
                    bool bolt = Mathf.Abs(localV - 0.5f) < 0.07f && (Mathf.Abs(u - 0.08f) < 0.012f || Mathf.Abs(u - 0.92f) < 0.012f);
                    if (bolt) col = new Color(0.22f, 0.23f, 0.25f);

                    aTex.SetPixel(x, y, col);
                    height[x, y] = (1f - gap * 0.85f) * (0.55f + grain * 0.35f) + (bolt ? 0.25f : 0f);
                    mTex.SetPixel(x, y, new Color(bolt ? 0.85f : 0.02f, 0f, 0f, bolt ? 0.65f : 0.22f + grain * 0.15f));
                }
            }

            Texture2D nTex = BuildNormalMapFromHeight(height, size, 4.0f);
            alb = SaveTexturePNG($"{TexFolder}/{prefix}_Albedo.png", aTex, false);
            nrm = SaveTexturePNG($"{TexFolder}/{prefix}_Normal.png", nTex, true);
            met = SaveTexturePNG($"{TexFolder}/{prefix}_MetSmooth.png", mTex, false);
        }

        private static void GenerateRampTextureSet(string prefix, Color panelCol, Color chevronCol,
            out Texture2D alb, out Texture2D nrm, out Texture2D emi)
        {
            const int size = 512;
            Texture2D aTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D eTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] height = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;

                    // Industrial diamond-plate tread bump
                    float d1 = Mathf.Abs(Mathf.Sin((u + v) * 90f));
                    float d2 = Mathf.Abs(Mathf.Sin((u - v) * 90f));
                    float diamond = (d1 * d2) > 0.72f ? 0.35f : 0f;
                    float noise = Mathf.PerlinNoise(u * 48f, v * 48f) * 0.18f;

                    // Forward-pointing chevron arrow pattern
                    float distMid = Mathf.Abs(u - 0.5f);
                    float chevPhase = (v * 3.0f - distMid * 1.45f + 10f) % 1.0f;
                    bool isChevron = distMid < 0.34f && chevPhase < 0.26f;

                    // Hazard diagonal border stripes
                    bool isBorder = u < 0.075f || u > 0.925f;
                    bool hazardDark = ((u + v) * 14f) % 1f < 0.5f;

                    Color col = panelCol * (0.85f + noise + diamond * 0.2f);
                    Color emit = Color.black;

                    if (isBorder)
                    {
                        col = hazardDark ? new Color(0.10f, 0.10f, 0.12f) : chevronCol;
                    }
                    else if (isChevron)
                    {
                        col = chevronCol;
                        emit = chevronCol;
                    }

                    aTex.SetPixel(x, y, col);
                    eTex.SetPixel(x, y, emit);
                    height[x, y] = 0.45f + diamond + noise * 0.4f + (isChevron ? 0.15f : 0f);
                }
            }

            Texture2D nTex = BuildNormalMapFromHeight(height, size, 3.6f);
            alb = SaveTexturePNG($"{TexFolder}/{prefix}_Albedo.png", aTex, false);
            nrm = SaveTexturePNG($"{TexFolder}/{prefix}_Normal.png", nTex, true);
            emi = SaveTexturePNG($"{TexFolder}/{prefix}_Emission.png", eTex, false);
        }

        private static void GenerateRockTerrainTextureSet(string prefix, Color grassOrSand, Color rockCol, Color highlightCol,
            out Texture2D alb, out Texture2D nrm)
        {
            const int size = 512;
            Texture2D aTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] height = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float n1 = Mathf.PerlinNoise(u * 10f, v * 10f);
                    float n2 = Mathf.PerlinNoise(u * 28f + 4.3f, v * 28f + 1.9f);
                    float strata = Mathf.Sin((v * 14f + n1 * 2.5f) * Mathf.PI) * 0.5f + 0.5f;
                    float detail = Mathf.PerlinNoise(u * 90f, v * 90f);

                    Color c = Color.Lerp(grassOrSand, rockCol, Mathf.SmoothStep(0.30f, 0.72f, n1 * 0.7f + strata * 0.3f));
                    c = Color.Lerp(c, highlightCol, Mathf.SmoothStep(0.70f, 0.94f, n2 * 0.7f + detail * 0.3f) * 0.45f);
                    c *= (0.85f + detail * 0.28f);

                    aTex.SetPixel(x, y, c);
                    height[x, y] = n1 * 0.45f + n2 * 0.35f + detail * 0.2f;
                }
            }

            Texture2D nTex = BuildNormalMapFromHeight(height, size, 4.5f);
            alb = SaveTexturePNG($"{TexFolder}/{prefix}_Albedo.png", aTex, false);
            nrm = SaveTexturePNG($"{TexFolder}/{prefix}_Normal.png", nTex, true);
        }

        private static void GenerateConcreteTextureSet(string prefix, out Texture2D alb, out Texture2D nrm)
        {
            const int size = 256;
            Texture2D aTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] height = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float n = Mathf.PerlinNoise(u * 24f, v * 24f) * 0.6f + Mathf.PerlinNoise(u * 70f, v * 70f) * 0.4f;
                    float seam = (Mathf.Abs((v * 4f) % 1f) < 0.025f) ? 0.22f : 0f;
                    float g = 0.72f + n * 0.22f - seam;
                    aTex.SetPixel(x, y, new Color(g, g, g * 1.02f, 1f));
                    height[x, y] = n - seam;
                }
            }
            Texture2D nTex = BuildNormalMapFromHeight(height, size, 2.5f);
            alb = SaveTexturePNG($"{TexFolder}/{prefix}_Albedo.png", aTex, false);
            nrm = SaveTexturePNG($"{TexFolder}/{prefix}_Normal.png", nTex, true);
        }

        private static Texture2D BuildNormalMapFromHeight(float[,] h, int size, float strength)
        {
            Texture2D nTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (h[xp, y] - h[xm, y]) * strength;
                    float dy = (h[x, yp] - h[x, ym]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nTex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            return nTex;
        }

        private static Texture2D SaveTexturePNG(string assetPath, Texture2D tex, bool isNormal)
        {
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(assetPath, png);
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // =========================================================================
        // REALISTIC 3D MESH PRIMITIVES (Torus Tire, Pine Trees, Natural Rock, Clouds)
        // =========================================================================
        private static Mesh BuildTorusMesh(float majorR, float minorR, int majorSegs, int minorSegs)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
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

                    // Oriented in YZ plane (wheel rolls around local X axis!)
                    float x = minorR * sinV;
                    float y = (majorR + minorR * cosV) * sinU;
                    float z = (majorR + minorR * cosV) * cosU;

                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2((float)i / majorSegs * 8f, (float)j / minorSegs));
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

            Mesh mesh = new Mesh { name = "BMX_TorusTire" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildTaperedCylinderMesh(float rBot, float rTop, float height, int sides)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int i = 0; i <= sides; i++)
            {
                float a = (float)i / sides * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts.Add(new Vector3(c * rBot, 0f, s * rBot));
                uvs.Add(new Vector2((float)i / sides, 0f));
                verts.Add(new Vector3(c * rTop, height, s * rTop));
                uvs.Add(new Vector2((float)i / sides, 1f));
            }
            for (int i = 0; i < sides; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 3);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
            Mesh m = new Mesh { name = "PineTrunk" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildLayeredPineFoliageMesh(int tiers, int sides)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int t = 0; t < tiers; t++)
            {
                float frac = (float)t / Mathf.Max(1, tiers);
                float baseY = 1.8f + frac * 3.8f;
                float tipY = baseY + (tiers == 1 ? 6.5f : 3.4f - frac * 0.8f);
                float radius = Mathf.Lerp(2.35f, 1.15f, frac);

                int tipIdx = verts.Count;
                verts.Add(new Vector3(0f, tipY, 0f));

                int ringStart = verts.Count;
                for (int i = 0; i < sides; i++)
                {
                    float ang = (float)i / sides * Mathf.PI * 2f + t * 0.4f;
                    float jitter = 0.88f + ((i * 7 + t * 3) % 5) * 0.055f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * radius * jitter, baseY, Mathf.Sin(ang) * radius * jitter));
                }

                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    tris.Add(tipIdx);
                    tris.Add(ringStart + next);
                    tris.Add(ringStart + i);
                }
            }

            Mesh m = new Mesh { name = $"PineFoliage_{tiers}T" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildNaturalRockMesh(float radius, int detail)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh src = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(temp);

            Vector3[] verts = src.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i].normalized;
                float n = Mathf.PerlinNoise(v.x * 2.4f + 5.1f, v.z * 2.4f + v.y * 1.9f + 2.3f);
                float n2 = Mathf.PerlinNoise(v.y * 4.5f + 1.4f, v.x * 4.5f + 8.2f);
                float r = radius * (0.72f + n * 0.45f + n2 * 0.18f);
                v *= r;
                if (v.y < -0.35f) v.y *= 0.55f; // Flat base so rocks sit nicely on hills
                verts[i] = v;
            }
            src.vertices = verts;
            src.RecalculateNormals();
            src.RecalculateBounds();
            src.name = "NaturalRock";
            return src;
        }

        private static Mesh BuildCloudClusterMesh()
        {
            List<CombineInstance> parts = new List<CombineInstance>();
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh sphere = temp.GetComponent<MeshFilter>().sharedMesh;

            Vector4[] puffs =
            {
                new Vector4(0f, 0f, 0f, 1.0f),
                new Vector4(-0.9f, -0.15f, 0.2f, 0.72f),
                new Vector4(0.95f, -0.12f, -0.15f, 0.76f),
                new Vector4(0.25f, 0.35f, 0.25f, 0.65f),
                new Vector4(-0.35f, 0.28f, -0.3f, 0.62f)
            };

            foreach (Vector4 p in puffs)
            {
                CombineInstance ci = new CombineInstance
                {
                    mesh = sphere,
                    transform = Matrix4x4.TRS(new Vector3(p.x * 4.5f, p.y * 2.2f, p.z * 3.5f), Quaternion.identity,
                        new Vector3(p.w * 7.5f, p.w * 3.4f, p.w * 5.8f))
                };
                parts.Add(ci);
            }

            Object.DestroyImmediate(temp);
            Mesh combined = new Mesh { name = "CloudCluster" };
            combined.CombineMeshes(parts.ToArray(), true, true);
            combined.RecalculateNormals();
            combined.RecalculateBounds();
            return combined;
        }

        // =========================================================================
        // MATERIAL & SPLINE HELPERS
        // =========================================================================
        private static Material CreatePBRMat(string matName, Color tint, Texture2D albedo, Texture2D normal,
            Texture2D metSmooth, Texture2D emission, float metallic, float smoothness, Vector2 tiling, Color? emissionColor = null)
        {
            string path = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }

            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                if (normal != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_BumpScale", 1.15f);
                }
            }
            if (mat.HasProperty("_MetallicGlossMap") && metSmooth != null)
            {
                mat.SetTexture("_MetallicGlossMap", metSmooth);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (emissionColor.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor.Value);
                if (mat.HasProperty("_EmissionMap") && emission != null) mat.SetTexture("_EmissionMap", emission);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateWindFoliageMat(string matName, Color baseCol, Color tipCol)
        {
            string path = $"{MatFolder}/{matName}.mat";
            Shader sh = Shader.Find("BMX/URP_WindFoliage") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_TipColor")) mat.SetColor("_TipColor", tipCol);
            if (mat.HasProperty("_WindSpeed")) mat.SetFloat("_WindSpeed", 2.0f);
            if (mat.HasProperty("_WindStrength")) mat.SetFloat("_WindStrength", 0.20f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateProceduralSkybox(string matName, Color skyTint, Color groundCol,
            float atmosphereThickness, float exposure, float sunSize)
        {
            string path = $"{MatFolder}/{matName}.mat";
            Shader sh = Shader.Find("Skybox/Procedural");
            if (sh == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
            if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", skyTint);
            if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", groundCol);
            if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", atmosphereThickness);
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", exposure);
            if (mat.HasProperty("_SunSize")) mat.SetFloat("_SunSize", sunSize);
            if (mat.HasProperty("_SunSizeConvergence")) mat.SetFloat("_SunSizeConvergence", 6f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static List<Vector3> SampleCatmullRom(Vector3[] pts, int subdivs)
        {
            List<Vector3> result = new List<Vector3>();
            if (pts == null || pts.Length < 2) return result;

            int steps = Mathf.Max(2, subdivs);
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)];
                Vector3 p1 = pts[i];
                Vector3 p2 = pts[i + 1];
                Vector3 p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];

                int count = (i == pts.Length - 2) ? steps + 1 : steps;
                for (int s = 0; s < count; s++)
                {
                    float t = (float)s / steps;
                    result.Add(EvalCatmullRom(p0, p1, p2, p3, t));
                }
            }
            return result;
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

        private static void AddQuad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }

        private static Mesh SaveOrReplaceMesh(string fileName, Mesh mesh)
        {
            string path = $"{MeshFolder}/{fileName}";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
