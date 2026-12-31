using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Dawn.City
{
    // These sources are the non-indexed, single primitive GLBs exported by PB-Architecture.
    // This code deliberately does not attempt to import arbitrary GLTF documents.
    public static class ArchitectureImporter
    {
        public const string Root = "Assets/CityKit/Architecture/";
        public static readonly string[] Ids = { "ModernDiner", "RelianceBuilding", "CharlestonCityHall", "EmpireStateBuilding" };
        static readonly string[] Sources = { "01-Modern-Diner", "02-Reliance-Building", "03-Charleston-City-Hall", "04-Empire-State-Building" };
        const int PaletteSize = 128;

        [Serializable] class Doc { public View[] bufferViews; public Channel[] accessors; public Shape[] meshes; }
        [Serializable] class View { public int buffer, byteOffset, byteLength, byteStride; }
        [Serializable] class Channel { public int bufferView, byteOffset, componentType, count; public string type; }
        [Serializable] class Shape { public Primitive[] primitives; }
        [Serializable] class Primitive { public Map attributes; public int mode; }
        [Serializable] class Map { public int POSITION, NORMAL, COLOR_0; }

        sealed class Source
        {
            public Vector3[] positions, normals;
            public Vector2[] uv;
            public Bounds bounds;
        }

        static Source Read(string path, List<Color32> palette)
        {
            using var stream = File.OpenRead(path);
            using var r = new BinaryReader(stream);
            void Check(bool test)
            {
                if (!test) throw new InvalidDataException("Expected unindexed PB Architecture GLB v2: " + path);
            }
            Check(r.ReadUInt32() == 0x46546C67 && r.ReadUInt32() == 2 && r.ReadUInt32() == stream.Length);
            int size = r.ReadInt32();
            Check(size > 0 && size < stream.Length && r.ReadUInt32() == 0x4e4f534a);
            var json = Encoding.UTF8.GetString(r.ReadBytes(size));
            var doc = JsonUtility.FromJson<Doc>(json);
            Check(doc.meshes.Length == 1 && doc.meshes[0].primitives.Length == 1 && !json.Contains("\"indices\""));
            var prim = doc.meshes[0].primitives[0];
            Check(prim.mode == 4 && prim.attributes.POSITION == 0 && prim.attributes.NORMAL == 1 && prim.attributes.COLOR_0 == 2);
            int bytes = r.ReadInt32();
            Check(r.ReadUInt32() == 0x004e4942);
            long start = stream.Position;
            Check(start + bytes == stream.Length);
            int count = doc.accessors[0].count;
            Check(count > 0 && count % 3 == 0 && count < 1000000);
            Vector3[] Vectors(int channel)
            {
                Channel acc = doc.accessors[channel];
                var view = doc.bufferViews[acc.bufferView];
                Check(acc.componentType == 5126 && acc.count == count && acc.type == "VEC3" &&
                    view.buffer == 0 && view.byteStride == 0 && view.byteLength == count * 12 &&
                    acc.byteOffset == 0 && view.byteOffset >= 0 && (long)view.byteOffset + view.byteLength <= bytes);
                stream.Position = start + view.byteOffset;
                var values = new Vector3[count];
                for (int j=0; j<count; ++j)
                {
                    var v = new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    Check(float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z));
                    values[j] = v;
                }
                return values;
            }
            var src = new Source { positions=Vectors(0), normals=Vectors(1), uv=new Vector2[count] };
            var colors = Vectors(2);
            src.bounds = new Bounds(Vector3.Scale(src.positions[0],new Vector3(-1,1,1)),Vector3.zero);
            for (int i=0; i<count; ++i)
            {
                // Both projects use Y up and +Z front. Flip X and winding to preserve front-view handedness.
                src.positions[i].x *= -1;
                src.normals[i].x *= -1;
                src.bounds.Encapsulate(src.positions[i]);
                var c = colors[i];
                Color32 color = new Color(c.x,c.y,c.z,1).gamma;
                int k = palette.IndexOf(color);
                if (k < 0) { k = palette.Count; palette.Add(color); }
                Check(k < PaletteSize);
                src.uv[i] = new Vector2((k+.5f)/PaletteSize,.5f);
            }
            return src;
        }

        static T GetOrCreate<T>(string file, Func<T> make) where T:Object
        {
            string path = Root + file;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            if (File.Exists(path)) throw new IOException("Cannot replace unrelated file " + path);
            asset=make();
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }

        static Mesh BuildMesh(string id, Source src, Vector3 origin)
        {
            var mesh = GetOrCreate(id+".asset",()=>new Mesh());
            var indices = new int[src.positions.Length];
            var table = new Dictionary<(Vector3,Vector3,Vector2),int>();
            var pos = new List<Vector3>();
            var normal = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int i=0;i<indices.Length;i++)
            {
                var key=(src.positions[i]-origin,src.normals[i],src.uv[i]);
                if (!table.TryGetValue(key,out int index))
                {
                    index=pos.Count;
                    table.Add(key,index);
                    pos.Add(key.Item1);normal.Add(key.Item2);uv.Add(key.Item3);
                }
                indices[i]=index;
            }
            for (int i=0;i<indices.Length;i+=3)
                (indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
            mesh.Clear();
            mesh.name=id;
            mesh.indexFormat=pos.Count>=65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(pos);mesh.SetNormals(normal);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0,true);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        [MenuItem("Tools/Break To Dawn/Architecture/Reimport PB Buildings")]
        public static void Pick()
        {
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/ArchitectureUnity/Sources"));
            string path=EditorUtility.OpenFolderPanel("选择原始 PB-Architecture 目录（8 个 GLB）",folder,"");
            if (!string.IsNullOrEmpty(path)) Import(path);
        }

        public static void Import(string directory)
        {
            var palette=new List<Color32>();
            var files=new Source[Ids.Length,2];
            for(int i=0;i<Ids.Length;i++)
                for(int lod=0;lod<2;lod++)
                    files[i,lod]=Read(Path.Combine(directory,Sources[i]+(lod==0?"":"-Lite")+".glb"),palette);

            var swatch=GetOrCreate("ArchitecturePalette.asset",()=>new Texture2D(PaletteSize,1,TextureFormat.RGBA32,false,false));
            swatch.filterMode=FilterMode.Point;
            swatch.wrapMode=TextureWrapMode.Clamp;
            swatch.SetPixels32(palette.Concat(Enumerable.Repeat(new Color32(255,255,255,255),PaletteSize-palette.Count)).ToArray());
            swatch.Apply();
            EditorUtility.SetDirty(swatch);
            var mat=GetOrCreate("Architecture.mat",()=>new Material(Shader.Find("Standard")));
            mat.mainTexture=swatch;
            mat.color=Color.white;
            mat.SetFloat("_Glossiness",.07f);
            mat.enableInstancing=true;
            EditorUtility.SetDirty(mat);
            for(int i=0;i<Ids.Length;i++)
            {
                var source=files[i,0];
                Vector3 anchor=source.bounds.center;
                anchor.y=source.bounds.min.y;
                var go=new GameObject(Ids[i]);
                try
                {
                    var group=go.AddComponent<LODGroup>();
                    LOD[] levels=new LOD[2];
                    for(int k=0;k<2;k++)
                    {
                        var child=new GameObject(k==0?"LOD0_Detail":"LOD1_Lite");
                        child.transform.SetParent(go.transform,false);
                        var mesh=BuildMesh(Ids[i]+"_LOD"+k,files[i,k],anchor);
                        child.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var mr=child.AddComponent<MeshRenderer>();
                        mr.sharedMaterial=mat;
                        levels[k]=new LOD(k==0?.36f:0f,new Renderer[]{mr});
                    }
                    group.SetLODs(levels);
                    group.localReferencePoint=Vector3.up*source.bounds.extents.y;
                    group.size=Mathf.Max(source.bounds.size.x,source.bounds.size.y,source.bounds.size.z);
                    if (!PrefabUtility.SaveAsPrefabAsset(go,Root+Ids[i]+".prefab"))
                        throw new IOException("Cannot save prefab " + Ids[i]);
                }
                finally { Object.DestroyImmediate(go); }
            }
            Register();
            AssetDatabase.SaveAssets();
            Debug.Log("PB imported 4 buildings / 8 meshes / "+palette.Count+" palette entries.");
        }

        [MenuItem("Tools/Break To Dawn/Architecture/Register Buildings")]
        static void Register()
        {
            var lib=CityPainter.Kit;
            if (!lib) throw new InvalidOperationException("Missing CityKit library.");
            var parts=lib.parts.ToList();
            foreach (string id in Ids)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+id+".prefab");
                if(!prefab) throw new InvalidOperationException("Missing prefab: "+id);
                var part=parts.FirstOrDefault(p=>p.id==id);
                if(part==null){ part=new CityLibrary.Part {id=id}; parts.Add(part); }
                if(part.prefab && part.prefab!=prefab)throw new InvalidOperationException("CityKit ID in use: "+id);
                part.prefab=prefab;
                part.size=prefab.transform.Find("LOD0_Detail").GetComponent<MeshFilter>().sharedMesh.bounds.size;
            }
            lib.parts=parts.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
        }
    }
}

