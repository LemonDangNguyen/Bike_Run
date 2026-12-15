#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BMXGame.EditorTools
{
    /// <summary>
    /// Automatically inspects, aligns, scales, poses, and converts downloaded real 3D GLB models
    /// (RealBicycle_HD.glb / MountainBike_MTB.glb + RiderCharacter_Pro.glb) into a clean,
    /// mobile-ready URP Prefab (Prefab_HeroBMX_Complete.prefab) with proper +Z forward facing and cycling pose!
    /// </summary>
    public static class BMXHeroModelBuilder
    {
        public const string HeroDir = "Assets/BMXGame/ExternalAssets/HeroBike";
        public const string OutputPrefabPath = "Assets/BMXGame/Prefabs/Prefab_HeroBMX_Complete.prefab";

        public static GameObject BuildOrLoadHeroBikePrefab()
        {
            string bikePath = $"{HeroDir}/RealBicycle_HD.glb";
            GameObject bikeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(bikePath);
            if (bikeAsset == null)
            {
                bikePath = $"{HeroDir}/MountainBike_MTB.glb";
                bikeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(bikePath);
            }

            GameObject riderAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{HeroDir}/RiderCharacter_Pro.glb");

            // If glTFast hasn't finished importing GLBs yet, return existing prefab if present
            if (bikeAsset == null && riderAsset == null)
            {
                return AssetDatabase.LoadAssetAtPath<GameObject>(OutputPrefabPath);
            }

            EnsureFolder("Assets/BMXGame/Prefabs");

            GameObject root = new GameObject("HeroBMX_RealModel");

            // 1. Instantiate & Normalize Real 3D Bicycle (1.72m length, facing +Z, wheels resting at y=0)
            if (bikeAsset != null)
            {
                GameObject bikeHolder = new GameObject("RealBike_Mesh");
                bikeHolder.transform.SetParent(root.transform, false);

                GameObject bikeInst = (GameObject)PrefabUtility.InstantiatePrefab(bikeAsset, bikeHolder.transform);
                if (bikeInst == null) bikeInst = Object.Instantiate(bikeAsset, bikeHolder.transform);
                bikeInst.name = "Bicycle_GLB";

                NormalizeRealBicycle(bikeInst);
                EnsureURPMaterials(bikeInst);
            }

            // 2. Instantiate, Scale & Pose Real 3D Rigged Character in Athletic Cycling Pose
            if (riderAsset != null)
            {
                GameObject riderHolder = new GameObject("RealRider_Mesh");
                riderHolder.transform.SetParent(root.transform, false);

                GameObject riderInst = (GameObject)PrefabUtility.InstantiatePrefab(riderAsset, riderHolder.transform);
                if (riderInst == null) riderInst = Object.Instantiate(riderAsset, riderHolder.transform);
                riderInst.name = "Rider_GLB";

                // Remove any Animator so our cycling bone pose stays locked cleanly
                foreach (Animator anim in riderInst.GetComponentsInChildren<Animator>(true))
                    Object.DestroyImmediate(anim);

                NormalizeAndPoseCyclist(riderInst);
                EnsureURPMaterials(riderInst);
            }

            // Remove any colliders inside visual mesh so Rigidbody CapsuleCollider handles all physics smoothly
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, OutputPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[BMXHeroModelBuilder] Built Real 3D Hero BMX + Rider Prefab at {OutputPrefabPath}");
            return saved;
        }

        private static void NormalizeRealBicycle(GameObject bike)
        {
            bike.transform.localPosition = Vector3.zero;
            bike.transform.localRotation = Quaternion.identity;
            bike.transform.localScale = Vector3.one;

            Bounds b = CalculateBounds(bike);
            if (b.size.sqrMagnitude < 0.0001f) return;

            // If bike is laid out along X axis (sideways), rotate 90 deg around Y so front/rear aligns with Z!
            if (b.size.x > b.size.z * 1.2f)
            {
                bike.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                b = CalculateBounds(bike);
            }

            // Scale to realistic BMX/MTB length (~1.72 meters)
            float curLength = Mathf.Max(0.01f, b.size.z);
            float scale = 1.72f / curLength;
            bike.transform.localScale = Vector3.one * scale;

            // Recalculate bounds after scaling and place tires flush on y = 0, centered at x = 0, z = 0
            b = CalculateBounds(bike);
            Vector3 shift = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            bike.transform.localPosition += shift;
        }

        private static void NormalizeAndPoseCyclist(GameObject rider)
        {
            rider.transform.localPosition = Vector3.zero;
            rider.transform.localRotation = Quaternion.identity;
            rider.transform.localScale = Vector3.one;

            Bounds b = CalculateBounds(rider);
            if (b.size.sqrMagnitude < 0.0001f) return;

            // Scale character to realistic 1.70m standing height
            float curHeight = Mathf.Max(0.01f, b.size.y);
            float scale = 1.70f / curHeight;
            rider.transform.localScale = Vector3.one * scale;

            // Apply realistic cycling bone pose if rigged skeleton exists (Quaternius / Mixamo naming)
            Transform[] allBones = rider.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allBones)
            {
                string n = t.name.ToLowerInvariant();

                // Lean torso forward athletically over the top tube
                if (n.Contains("spine") && !n.Contains("2"))
                {
                    t.localRotation *= Quaternion.Euler(26f, 0f, 0f);
                }
                else if (n.Contains("chest") || n.Contains("spine2") || n.Contains("spine.002"))
                {
                    t.localRotation *= Quaternion.Euler(14f, 0f, 0f);
                }
                else if (n.Contains("neck") || n == "head")
                {
                    // Tilt head back up so rider looks forward down the track!
                    t.localRotation *= Quaternion.Euler(-28f, 0f, 0f);
                }
                // Upper Legs / Thighs: raised forward in pedaling stance
                else if (n.Contains("upperleg.l") || n.Contains("thigh.l") || n.Contains("leftupleg") || n.Contains("upperleg_l"))
                {
                    t.localRotation *= Quaternion.Euler(-58f, 0f, -6f);
                }
                else if (n.Contains("upperleg.r") || n.Contains("thigh.r") || n.Contains("rightupleg") || n.Contains("upperleg_r"))
                {
                    t.localRotation *= Quaternion.Euler(-32f, 0f, 6f);
                }
                // Lower Legs / Shins: bent back toward pedals
                else if (n.Contains("lowerleg.l") || n.Contains("shin.l") || n.Contains("leftleg") || n.Contains("lowerleg_l"))
                {
                    t.localRotation *= Quaternion.Euler(68f, 0f, 0f);
                }
                else if (n.Contains("lowerleg.r") || n.Contains("shin.r") || n.Contains("rightleg") || n.Contains("lowerleg_r"))
                {
                    t.localRotation *= Quaternion.Euler(46f, 0f, 0f);
                }
                // Arms reaching forward to grip the wide BMX handlebars
                else if (n.Contains("upperarm.l") || n.Contains("leftarm") || n.Contains("upperarm_l"))
                {
                    t.localRotation *= Quaternion.Euler(-54f, 18f, -14f);
                }
                else if (n.Contains("upperarm.r") || n.Contains("rightarm") || n.Contains("upperarm_r"))
                {
                    t.localRotation *= Quaternion.Euler(-54f, -18f, 14f);
                }
                else if (n.Contains("lowerarm.l") || n.Contains("leftforearm") || n.Contains("lowerarm_l"))
                {
                    t.localRotation *= Quaternion.Euler(-16f, 0f, 0f);
                }
                else if (n.Contains("lowerarm.r") || n.Contains("rightforearm") || n.Contains("lowerarm_r"))
                {
                    t.localRotation *= Quaternion.Euler(-16f, 0f, 0f);
                }
            }

            // Position posed cyclist seated squarely on the BMX saddle
            Bounds posed = CalculateBounds(rider);
            Vector3 seatTarget = new Vector3(0f, 0.28f - posed.min.y, -0.16f - posed.center.z);
            rider.transform.localPosition = new Vector3(-posed.center.x, seatTarget.y, seatTarget.z);
        }

        private static Bounds CalculateBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        private static void EnsureURPMaterials(GameObject go)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in rends)
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    mats[i].enableInstancing = true;
                    // Fix any non-URP standard shader into URP/Lit cleanly if needed
                    if (mats[i].shader != null && mats[i].shader.name == "Standard")
                    {
                        Color col = mats[i].HasProperty("_Color") ? mats[i].color : Color.white;
                        Texture mainTex = mats[i].mainTexture;
                        mats[i].shader = urpLit;
                        if (mats[i].HasProperty("_BaseColor")) mats[i].SetColor("_BaseColor", col);
                        if (mainTex != null && mats[i].HasProperty("_BaseMap")) mats[i].SetTexture("_BaseMap", mainTex);
                    }
                }
            }
        }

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
