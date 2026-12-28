using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace NarrativeEchoes.Editor.Presentation
{
    [ScriptedImporter(5, "star3d")]
    internal sealed class StarModelImporter : ScriptedImporter
    {
        [Serializable] private sealed class Document
        {
            public Node[] nodes;
            public SceneNodes[] scenes;
            public int scene;
            public MeshData[] meshes;
            public Accessor[] accessors;
            public View[] bufferViews;
            public ImageData[] images;
            public TextureData[] textures;
            public MaterialData[] materials;
        }

        [Serializable] private sealed class Node
        {
            public string name;
            public int mesh;
            public int[] children;
            public float[] translation, rotation, scale, matrix;
        }

        [Serializable] private sealed class SceneNodes { public int[] nodes; }
        [Serializable] private sealed class MeshData { public string name; public Primitive[] primitives; }
        [Serializable] private sealed class Primitive { public Attributes attributes; public int indices, material; }
        [Serializable] private sealed class Attributes { public int POSITION, NORMAL, TEXCOORD_0, COLOR_0; }
        [Serializable] private sealed class Accessor { public int bufferView, componentType, count, byteOffset; public string type; public bool normalized; }
        [Serializable] private sealed class View { public int byteOffset, byteLength, byteStride; }
        [Serializable] private sealed class ImageData { public string name; public int bufferView; }
        [Serializable] private sealed class TextureData { public int source; }
        [Serializable] private sealed class TextureSlot { public int index; public float scale; }
        [Serializable] private sealed class Pbr { public float[] baseColorFactor; public float metallicFactor = 1, roughnessFactor = 1; public TextureSlot baseColorTexture, metallicRoughnessTexture; }
        [Serializable] private sealed class MaterialData
        {
            public string name, alphaMode;
            public bool doubleSided;
            public float alphaCutoff = .5f;
            public Pbr pbrMetallicRoughness;
            public TextureSlot normalTexture, emissiveTexture;
            public float[] emissiveFactor;
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            const string litPath = "Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader";
            // Clean project imports may encounter models before URP's shaders have been compiled.
            ctx.DependsOnArtifact(litPath);
            Shader importedLit = AssetDatabase.LoadAssetAtPath<Shader>(litPath);
            Shader lit = importedLit ? importedLit : Shader.Find("Standard");
            if (!lit) throw new InvalidOperationException("A material shader is required to import " + ctx.assetPath);
            using (var source = new BinaryReader(File.OpenRead(ctx.assetPath)))
            {
                if (source.ReadUInt32() != 0x46546c67 || source.ReadInt32() != 2)
                    throw new InvalidDataException("Expected GLB version 2.");
                source.ReadInt32();
                int jsonLength = source.ReadInt32();
                source.ReadUInt32();
                var doc = JsonConvert.DeserializeObject<Document>(Encoding.UTF8.GetString(source.ReadBytes(jsonLength)));
                int binaryLength = source.ReadInt32();
                source.ReadUInt32();
                byte[] data = source.ReadBytes(binaryLength);
                new Import(ctx, doc, data, lit).Create();
            }
        }

        private sealed class Import
        {
            private readonly AssetImportContext context;
            private readonly Document doc;
            private readonly byte[] buffer;
            private readonly Shader lit;
            private readonly Texture2D[,] textures;
            private readonly Material[] materials;
            private readonly Mesh[] meshes;

            public Import(AssetImportContext context, Document doc, byte[] buffer, Shader lit)
            {
                this.context = context;
                this.doc = doc;
                this.buffer = buffer;
                this.lit = lit;
                textures = new Texture2D[doc.images?.Length ?? 0, 3];
                materials = new Material[(doc.materials?.Length ?? 0) + 1];
                meshes = new Mesh[doc.meshes.Length];
            }

            public void Create()
            {
                var root = new GameObject(Path.GetFileNameWithoutExtension(context.assetPath));
                foreach (int index in doc.scenes[doc.scene].nodes)
                    CreateNode(index, root.transform);
                context.AddObjectToAsset("model", root);
                context.SetMainObject(root);
            }

            private void CreateNode(int index, Transform parent)
            {
                Node node = doc.nodes[index];
                var obj = new GameObject(Title(node.name, "Node " + index));
                Transform t = obj.transform;
                t.SetParent(parent, false);
                if (node.matrix?.Length == 16)
                {
                    Matrix4x4 matrix = new Matrix4x4();
                    for (int c = 0; c < 4; c++)
                    for (int r = 0; r < 4; r++)
                        matrix[r, c] = node.matrix[c * 4 + r];
                    Matrix4x4 mirror = Matrix4x4.Scale(new Vector3(1, 1, -1));
                    matrix = mirror * matrix * mirror;
                    t.localPosition = matrix.GetColumn(3);
                    t.localRotation = matrix.rotation;
                    t.localScale = matrix.lossyScale;
                }
                else
                {
                    if (node.translation?.Length == 3)
                        t.localPosition = new Vector3(node.translation[0], node.translation[1], -node.translation[2]);
                    if (node.rotation?.Length == 4)
                        t.localRotation = new Quaternion(-node.rotation[0], -node.rotation[1], node.rotation[2], node.rotation[3]);
                    if (node.scale?.Length == 3)
                        t.localScale = new Vector3(node.scale[0], node.scale[1], node.scale[2]);
                }

                if (node.mesh >= 0)
                {
                    obj.AddComponent<MeshFilter>().sharedMesh = GetMesh(node.mesh);
                    var group = doc.meshes[node.mesh].primitives;
                    var slots = new Material[group.Length];
                    for (int i = 0; i < group.Length; i++)
                        slots[i] = GetMaterial(group[i].material);
                    obj.AddComponent<MeshRenderer>().sharedMaterials = slots;
                }

                foreach (int child in node.children ?? Array.Empty<int>())
                    CreateNode(child, t);
            }

            private Mesh GetMesh(int index)
            {
                if (meshes[index] != null)
                    return meshes[index];

                MeshData entry = doc.meshes[index];
                var positions = new System.Collections.Generic.List<Vector3>();
                var normals = new System.Collections.Generic.List<Vector3>();
                var uvs = new System.Collections.Generic.List<Vector2>();
                var colors = new System.Collections.Generic.List<Color>();
                var submeshes = new int[entry.primitives.Length][];
                bool recalculateNormals = false;
                bool hasColors = false;
                for (int p = 0; p < entry.primitives.Length; p++)
                {
                    Primitive primitive = entry.primitives[p];
                    Attributes a = primitive.attributes;
                    int start = positions.Count;
                    int count = doc.accessors[a.POSITION].count;
                    recalculateNormals |= a.NORMAL < 0;
                    hasColors |= a.COLOR_0 >= 0;
                    for (int i = 0; i < count; i++)
                    {
                        positions.Add(ReadVector(a.POSITION, i));
                        normals.Add(a.NORMAL < 0 ? Vector3.zero : ReadVector(a.NORMAL, i));
                        uvs.Add(a.TEXCOORD_0 < 0 ? Vector2.zero : new Vector2(
                            Read(a.TEXCOORD_0, i, 0), 1 - Read(a.TEXCOORD_0, i, 1)));
                        colors.Add(a.COLOR_0 < 0 ? Color.white : new Color(
                            Read(a.COLOR_0, i, 0), Read(a.COLOR_0, i, 1), Read(a.COLOR_0, i, 2),
                            doc.accessors[a.COLOR_0].type == "VEC4" ? Read(a.COLOR_0, i, 3) : 1));
                    }

                    int length = primitive.indices < 0 ? count : doc.accessors[primitive.indices].count;
                    var triangles = new int[length];
                    for (int i = 0; i < length; i += 3)
                    {
                        triangles[i] = start + ReadIndex(primitive.indices, i);
                        triangles[i + 1] = start + ReadIndex(primitive.indices, i + 2);
                        triangles[i + 2] = start + ReadIndex(primitive.indices, i + 1);
                    }
                    submeshes[p] = triangles;
                }

                var mesh = new Mesh { name = Title(entry.name, "Mesh " + index) };
                mesh.indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(positions);
                mesh.SetUVs(0, uvs);
                if (hasColors) mesh.SetColors(colors);
                mesh.subMeshCount = submeshes.Length;
                for (int i = 0; i < submeshes.Length; i++)
                    mesh.SetTriangles(submeshes[i], i, false);
                if (recalculateNormals)
                    mesh.RecalculateNormals();
                else
                    mesh.SetNormals(normals);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                context.AddObjectToAsset("mesh-" + index, mesh);
                return meshes[index] = mesh;
            }

            private Vector3 ReadVector(int accessor, int element)
            {
                return new Vector3(Read(accessor, element, 0), Read(accessor, element, 1), -Read(accessor, element, 2));
            }

            private int ReadIndex(int accessor, int element)
            {
                if (accessor < 0)
                    return element;
                Accessor a = doc.accessors[accessor];
                int at = Offset(a, element, 1, 0);
                switch (a.componentType)
                {
                    case 5121: return buffer[at];
                    case 5123: return BitConverter.ToUInt16(buffer, at);
                    case 5125: return checked((int)BitConverter.ToUInt32(buffer, at));
                    default: throw new InvalidDataException("Unsupported index format.");
                }
            }

            private float Read(int accessor, int element, int component)
            {
                Accessor a = doc.accessors[accessor];
                int dimensions = a.type == "VEC2" ? 2 : a.type == "VEC4" ? 4 : 3;
                int at = Offset(a, element, dimensions, component);
                switch (a.componentType)
                {
                    case 5120: return a.normalized ? Mathf.Max(-1, (sbyte)buffer[at] / 127f) : (sbyte)buffer[at];
                    case 5121: return a.normalized ? buffer[at] / 255f : buffer[at];
                    case 5122: return a.normalized ? Mathf.Max(-1, BitConverter.ToInt16(buffer, at) / 32767f) : BitConverter.ToInt16(buffer, at);
                    case 5123: return a.normalized ? BitConverter.ToUInt16(buffer, at) / 65535f : BitConverter.ToUInt16(buffer, at);
                    case 5126: return BitConverter.ToSingle(buffer, at);
                    default: throw new InvalidDataException("Unsupported vertex format.");
                }
            }

            private int Offset(Accessor a, int element, int dimensions, int component)
            {
                View view = doc.bufferViews[a.bufferView];
                int size = a.componentType <= 5121 ? 1 : a.componentType <= 5123 ? 2 : 4;
                int stride = view.byteStride > 0 ? view.byteStride : dimensions * size;
                return view.byteOffset + a.byteOffset + element * stride + component * size;
            }

            private Material GetMaterial(int index)
            {
                int slot = index < 0 ? materials.Length - 1 : index;
                if (materials[slot] != null)
                    return materials[slot];

                MaterialData source = index < 0 ? new MaterialData() : doc.materials[index];
                var mat = new Material(lit)
                {
                    name = Title(source.name, "Material " + slot)
                };
                Pbr pbr = source.pbrMetallicRoughness ?? new Pbr { metallicFactor = 0 };
                mat.SetColor("_BaseColor", ColorOf(pbr.baseColorFactor, Color.white));
                mat.SetFloat("_Metallic", pbr.metallicFactor);
                mat.SetFloat("_Smoothness", 1 - pbr.roughnessFactor);
                mat.SetTexture("_BaseMap", HasTexture(pbr.baseColorTexture) ? GetTexture(pbr.baseColorTexture) : Texture2D.whiteTexture);
                if (HasTexture(pbr.metallicRoughnessTexture))
                {
                    mat.SetTexture("_MetallicGlossMap", GetTexture(pbr.metallicRoughnessTexture, 2));
                    mat.SetFloat("_Metallic", 1);
                    mat.SetFloat("_Smoothness", 1);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (HasTexture(source.normalTexture))
                {
                    mat.SetTexture("_BumpMap", GetTexture(source.normalTexture, 1));
                    mat.SetFloat("_BumpScale", source.normalTexture.scale == 0 ? 1 : source.normalTexture.scale);
                    mat.EnableKeyword("_NORMALMAP");
                }
                Color emission = ColorOf(source.emissiveFactor, Color.black);
                if (emission.maxColorComponent > 0)
                {
                    mat.SetColor("_EmissionColor", emission);
                    mat.SetTexture("_EmissionMap", HasTexture(source.emissiveTexture) ? GetTexture(source.emissiveTexture) : Texture2D.whiteTexture);
                    mat.EnableKeyword("_EMISSION");
                }
                if (source.doubleSided)
                    mat.SetFloat("_Cull", (float)CullMode.Off);
                if (source.alphaMode == "MASK")
                {
                    mat.SetFloat("_AlphaClip", 1);
                    mat.SetFloat("_Cutoff", source.alphaCutoff);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                }
                if (source.alphaMode == "BLEND")
                {
                    mat.SetFloat("_Surface", 1);
                    mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite", 0);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                }
                context.AddObjectToAsset("mat-" + slot, mat);
                return materials[slot] = mat;
            }

            private Texture2D GetTexture(TextureSlot slot, int purpose = 0)
            {
                if (slot == null)
                    return null;
                int index = doc.textures[slot.index].source;
                if (textures[index, purpose] != null)
                    return textures[index, purpose];

                ImageData image = doc.images[index];
                View view = doc.bufferViews[image.bufferView];
                var bytes = new byte[view.byteLength];
                Buffer.BlockCopy(buffer, view.byteOffset, bytes, 0, bytes.Length);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, purpose != 0)
                {
                    name = Title(image.name, "Texture " + index),
                    anisoLevel = 4
                };
                if (!texture.LoadImage(bytes))
                    throw new InvalidDataException("Could not decode texture " + texture.name);
                if (purpose == 2)
                {
                    var pixels = texture.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = new Color32(pixels[i].b, 0, 0, (byte)(255 - pixels[i].g));
                    texture.SetPixels32(pixels);
                }
                texture.Apply(true, false);
                if (texture.width % 4 == 0 && texture.height % 4 == 0)
                {
                    TextureFormat format = purpose == 1 ? TextureFormat.BC5 : TextureFormat.BC7;
                    UnityEditor.EditorUtility.CompressTexture(texture, format, UnityEditor.TextureCompressionQuality.Normal);
                }
                texture.Apply(false, true);
                context.AddObjectToAsset("texture-" + index + "-" + purpose, texture);
                return textures[index, purpose] = texture;
            }

            private static bool HasTexture(TextureSlot slot) => slot != null && slot.index >= 0;

            private static string Title(string value, string fallback)
            {
                return string.IsNullOrEmpty(value) ? fallback : value;
            }

            private static Color ColorOf(float[] values, Color fallback)
            {
                return values?.Length >= 3
                    ? new Color(values[0], values[1], values[2], values.Length > 3 ? values[3] : 1)
                    : fallback;
            }
        }
    }
}
