using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Yanlama.EditorTools
{
    /// Python modelleyicinin yazdığı .ymesh dosyalarını Mesh varlığına ve hiyerarşiye çevirir.
    public static class YMesh
    {
        [Serializable]
        public class Sub
        {
            public string mat;
            public int start, count;
        }

        [Serializable]
        public class Node
        {
            public string name, extra;
            public float[] pivot;
            public int nv, ni, offset;
            public Sub[] subs;
        }

        [Serializable]
        public class Head
        {
            public Node[] nodes;
            public string meta;
        }

        public static string RawDir => Path.Combine(Path.GetDirectoryName(Application.dataPath), "tools/out");
        static Head ReadHead(string file)
        {
            using var f = File.OpenRead(file);
            var a = new byte[8];
            f.Read(a, 0, 8);
            var b = new byte[BitConverter.ToInt32(a, 4)];
            f.Read(b, 0, b.Length);
            return JsonUtility.FromJson<Head>(Encoding.UTF8.GetString(b));
        }

        public static Head Read(string file, out List<Mesh> meshes)
        {
            var b = File.ReadAllBytes(file);
            int hl = BitConverter.ToInt32(b, 4);
            var h = JsonUtility.FromJson<Head>(Encoding.UTF8.GetString(b, 8, hl));
            int o0 = 8 + hl;
            meshes = new List<Mesh>();
            foreach (var n in h.nodes)
            {
                int o = o0 + n.offset;
                var v = new Vector3[n.nv];
                var nn = new Vector3[n.nv];
                var uv = new Vector2[n.nv];
                var ix = new int[n.ni];
                var f = new float[n.nv * 8];
                Buffer.BlockCopy(b, o, f, 0, n.nv * 32);
                Buffer.BlockCopy(b, o + n.nv * 32, ix, 0, n.ni * 4);
                int a = n.nv * 3, c = n.nv * 6;
                for (int i = 0; i < n.nv; i++)
                {
                    v[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);
                    nn[i] = new Vector3(f[a + i * 3], f[a + i * 3 + 1], f[a + i * 3 + 2]);
                    uv[i] = new Vector2(f[c + i * 2], f[c + i * 2 + 1]);
                }

                var m = new Mesh{name = n.name, indexFormat = n.nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16};
                m.vertices = v;
                m.normals = nn;
                m.uv = uv;
                m.subMeshCount = n.subs.Length;
                for (int s = 0; s < n.subs.Length; s++)
                {
                    var t = new int[n.subs[s].count];
                    Array.Copy(ix, n.subs[s].start, t, 0, t.Length);
                    m.SetTriangles(t, s, false);
                }

                m.RecalculateBounds();
                m.RecalculateTangents();
                meshes.Add(m);
            }

            return h;
        }

        /// Mesh'leri tek .asset içinde saklar, GameObject ağacını kurar. Ad "ust/alt" ise altına bağlanır.
        public static GameObject Build(string key, Func<string, Material> mat, string outDir = "Assets/_Game/Art/Generated", bool lods = true)
        {
            var src = Path.Combine(RawDir, key + ".ymesh");
            Directory.CreateDirectory(outDir);
            var path = $"{outDir}/{key}.asset";
            long stamp = File.GetLastWriteTimeUtc(src).Ticks + (lods ? 1 : 0);
            var holder = AssetDatabase.LoadAssetAtPath<MeshLibrary>(path);
            Head h;
            List<Mesh> ms;
            bool fresh = !holder || holder.stamp != stamp;
            if (fresh)
            {
                h = Read(src, out ms);
                AssetDatabase.DeleteAsset(path);
                holder = ScriptableObject.CreateInstance<MeshLibrary>();
                holder.meta = h.meta;
                holder.stamp = stamp;
                AssetDatabase.CreateAsset(holder, path);
            } // değişmediyse hazır varlık kullanılır
            else
            {
                h = ReadHead(src);
                ms = new List<Mesh>(holder.meshes);
            }

            var root = new GameObject(key);
            var map = new Dictionary<string, Transform>();
            for (int i = 0; i < ms.Count; i++)
            {
                var n = h.nodes[i];
                if (fresh)
                {
                    MeshUtility.Optimize(ms[i]);
                    if (n.ni > 6000 && lods)
                        MeshLodUtility.GenerateMeshLods(ms[i], 5);
                    AssetDatabase.AddObjectToAsset(ms[i], holder);
                }

                int cut = n.name.LastIndexOf('/');
                var par = root.transform;
                if (cut > 0 && map.TryGetValue(n.name.Substring(0, cut), out var pt))
                    par = pt;
                var g = new GameObject(cut > 0 ? n.name.Substring(cut + 1) : n.name);
                g.transform.SetParent(par, false);
                g.transform.position = new Vector3(n.pivot[0], n.pivot[1], n.pivot[2]);
                map[n.name] = g.transform;
                g.AddComponent<MeshFilter>().sharedMesh = ms[i];
                var r = g.AddComponent<MeshRenderer>();
                var mm = new Material[n.subs.Length];
                for (int s = 0; s < mm.Length; s++)
                    mm[s] = mat(n.subs[s].mat);
                r.sharedMaterials = mm;
            }

            if (fresh)
            {
                holder.meshes = ms.ToArray();
                EditorUtility.SetDirty(holder);
                AssetDatabase.SaveAssetIfDirty(holder);
            }

            return root;
        }
    }
}
