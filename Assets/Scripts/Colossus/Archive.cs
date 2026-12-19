using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
namespace CyberVeil.Colossus
{
    // Reference the original project assets so the campaign and the older scenes share the same artwork.
    public sealed class Archive : ScriptableObject
    {
        public Texture2D title,emblem,healthBack,healthFill,healthRim,meter;
        public Font lettering;
        public Texture2D steel,rock,crystal,lamp,plate;
        public Material player, mushroom, golem, golemPlate, blade, haft, damage;
        public static Archive Load()=>Resources.Load<Archive>("Archive");
#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberVeil/Heart/Bind original artwork")]
        public static void Bind(){
            const string file="Assets/Colossus/Resources/Archive.asset";
            var a=UnityEditor.AssetDatabase.LoadAssetAtPath<Archive>(file);
            if(!a){
                if(File.Exists(file)||File.Exists(file+".meta"))throw new IOException("Inspect the existing archive reference before binding");
                a=CreateInstance<Archive>();UnityEditor.AssetDatabase.CreateAsset(a,file);
            }
            Texture2D Get(string path){
                var t=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/"+path+".png");
                if(!t)throw new FileNotFoundException(path);return t;
            }
            Texture2D UI(string name)=>Get("Art/UI/"+name);
            a.title=UI("CyberVeilTitle");a.emblem=UI("CyberVeilLogo");
            a.meter=UI("corruptionMeter");a.healthBack=UI("HealthbarBackground");
            a.healthFill=UI("HealthbarContent");a.healthRim=UI("HealthbarForeground");
            a.lettering=UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/MedievalTimes-AL7l6.ttf");
            a.steel=Get("Materials/Textures/Building-02_gloss");a.rock=Get("Materials/112ca");
            a.crystal=Get("Materials/Textures/Violet_Curve_1215222020_texture");
            a.lamp=Get("Art/Environment/Light_03_lp_Material__39_BaseColor");
            a.plate=Get("Art/Environment/floatingRocks/Default_2D_View");
            Material Source(string name){
                string path="Assets/"+name+".mat";
                var source=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!source||!source.GetTexture("_MainTex"))throw new FileNotFoundException(path);
                return source;
            }
            const string pack="Art/Characters/MonsterPack3D/Materials/";
            a.player=Source("Art/Characters/PLAYER/playerMaterial");
            a.mushroom=Source(pack+"MushroomMaterial");
            a.golem=Source(pack+"GolemMaterial");
            a.golemPlate=Source(pack+"New Material");
            a.blade=Source("Materials/New Material 3");
            a.haft=Source("Materials/Violet_Curve_1215222020_texture 1");
            a.damage=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Vfx/Shaders/ShaderGraph_Dissolve/URP/Materials/Damage.mat");
            if(!a.damage||!a.damage.HasProperty("_BaseColor")||!a.damage.HasProperty("_RimColor")||
               UnityEditor.ShaderUtil.ShaderHasError(a.damage.shader))
                throw new System.InvalidOperationException("Check original damage material.");
            var toon=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Vfx/Shaders/toon shader1.shadergraph");
            if(!toon||UnityEditor.ShaderUtil.ShaderHasError(toon)||a.player.shader!=toon||a.mushroom.shader!=toon||a.golem.shader!=toon)
                throw new System.InvalidOperationException("Check original toon shader1 bindings.");
            UnityEditor.EditorUtility.SetDirty(a);UnityEditor.AssetDatabase.SaveAssetIfDirty(a);
        }
#endif
    }

    internal sealed class Anatomy
    {
        readonly Dictionary<string,Mesh> models=new();
        readonly Dictionary<string,Material[]> finishes=new();
        public readonly short[] height=new short[513*513];
        public readonly Material portal,skin,shaft;
        public Anatomy(Archive art){
            var shader=Resources.Load<Shader>("Relics");
            Material Make(string code,Texture2D t,int type){
                var m=new Material(shader){name=code,enableInstancing=true};
                m.SetTexture("_BaseMap",t);m.SetFloat("_Kind",type);return m;
            }
            var swatches=new[]{Make("Porcelain",art.steel,0),Make("Graphite",art.steel,1),
                Make("Slotted steel",art.steel,2),Make("Basalt",art.rock,3),Make("Veil quartz",art.crystal,4),
                Make("Nerves",art.crystal,5),Make("Floodlights",art.lamp,6),Make("Carapace",art.plate,7)};
            portal=Make("Cleanser",art.steel,8);skin=Make("Marrow",art.rock,9);
            shaft=new Material(Resources.Load<Shader>("Corona"));
            using var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Anatomy").bytes));
            System.Buffer.BlockCopy(reader.ReadBytes(height.Length*2),0,height,0,height.Length*2);
            int count=reader.ReadInt32();
            for(int i=0;i<count;i++){
                string key=reader.ReadString();
                var mesh=new Mesh{name=key,indexFormat=IndexFormat.UInt32};
                int parts=reader.ReadInt32();
                var palette=new List<Material>();var indices=new List<List<int>>();
                var verts=new List<Vector3>();var normals=new List<Vector3>();var uvs=new List<Vector2>();
                for(int j=0;j<parts;j++){
                    var material=swatches[reader.ReadInt32()];
                    if(!palette.Contains(material)){palette.Add(material);indices.Add(new List<int>());}
                    int n=reader.ReadInt32(),length=reader.ReadInt32(),offset=verts.Count;
                    for(int k=0;k<n;k++){
                        verts.Add(new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle()));
                        normals.Add(new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle()));
                        uvs.Add(new Vector2(reader.ReadSingle(),reader.ReadSingle()));
                    }
                    var target=indices[palette.IndexOf(material)];
                    for(int k=0;k<length;k++)target.Add(offset+reader.ReadInt32());
                }
                mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);mesh.subMeshCount=indices.Count;
                for(int k=0;k<indices.Count;k++)mesh.SetTriangles(indices[k],k);
                models[key]=mesh;finishes[key]=palette.ToArray();
            }
        }
        public Transform Place(string key,Transform parent,Vector3 p,Vector3 scale,Quaternion rot){
            var obj=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);obj.transform.SetPositionAndRotation(p,rot);
            obj.transform.localScale=scale;obj.GetComponent<MeshFilter>().sharedMesh=models[key];
            obj.GetComponent<MeshRenderer>().sharedMaterials=finishes[key];
            return obj.transform;
        }
    }
}
