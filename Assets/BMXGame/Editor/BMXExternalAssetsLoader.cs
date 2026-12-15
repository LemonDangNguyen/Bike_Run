#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BMXGame.EditorTools
{
    /// <summary>
    /// Imports and converts downloaded CC0 Poly Haven assets (Real 360 HDRIs, Photogrammetry PBR Textures,
    /// and Real 3D FBX Models) into clean, mobile-ready URP/Lit Materials and Prefabs with zero pink shaders!
    /// </summary>
    public static class BMXExternalAssetsLoader
    {
        public const string ExtRoot = "Assets/BMXGame/ExternalAssets";
        public const string MatFolder = "Assets/BMXGame/Materials/RealPBR";
        public const string PrefabFolder = "Assets/BMXGame/Prefabs/Props";

        public struct RealAssetLibrary
        {
            // Real 360 HDRI Skyboxes
            public Material skyAlpsDay;
            public Material skySunset;
            public Material skyNight;
            public Material skyStudio;

            // Real Photogrammetry PBR Materials
            public Material asphaltDay;
            public Material asphaltSunset;
            public Material asphaltNight;
            public Material woodBridge;
            public Material rampDay;
            public Material rampSunset;
            public Material rampNight;
            public Material terrainAlpine;
            public Material terrainSunset;
            public Material terrainNight;
            public Material concretePillar;
            public Material garageFloor;

            // Real PBR Maps for Modular BMX Bike & Rider (No plastic look!)
            public Texture2D bikeMetalAlb;
            public Texture2D bikeMetalNrm;
            public Texture2D bikeTireAlb;
            public Texture2D bikeTireNrm;
            public Texture2D riderFabricAlb;
            public Texture2D riderFabricNrm;

            // Real 3D Photogrammetry FBX Prefabs (URP Ready)
            public GameObject barrierPrefab;
            public GameObject barrelPrefab;
            public GameObject boulderPrefab;
            public GameObject moonRockPrefab;
            public GameObject pineTreePrefab;
            public GameObject fernPrefab;
            public GameObject grassPrefab;
        }

        public static RealAssetLibrary LoadAndPrepareAll()
        {
            EnsureFolder("Assets/BMXGame/Materials");
            EnsureFolder(MatFolder);
            EnsureFolder("Assets/BMXGame/Prefabs");
            EnsureFolder(PrefabFolder);

            ConfigureAllExternalImporters();
            AssetDatabase.Refresh();

            RealAssetLibrary lib = new RealAssetLibrary();

            // 1. Real 360 HDRI Skyboxes
            lib.skyAlpsDay = BuildPanoramicSkyMat("Mat_HDRI_AlpsDay", $"{ExtRoot}/HDRIs/alps_field_1k.hdr", 1.12f, 30f);
            lib.skySunset = BuildPanoramicSkyMat("Mat_HDRI_Sunset", $"{ExtRoot}/HDRIs/belfast_sunset_puresky_1k.hdr", 1.05f, 110f);
            lib.skyNight = BuildPanoramicSkyMat("Mat_HDRI_Night", $"{ExtRoot}/HDRIs/blaubeuren_night_1k.hdr", 1.35f, 0f);
            lib.skyStudio = BuildPanoramicSkyMat("Mat_HDRI_Studio", $"{ExtRoot}/HDRIs/blue_photo_studio_1k.hdr", 0.95f, 180f);

            // 2. Real PBR Environment Materials
            lib.asphaltDay = BuildPBRFromFolder("Mat_Real_AsphaltDay", "asphalt_track", Color.white, 0.05f, 0.42f, new Vector2(1f, 1f), 1.35f);
            lib.asphaltSunset = BuildPBRFromFolder("Mat_Real_AsphaltSunset", "asphalt_track", new Color(1.0f, 0.90f, 0.84f), 0.06f, 0.45f, new Vector2(1f, 1f), 1.35f);
            lib.asphaltNight = BuildPBRFromFolder("Mat_Real_AsphaltNight", "asphalt_track", new Color(0.62f, 0.68f, 0.82f), 0.14f, 0.64f, new Vector2(1f, 1f), 1.35f);

            lib.woodBridge = BuildPBRFromFolder("Mat_Real_WoodBridge", "brown_planks_05", Color.white, 0.02f, 0.30f, new Vector2(1.4f, 1.4f), 1.45f);

            lib.rampDay = BuildPBRFromFolder("Mat_Real_RampDay", "metal_plate_02", new Color(1.0f, 0.68f, 0.34f), 0.55f, 0.58f, new Vector2(2f, 2f), 1.25f);
            lib.rampSunset = BuildPBRFromFolder("Mat_Real_RampSunset", "metal_plate_02", new Color(1.0f, 0.48f, 0.32f), 0.58f, 0.60f, new Vector2(2f, 2f), 1.25f);
            lib.rampNight = BuildPBRFromFolder("Mat_Real_RampNight", "metal_plate_02", new Color(0.75f, 0.32f, 0.96f), 0.65f, 0.72f, new Vector2(2f, 2f), 1.25f, new Color(0.52f, 0.12f, 0.75f));

            lib.terrainAlpine = BuildPBRFromFolder("Mat_Real_TerrainAlpine", "aerial_grass_rock", Color.white, 0.0f, 0.22f, new Vector2(36f, 36f), 1.35f);
            lib.terrainSunset = BuildPBRFromFolder("Mat_Real_TerrainSunset", "aerial_rocks_02", new Color(1.0f, 0.76f, 0.58f), 0.0f, 0.20f, new Vector2(34f, 34f), 1.4f);
            lib.terrainNight = BuildPBRFromFolder("Mat_Real_TerrainNight", "cliff_side", new Color(0.45f, 0.52f, 0.70f), 0.04f, 0.28f, new Vector2(34f, 34f), 1.4f);

            lib.concretePillar = BuildPBRFromFolder("Mat_Real_Concrete", "brushed_concrete", Color.white, 0.02f, 0.25f, new Vector2(2f, 6f), 1.2f);
            lib.garageFloor = BuildPBRFromFolder("Mat_Real_GarageFloor", "asphalt_track", new Color(0.70f, 0.74f, 0.80f), 0.18f, 0.65f, new Vector2(4f, 4f), 1.2f);

            // 3. Real PBR Maps for BMX Bike & Rider
            lib.bikeMetalAlb = LoadTex($"{ExtRoot}/Textures/metal_plate/metal_plate_Diffuse.jpg");
            lib.bikeMetalNrm = LoadTex($"{ExtRoot}/Textures/metal_plate/metal_plate_nor_gl.jpg");
            lib.bikeTireAlb = LoadTex($"{ExtRoot}/Textures/rubber_tiles/rubber_tiles_Diffuse.jpg");
            lib.bikeTireNrm = LoadTex($"{ExtRoot}/Textures/rubber_tiles/rubber_tiles_nor_gl.jpg");
            lib.riderFabricAlb = LoadTex($"{ExtRoot}/Textures/denim_fabric_04/denim_fabric_04_Diffuse.jpg");
            lib.riderFabricNrm = LoadTex($"{ExtRoot}/Textures/denim_fabric_04/denim_fabric_04_nor_gl.jpg");

            // 4. Real 3D Photogrammetry FBX Prefabs (Converted cleanly to URP/Lit Materials)
            lib.barrierPrefab = BuildCleanFBXPrefab("concrete_road_barrier_02", "Prefab_RoadBarrier", false, 0.05f, 0.28f);
            lib.barrelPrefab = BuildCleanFBXPrefab("Barrel_01", "Prefab_Barrel", false, 0.65f, 0.45f);
            lib.boulderPrefab = BuildCleanFBXPrefab("boulder_01", "Prefab_Boulder", false, 0.02f, 0.22f);
            lib.moonRockPrefab = BuildCleanFBXPrefab("moon_rock_01", "Prefab_MoonRock", false, 0.02f, 0.24f);
            lib.pineTreePrefab = BuildCleanFBXPrefab("pine_sapling_small", "Prefab_RealPine", true, 0.0f, 0.24f);
            lib.fernPrefab = BuildCleanFBXPrefab("fern_02", "Prefab_RealFern", true, 0.0f, 0.25f);
            lib.grassPrefab = BuildCleanFBXPrefab("grass_medium_01", "Prefab_RealGrass", true, 0.0f, 0.22f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return lib;
        }

        private static void ConfigureAllExternalImporters()
        {
            if (!Directory.Exists(ExtRoot)) return;

            string[] files = Directory.GetFiles(ExtRoot, "*.*", SearchOption.AllDirectories);
            foreach (string rawPath in files)
            {
                string ext = Path.GetExtension(rawPath).ToLowerInvariant();
                if (ext == ".meta") continue;

                string assetPath = rawPath.Replace('\\', '/');
                AssetImporter importer = AssetImporter.GetAtPath(assetPath);
                if (importer is TextureImporter ti)
                {
                    bool changed = false;
                    string lowerName = Path.GetFileName(assetPath).ToLowerInvariant();

                    if (ext == ".hdr")
                    {
                        if (ti.textureShape != TextureImporterShape.Texture2D) { ti.textureShape = TextureImporterShape.Texture2D; changed = true; }
                        if (ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
                        if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
                        if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; changed = true; }
                    }
                    else if (lowerName.Contains("_nor_gl") || lowerName.Contains("_normal"))
                    {
                        if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
                        if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; changed = true; }
                        if (ti.anisoLevel < 8) { ti.anisoLevel = 8; changed = true; }
                    }
                    else
                    {
                        if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; changed = true; }
                        if (ti.anisoLevel < 8) { ti.anisoLevel = 8; changed = true; }
                        if (lowerName.Contains("_alpha") || lowerName.Contains("_diff"))
                        {
                            if (!ti.isReadable) { ti.isReadable = true; changed = true; }
                        }
                    }

                    if (changed) ti.SaveAndReimport();
                }
            }
        }

        private static Material BuildPanoramicSkyMat(string matName, string hdrPath, float exposure, float rotation)
        {
            Texture hdrTex = AssetDatabase.LoadAssetAtPath<Texture>(hdrPath);
            if (hdrTex == null) return null;

            Shader sh = Shader.Find("Skybox/Panoramic");
            if (sh == null) return null;

            string path = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", hdrTex);
            if (mat.HasProperty("_Mapping")) mat.SetFloat("_Mapping", 1f); // Latitude Longitude
            if (mat.HasProperty("_ImageType")) mat.SetFloat("_ImageType", 0f); // 360 Degrees
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", exposure);
            if (mat.HasProperty("_Rotation")) mat.SetFloat("_Rotation", rotation);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildPBRFromFolder(string matName, string folderName, Color tint,
            float metallic, float smoothness, Vector2 tiling, float bumpScale, Color? emission = null)
        {
            string dir = $"{ExtRoot}/Textures/{folderName}";
            Texture2D diff = LoadTex($"{dir}/{folderName}_Diffuse.jpg");
            Texture2D norm = LoadTex($"{dir}/{folderName}_nor_gl.jpg");

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string path = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (diff != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", diff);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (norm != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", norm);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildCleanFBXPrefab(string modelFolderName, string prefabName, bool hasFoliageAlpha, float metallic, float smoothness)
        {
            string modelDir = $"{ExtRoot}/Models/{modelFolderName}";
            string fbxPath = $"{modelDir}/{modelFolderName}_1k.fbx";
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null) return null;

            string texDir = $"{modelDir}/textures";
            Material mainMat = BuildModelURPMaterial(modelFolderName, "Main", texDir, "", hasFoliageAlpha, metallic, smoothness);
            Material barkMat = hasFoliageAlpha ? BuildModelURPMaterial(modelFolderName, "Bark", texDir, "bark", false, 0.0f, 0.18f) : null;
            Material leafMat = hasFoliageAlpha ? BuildModelURPMaterial(modelFolderName, "Leaf", texDir, "needle", true, 0.0f, 0.24f) : null;
            if (leafMat == null && hasFoliageAlpha) leafMat = BuildModelURPMaterial(modelFolderName, "Twig", texDir, "twig", true, 0.0f, 0.24f);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            if (instance == null) instance = Object.Instantiate(fbxAsset);
            instance.name = prefabName;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                Material[] shared = r.sharedMaterials;
                Material[] replaced = new Material[shared.Length];
                for (int i = 0; i < shared.Length; i++)
                {
                    string origName = shared[i] != null ? shared[i].name.ToLowerInvariant() : "";
                    if (hasFoliageAlpha && barkMat != null && (origName.Contains("bark") || origName.Contains("trunk") || origName.Contains("wood")))
                    {
                        replaced[i] = barkMat;
                    }
                    else if (hasFoliageAlpha && leafMat != null && (origName.Contains("needle") || origName.Contains("twig") || origName.Contains("leaf") || origName.Contains("branch")))
                    {
                        replaced[i] = leafMat;
                    }
                    else
                    {
                        replaced[i] = mainMat ?? leafMat ?? barkMat;
                    }
                }
                r.sharedMaterials = replaced;
            }

            string prefabPath = $"{PrefabFolder}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
            return saved;
        }

        private static Material BuildModelURPMaterial(string modelName, string suffix, string texDir, string keywordFilter,
            bool alphaClip, float metallic, float smoothness)
        {
            if (!Directory.Exists(texDir)) return null;

            string diffPath = FindTextureFile(texDir, "_diff", keywordFilter);
            if (string.IsNullOrEmpty(diffPath)) return null;

            string normPath = FindTextureFile(texDir, "_nor_gl", keywordFilter);
            string alphaPath = alphaClip ? FindTextureFile(texDir, "_alpha", keywordFilter) : null;
            if (alphaClip && string.IsNullOrEmpty(alphaPath)) alphaPath = FindTextureFile(texDir, "_mask", keywordFilter);

            Texture2D diffTex = LoadTex(diffPath);
            Texture2D normTex = !string.IsNullOrEmpty(normPath) ? LoadTex(normPath) : null;
            Texture2D finalBaseMap = diffTex;

            if (alphaClip && diffTex != null && !string.IsNullOrEmpty(alphaPath))
            {
                Texture2D alphaTex = LoadTex(alphaPath);
                if (alphaTex != null)
                {
                    finalBaseMap = CombineRGBWithAlpha($"{MatFolder}/Tex_{modelName}_{suffix}_RGBA.png", diffTex, alphaTex);
                }
            }

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string matPath = $"{MatFolder}/Mat_FBX_{modelName}_{suffix}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;

            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (finalBaseMap != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", finalBaseMap);
            if (normTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normTex);
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.15f);
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (alphaClip && !string.IsNullOrEmpty(alphaPath))
            {
                mat.EnableKeyword("_ALPHATEST_ON");
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.42f);
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided foliage
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D CombineRGBWithAlpha(string outAssetPath, Texture2D rgbTex, Texture2D alphaTex)
        {
            if (File.Exists(outAssetPath))
            {
                Texture2D existing = LoadTex(outAssetPath);
                if (existing != null) return existing;
            }

            int w = Mathf.Min(rgbTex.width, 512);
            int h = Mathf.Min(rgbTex.height, 512);
            Texture2D combined = new Texture2D(w, h, TextureFormat.RGBA32, true);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    Color c = rgbTex.GetPixelBilinear(u, v);
                    Color a = alphaTex.GetPixelBilinear(u, v);
                    combined.SetPixel(x, y, new Color(c.r, c.g, c.b, a.r));
                }
            }
            combined.Apply();
            File.WriteAllBytes(outAssetPath, combined.EncodeToPNG());
            Object.DestroyImmediate(combined);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(outAssetPath) as TextureImporter;
            if (ti != null)
            {
                ti.alphaIsTransparency = true;
                ti.anisoLevel = 8;
                ti.SaveAndReimport();
            }
            return LoadTex(outAssetPath);
        }

        private static string FindTextureFile(string dir, string mapTag, string keywordFilter)
        {
            string[] files = Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly);
            foreach (string f in files)
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext == ".meta") continue;
                string name = Path.GetFileName(f).ToLowerInvariant();
                if (!name.Contains(mapTag)) continue;
                if (!string.IsNullOrEmpty(keywordFilter) && !name.Contains(keywordFilter)) continue;
                return f.Replace('\\', '/');
            }
            return null;
        }

        private static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
