using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 用教程植物图谱在工程内生成交叉面片植被网格：地面花丛用三片交叉卡片，
    /// 空中花冠用带折叠的花枝曲面片，取代原先朝向镜头的纸片 SpriteRenderer。
    /// </summary>
    internal static class DuskCourtFoliageAuthor
    {
        private const string AtlasRoot =
            "Assets/_Project/Art/Textures/Environment/DuskCourt/";

        private const string GeneratedRoot =
            "Assets/_Project/Art/Models/Environment/DuskCourt/Generated";

        private const string BotanyAsset =
            GeneratedRoot + "/CourtBotany.asset";

        private const string CanopyAsset =
            GeneratedRoot + "/CourtCanopy.asset";

        private const int BotanySeed = 20261228;
        private const int CanopySeed = 20261229;
        private const int BotanyClumpCount = 14;

        private static readonly float[] BotanyZ =
            { 1f, 4f, 7f, 10f, 13f, 16f, 19f, 22f, 25f, 28f, 31f };

        private static readonly Vector3[] CanopyPositions =
        {
            new Vector3(-6.9f, 4f, 4f),
            new Vector3(6.9f, 4.15f, 8f),
            new Vector3(-6.8f, 4.2f, 17f),
            new Vector3(6.8f, 4.05f, 21f),
            new Vector3(-6.9f, 4.25f, 29f),
            new Vector3(6.9f, 4.1f, 33f)
        };

        private static readonly float[] CanopyScales =
            { 1.65f, 1.8f, 1.72f, 1.9f, 1.78f, 1.62f };

        [Serializable]
        private sealed class Atlas
        {
            public PlantRect[] plants;
        }

        [Serializable]
        private sealed class PlantRect
        {
            public float u;
            public float v;
            public float width;
            public float height;
        }

        /// <summary>按固定种子重建两份植被网格，供场景构建器加载。</summary>
        public static void Author()
        {
            EnsureFolder(GeneratedRoot);
            Atlas botany = ReadAtlas("MeadowBotanyRects.json", 16);
            Atlas canopy = ReadAtlas("SakuraCanopyRects.json", 4);
            SaveMesh(BuildBotany(botany), BotanyAsset);
            SaveMesh(BuildCanopy(canopy), CanopyAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[DuskCourtFoliageAuthor] 已生成花丛与花冠两份植被网格。");
        }

        private static Mesh BuildBotany(Atlas atlas)
        {
            MeshBuilder builder = new MeshBuilder();
            System.Random random = new System.Random(BotanySeed);

            for (int index = 0; index < BotanyZ.Length; index++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (9.45f + index % 3 * 0.42f);
                    ScatterClump(
                        builder,
                        atlas,
                        new Vector3(x, 0f, BotanyZ[index]),
                        random);
                }
            }

            return builder.Build("CourtBotany");
        }

        private static void ScatterClump(
            MeshBuilder builder,
            Atlas atlas,
            Vector3 center,
            System.Random random)
        {
            for (int index = 0; index < BotanyClumpCount; index++)
            {
                float direction = Next(random) * Mathf.PI * 2f;
                float radius = Mathf.Sqrt(Next(random)) * 0.95f;
                Vector3 foot = center + new Vector3(
                    Mathf.Cos(direction) * radius,
                    0f,
                    Mathf.Sin(direction) * radius);

                int species;
                float height;
                switch (index % 4)
                {
                    case 0:
                        species = 8 + random.Next(4);
                        height = Mathf.Lerp(0.55f, 1f, Next(random));
                        break;
                    case 1:
                        species = random.Next(8);
                        height = Mathf.Lerp(0.5f, 0.95f, Next(random));
                        break;
                    case 2:
                        species = 12 + random.Next(4);
                        height = Mathf.Lerp(0.4f, 0.68f, Next(random));
                        break;
                    default:
                        species = random.Next(8);
                        height = Mathf.Lerp(0.42f, 0.82f, Next(random));
                        break;
                }

                AddPlant(
                    builder,
                    foot,
                    atlas.plants[species],
                    height,
                    Next(random) * Mathf.PI * 2f);
            }
        }

        private static void AddPlant(
            MeshBuilder builder,
            Vector3 foot,
            PlantRect plant,
            float height,
            float yaw)
        {
            const int planes = 3;

            for (int index = 0; index < planes; index++)
            {
                float angle = yaw + index * Mathf.PI / planes;
                Vector3 spread = new Vector3(
                    Mathf.Cos(angle),
                    0f,
                    Mathf.Sin(angle)) * (height * (plant.width / plant.height) * 0.54f);
                builder.AddCard(
                    foot - spread,
                    spread * 2f,
                    Vector3.up * height,
                    plant);
            }
        }

        private static Mesh BuildCanopy(Atlas atlas)
        {
            MeshBuilder builder = new MeshBuilder();
            System.Random random = new System.Random(CanopySeed);

            for (int index = 0; index < CanopyPositions.Length; index++)
            {
                Vector3 center = CanopyPositions[index];
                float width = 4.3f * CanopyScales[index];
                float yaw = index * 37f;
                PlantRect plant = atlas.plants[index % atlas.plants.Length];

                // 三片竖向花枝错开朝向，再叠一片近水平的压盖形成体量
                AddSprig(
                    builder,
                    plant,
                    center,
                    width,
                    yaw,
                    12f + Next(random) * 6f,
                    -18f,
                    0.2f);
                AddSprig(
                    builder,
                    plant,
                    center,
                    width * 0.86f,
                    yaw + 78f,
                    8f + Next(random) * 8f,
                    24f,
                    -0.18f);
                AddSprig(
                    builder,
                    plant,
                    center,
                    width * 0.8f,
                    yaw + 152f,
                    22f + Next(random) * 6f,
                    -6f,
                    0.16f);
                AddSprig(
                    builder,
                    plant,
                    center + Vector3.up * (width * 0.6f * 0.3f),
                    width * 0.82f,
                    yaw + 58f,
                    74f,
                    0f,
                    -0.2f);
            }

            return builder.Build("CourtCanopy");
        }

        private static void AddSprig(
            MeshBuilder builder,
            PlantRect plant,
            Vector3 center,
            float width,
            float yawDegrees,
            float tiltDegrees,
            float rollDegrees,
            float curl)
        {
            float height = width * (plant.height / plant.width);
            Vector3 rightAxis =
                Quaternion.Euler(0f, yawDegrees, 0f) * Vector3.right;
            Vector3 upAxis = Quaternion.AngleAxis(tiltDegrees, rightAxis) *
                Vector3.up;
            Vector3 rollAxis =
                Vector3.Cross(rightAxis, upAxis).normalized;
            Quaternion roll = Quaternion.AngleAxis(rollDegrees, rollAxis);
            Vector3 right = (roll * rightAxis) * width;
            Vector3 up = (roll * upAxis) * height;
            builder.AddSprig(
                center - right * 0.5f - up * 0.5f,
                right,
                up,
                plant,
                curl);
        }

        private static float Next(System.Random random)
        {
            return (float)random.NextDouble();
        }

        private static Atlas ReadAtlas(string fileName, int expectedCount)
        {
            string path = AtlasRoot + fileName;
            TextAsset manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(path);

            if (manifest == null)
            {
                throw new InvalidOperationException(
                    "缺少植被图谱切片表：" + path);
            }

            Atlas atlas = JsonConvert.DeserializeObject<Atlas>(manifest.text);

            if (atlas == null || atlas.plants == null ||
                atlas.plants.Length != expectedCount)
            {
                throw new InvalidOperationException(
                    "植被图谱切片数量不符：" + path);
            }

            return atlas;
        }

        private static void SaveMesh(Mesh mesh, string path)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return;
            }

            AssetDatabase.CreateAsset(mesh, path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            string name = path.Substring(path.LastIndexOf('/') + 1);
            AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>累积卡片网格的临时构建器，法线统一朝上以获得稳定的受光。</summary>
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _positions =
                new List<Vector3>();
            private readonly List<Vector3> _normals =
                new List<Vector3>();
            private readonly List<Vector2> _uvs =
                new List<Vector2>();
            private readonly List<int> _triangles =
                new List<int>();

            public void AddCard(
                Vector3 bottomLeft,
                Vector3 right,
                Vector3 up,
                PlantRect plant)
            {
                int first = _positions.Count;
                _positions.Add(bottomLeft);
                _positions.Add(bottomLeft + right);
                _positions.Add(bottomLeft + up);
                _positions.Add(bottomLeft + right + up);
                _uvs.Add(new Vector2(plant.u, plant.v));
                _uvs.Add(new Vector2(plant.u + plant.width, plant.v));
                _uvs.Add(new Vector2(plant.u, plant.v + plant.height));
                _uvs.Add(new Vector2(
                    plant.u + plant.width,
                    plant.v + plant.height));

                for (int index = 0; index < 4; index++)
                {
                    _normals.Add(Vector3.up);
                }

                _triangles.Add(first);
                _triangles.Add(first + 2);
                _triangles.Add(first + 1);
                _triangles.Add(first + 1);
                _triangles.Add(first + 2);
                _triangles.Add(first + 3);
            }

            public void AddSprig(
                Vector3 origin,
                Vector3 right,
                Vector3 up,
                PlantRect plant,
                float curl)
            {
                Vector3 fold = Vector3.Cross(right, up).normalized *
                    (right.magnitude * curl);
                int start = _positions.Count;
                const int knots = 3;

                for (int row = 0; row < knots; row++)
                {
                    for (int column = 0; column < knots; column++)
                    {
                        float u = column * 0.5f;
                        float v = row * 0.5f;
                        float rib = Mathf.Sin(Mathf.PI * u) * 0.74f +
                            Mathf.Sin(Mathf.PI * v) * u * 0.36f +
                            (v - 0.5f) * u * 0.38f;
                        _positions.Add(
                            origin + right * u + up * v + fold * rib);
                        _uvs.Add(new Vector2(
                            plant.u + plant.width * u,
                            plant.v + plant.height * v));
                        _normals.Add(Vector3.up);

                        if (row == 0 || column == 0)
                        {
                            continue;
                        }

                        int lower = start + (row - 1) * knots + column - 1;
                        _triangles.Add(lower);
                        _triangles.Add(lower + knots);
                        _triangles.Add(lower + 1);
                        _triangles.Add(lower + 1);
                        _triangles.Add(lower + knots);
                        _triangles.Add(lower + knots + 1);
                    }
                }
            }

            public Mesh Build(string name)
            {
                Mesh mesh = new Mesh { name = name };
                mesh.SetVertices(_positions);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
