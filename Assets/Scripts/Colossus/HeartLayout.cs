using UnityEngine;
using UnityEngine.Rendering;
namespace CyberVeil.Colossus
{
    // The saved layout, not another copy of the generator, is authoritative in Play Mode.
    public sealed class HeartLayout : MonoBehaviour
    {
        public Material sky;
        public Light sun;
        public Transform heart,face;
        public GameObject[] seals;
        public Transform[] shrines;
        [HideInInspector] public Rect[] paths;
        [HideInInspector] public Renderer[] occluders;
        [HideInInspector] public byte[] relief;
#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberVeil/Heart/Materialize environment")]
        public static void Materialize(){
            const string path="Assets/Scenes/CyberVeil_Heart.unity";
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(Application.isPlaying||scene.path!=path||scene.isDirty||Object.FindAnyObjectByType<HeartLayout>())
                throw new System.InvalidOperationException("Open a clean unmaterialized Heart scene in Edit Mode.");
            var owner=Object.FindAnyObjectByType<Pilgrimage>();
            if(!owner||owner.gameObject.scene!=scene)throw new System.InvalidOperationException("Missing campaign.");
            var cam=new GameObject("Temporary camera for world construction").AddComponent<Camera>();
            Cathedral world;
            try{world=new Cathedral(owner,cam);}
            finally{DestroyImmediate(cam.gameObject);}
            var layout=world.ExportLayout();
            var r=layout.transform;
            var storage=UnityEditor.AssetDatabase.GenerateUniqueAssetPath("Assets/Colossus/HeartGeometry.asset");
            var library=ScriptableObject.CreateInstance<HeartGeometry>();
            UnityEditor.AssetDatabase.CreateAsset(library,storage);
            void Keep(Object asset){
                if(!asset||UnityEditor.EditorUtility.IsPersistent(asset))return;
                asset.hideFlags=HideFlags.None;
                UnityEditor.AssetDatabase.AddObjectToAsset(asset,library);
                UnityEditor.EditorUtility.SetDirty(asset);
            }
            Keep(layout.sky);
            foreach(var probe in r.GetComponentsInChildren<ReflectionProbe>())Keep(probe.customBakedTexture);
            foreach(var filter in r.GetComponentsInChildren<MeshFilter>(true))Keep(filter.sharedMesh);
            foreach(var renderer in r.GetComponentsInChildren<Renderer>(true))
                foreach(var material in renderer.sharedMaterials)Keep(material);
            UnityEditor.EditorUtility.SetDirty(library);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(library);
            // Localized groups keep every original instance selectable and movable.
            var rooms=new System.Collections.Generic.Dictionary<string,Transform>();
            int count=r.childCount;
            for(int i=count-1;i>=0;i--){
                var child=r.GetChild(i);var p=child.position;
                string region=p.z>89?"06   The last beat":p.z>51?"05   The exposed spine":p.z>34?"04   Upper crossing":
                    p.x< -16?"02   Orchard of Glass":p.x>16?"03   The Red Lung":p.z< -8?"00   Service tunnel":"01   The hollow nave";
                if(p==Vector3.zero||child.GetComponent<Light>()||child.GetComponent<ReflectionProbe>())region="07   Terrain, light and atmosphere";
                if(!rooms.TryGetValue(region,out var parent)){
                    parent=new GameObject(region).transform;parent.SetParent(r,false);
                    rooms[region]=parent;
                }
                child.SetParent(parent,true);
            }
            foreach(var name in new System.Collections.Generic.SortedSet<string>(rooms.Keys))rooms[name].SetAsLastSibling();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))throw new System.IO.IOException(path);
            Focus();
            Debug.Log("Saved "+count+" campaign objects in "+path);
        }
        [UnityEditor.MenuItem("CyberVeil/Heart/Frame the entrance")]
        public static void Focus(){
            var view=UnityEditor.SceneView.lastActiveSceneView;
            if(!view)return;
            view.sceneLighting=true;
            view.orthographic=false;
            view.LookAtDirect(new Vector3(0,2.3f,1),Quaternion.Euler(7,0,0),6.3f);
            view.Focus();view.Repaint();
        }
#endif
    }
}
