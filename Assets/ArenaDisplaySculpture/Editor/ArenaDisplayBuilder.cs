using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ArenaDisplaySculpture.Editor
{
    public static class ArenaDisplayBuilder
    {
        const string Output = "Assets/ArenaDisplaySculpture/Generated";
        static Scene scene;

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i=path.LastIndexOf('/');
            Folder(path.Substring(0,i));
            AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));
        }

        static Material Material(string name,string hex,bool glow=false)
        {
            string path=Output+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader=Shader.Find(glow ? "ShowArena/Glow" : "ShowArena/Toon");
            if (shader == null) throw new System.InvalidOperationException("Show Arena shaders are missing.");
            mat=new Material(shader) { name=name };
            ColorUtility.TryParseHtmlString("#"+hex,out Color color);
            mat.SetColor("_BaseColor",color);
            if (!glow) mat.SetColor("_RimColor",new Color(.48f,.38f,.7f));
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static Mesh MeshAsset(string name,List<Vector3> vertices,List<int> triangles,List<Vector3> normals=null)
        {
            var mesh=new Mesh {name=name};
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0);
            if (normals != null) mesh.SetNormals(normals); else mesh.RecalculateNormals();
            var colors=new Color[vertices.Count];
            for (int i=0;i<colors.Length;i++) colors[i]=Color.white;
            mesh.colors=colors; mesh.RecalculateBounds();
            string path=Output+"/Meshes/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            EditorUtility.CopySerialized(mesh,old);
            Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old);
            return old;
        }

        static Mesh RoundedBox()
        {
            // Unit-sized rounded tile. Each face shares the same rounded edge surface.
            var v=new List<Vector3>(); var n=new List<Vector3>(); var t=new List<int>();
            float[] grid={-.5f,-.46f,-.39f,.39f,.46f,.5f};
            for (int face=0;face<6;face++)
            {
                Vector3 normal=face==0 ? Vector3.right : face==1 ? Vector3.left :
                    face==2 ? Vector3.up : face==3 ? Vector3.down : face==4 ? Vector3.forward : Vector3.back;
                Vector3 u=Mathf.Abs(normal.y)>.5f ? Vector3.right : Vector3.up;
                Vector3 w=Vector3.Cross(normal,u);
                int start=v.Count;
                for (int y=0;y<grid.Length;y++)
                for (int x=0;x<grid.Length;x++)
                {
                    Vector3 p=normal*.5f+u*grid[x]+w*grid[y];
                    Vector3 c=new Vector3(Mathf.Clamp(p.x,-.39f,.39f),Mathf.Clamp(p.y,-.39f,.39f),Mathf.Clamp(p.z,-.39f,.39f));
                    Vector3 d=(p-c).normalized;
                    v.Add(c+d*.11f); n.Add(d);
                }
                int count=grid.Length;
                for (int y=0;y<count-1;y++)
                for (int x=0;x<count-1;x++)
                {
                    int a=start+y*count+x;
                    t.AddRange(new[] {a,a+1,a+count,a+1,a+count+1,a+count});
                }
            }
            return MeshAsset("RoundedTile",v,t,n);
        }

        static Mesh Profile(string name,params Vector3[] points)
        {
            // Closed decorative discs along X, with elliptical cross sections.
            const int count=32;
            var v=new List<Vector3>(); var t=new List<int>();
            foreach (var p in points)
            for (int i=0;i<count;i++)
            {
                float a=2*Mathf.PI*i/count;
                v.Add(new Vector3(p.x,p.y*Mathf.Cos(a),p.z*Mathf.Sin(a)));
            }
            for (int j=0;j<points.Length-1;j++)
            for (int i=0;i<count;i++)
            {
                int a=j*count+i,b=j*count+(i+1)%count,c=(j+1)*count+(i+1)%count,d=(j+1)*count+i;
                t.AddRange(new[] {a,b,d,b,c,d});
            }
            return MeshAsset(name,v,t);
        }

        static Mesh Crown()
        {
            Vector2[] outline={new Vector2(-.28f,-.13f),new Vector2(.28f,-.13f),
                new Vector2(.34f,.19f),new Vector2(.13f,.03f),new Vector2(0,.27f),
                new Vector2(-.13f,.03f),new Vector2(-.34f,.19f)};
            var v=new List<Vector3>(); var t=new List<int>();
            foreach (var p in outline) v.Add(new Vector3(p.x,p.y,0));
            // Triangulate the crown as a base and three points.
            t.AddRange(new[] {0,1,3,0,3,5,5,3,4,0,5,6,1,2,3});
            int n=v.Count;
            foreach (var p in outline) v.Add(new Vector3(p.x,p.y,-.015f));
            for (int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                t.AddRange(new[] {i,n+i,j,j,n+i,n+j});
            }
            return MeshAsset("CrownEmblem",v,t);
        }

        static GameObject Group(string name,Transform parent=null)
        {
            var go=new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            if (parent != null) go.transform.SetParent(parent,false);
            return go;
        }

        static GameObject Part(string name,Transform parent,Mesh mesh,Material mat,Vector3 pos,
            Vector3 scale,Quaternion? rotation=null)
        {
            var go=Group(name,parent);
            go.transform.localPosition=pos; go.transform.localScale=scale;
            go.transform.localRotation=rotation ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return go;
        }

        [MenuItem("Show Arena/Build display sculpture")]
        public static void Build()
        {
            Folder(Output); Folder(Output+"/Materials"); Folder(Output+"/Meshes"); Folder(Output+"/Prefabs");
            scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var dark=Material("DeepPlum","302B48"); var metal=Material("Lavender","777392");
                var red=Material("Coral","D94459"); var gold=Material("WarmGold","F1B857");
                var glow=Material("AmberLight","FFB63F",true); var white=Material("Ivory","FFF0D8");
                var tile=RoundedBox(); var crown=Crown();
                var temp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(temp,scene);
                var sphere=temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
                var shell=Profile("Shell",new Vector3(-1.30f,0,0),new Vector3(-1.30f,.34f,.34f),
                    new Vector3(-1.16f,.45f,.45f),new Vector3(-.62f,.45f,.45f),
                    new Vector3(-.42f,.57f,.57f),new Vector3(.32f,.57f,.57f),
                    new Vector3(.48f,.42f,.42f),new Vector3(.86f,.39f,.39f),
                    new Vector3(.86f,0,0));
                var band=Profile("Band",new Vector3(-.05f,.58f,.58f),new Vector3(.02f,.60f,.60f),
                    new Vector3(.11f,.58f,.58f));
                var rim=Profile("FrontBezel",new Vector3(-1.38f,.30f,.30f),new Vector3(-1.38f,.38f,.38f),
                    new Vector3(-1.32f,.43f,.43f),new Vector3(-1.20f,.43f,.43f));
                var root=Group("Arena Crown Display");
                var p=root.transform;
                void Tile(string name,Material mat,Vector3 pos,Vector3 size,Quaternion? rot=null)
                    => Part(name,p,tile,mat,pos,size,rot);
                // A closed, illuminated sculpture on an exhibition stand.
                Tile("Plinth",dark,new Vector3(0,.12f,0),new Vector3(2.5f,.24f,1.15f));
                Tile("Plinth trim",gold,new Vector3(0,.24f,0),new Vector3(2.24f,.06f,.96f));
                Tile("Support",metal,new Vector3(0,.55f,0),new Vector3(.32f,.62f,.32f));
                var sculpture=Group("Display sculpture",p).transform;
                sculpture.localPosition=new Vector3(0,1.25f,0);
                void Detail(string name,Mesh mesh,Material mat,Vector3 pos,Vector3 size,Quaternion? rot=null)
                    => Part(name,sculpture,mesh,mat,pos,size,rot);
                Detail("Sculpted shell",shell,dark,Vector3.zero,Vector3.one);
                Detail("Gold band",band,gold,Vector3.zero,Vector3.one);
                Detail("Front frame",rim,metal,Vector3.zero,Vector3.one);
                Detail("Solid luminous jewel",sphere,glow,new Vector3(-1.37f,0,0),new Vector3(.09f,.57f,.57f));
                Detail("Jewel reflection",sphere,white,new Vector3(-1.415f,.10f,.08f),new Vector3(.018f,.12f,.08f));
                Detail("Rear ornament",tile,metal,new Vector3(1.08f,.02f,0),new Vector3(.72f,.34f,.38f));
                Detail("Rear coral facet",tile,red,new Vector3(1.48f,.02f,0),new Vector3(.35f,.68f,.54f));
                Detail("Rear cap",tile,dark,new Vector3(1.68f,.02f,0),new Vector3(.16f,.70f,.56f));
                Detail("Upper panel",tile,metal,new Vector3(.18f,.48f,0),new Vector3(.65f,.20f,.52f));
                for (int side=-1;side<=1;side+=2)
                {
                    var rot=side==1 ? Quaternion.identity : Quaternion.Euler(0,180,0);
                    Detail("Coral enamel",tile,red,new Vector3(.49f,.06f,side*.33f),new Vector3(.69f,.59f,.26f));
                    Detail("Crown",crown,white,new Vector3(.49f,.08f,side*.471f),new Vector3(.72f,.72f,.72f),rot);
                    Detail("Inset light",tile,glow,new Vector3(-.83f,-.12f,side*.427f),new Vector3(.22f,.065f,.035f));
                    Detail("Side panel",tile,metal,new Vector3(-.89f,.18f,side*.38f),new Vector3(.38f,.095f,.06f));
                }
                PrefabUtility.SaveAsPrefabAsset(root,Output+"/Prefabs/ArenaCrownDisplay.prefab");
                Object.DestroyImmediate(root);
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); scene=default; }
        }
    }
}
