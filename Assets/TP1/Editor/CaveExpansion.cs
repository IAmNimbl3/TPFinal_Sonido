using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using Random=UnityEngine.Random;
namespace TP1.Editor {
 public static class CaveExpansion {
  const string Dir="Assets/TP1/Generated/Cave";
  static Transform root;
  static Color C(string h){ColorUtility.TryParseHtmlString(h,out var c);return c;}
  static Bounds B(Transform t){var rr=t.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
  static Material Material(string name,Color color,bool emission=false){
   var p=Dir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
   m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.24f);m.SetFloat("_Cull",0);
   if(emission){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*2);}
   return m;
  }
  static GameObject MeshObject(string name,List<Vector3> v,List<int> tri,List<Vector2> uv,Material mat,bool collide){
   var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
   string path=Dir+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
   var g=new GameObject(name);g.transform.SetParent(root,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.TwoSided;if(collide)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;
  }
  static Transform Model(string kind,Vector3 p,float size,float yaw=0,bool horizontal=false){
   string folder="Assets/TP1/Art/Meshy/"+kind;var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/"+kind+".fbx");
   var g=new GameObject(kind).transform;var child=(GameObject)PrefabUtility.InstantiatePrefab(prefab);child.transform.SetParent(g,false);var b=B(g);float s=size/(horizontal?Mathf.Max(b.size.x,b.size.z):b.size.y);child.transform.localScale*=s;child.transform.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z)*s;
   var m=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/"+kind+".mat");
   if(!m){m=Material(kind,Color.white);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+kind+"_textures/base_color.png"));string np=folder+"/"+kind+"_textures/normal.png";var imp=AssetImporter.GetAtPath(np) as TextureImporter;if(imp){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(np));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.45f);}}
   foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(m,r.sharedMaterials.Length).ToArray();
   g.SetParent(root,true);g.position=p;g.rotation=Quaternion.Euler(0,yaw,0);if(kind=="RocaMusgo"||kind=="Estalagmitas"||kind=="Calcita"||kind=="ColumnaRota")foreach(var mf in g.GetComponentsInChildren<MeshFilter>())mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;return g;
  }
  static void Light(Vector3 p,Color c,float power,float range){var l=new GameObject("Luz de caverna").AddComponent<Light>();l.transform.SetParent(root,false);l.transform.position=p;l.color=c;l.intensity=power;l.range=range;l.shadows=LightShadows.None;}
  public static void Apply(){
   if(Application.isPlaying)throw new Exception("Salir de Play");
   if(GameObject.Find("CuevaAmpliada_v1"))return;
   foreach(var k in new[]{"Estalagmitas","Calcita","FarolCueva"})if(!AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TP1/Art/Meshy/"+k+"/"+k+".fbx"))throw new Exception("Falta "+k);
   var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,"Assets/TP1/Scenes/BosqueSonoro_AntesCueva.unity",true);
   System.IO.Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
   var world=GameObject.Find("BOSQUE SONORO — TP1").transform;
   foreach(Transform t in world)if(t.name=="Límite del sendero"&&t.position.z>35)t.position+=Vector3.forward*8;
   var old=GameObject.Find("05 · Cueva del eco");old.SetActive(false);
   foreach(var t in world.GetComponentsInChildren<Transform>().ToArray()){
    if(t.parent==null||!t.parent.name.StartsWith("0"))continue;var p=t.position;
    if(p.z>19.8f&&p.z<44&&Mathf.Abs(p.x-17)<ForestLayout.CaveWidth(p.z)+1.5f)t.gameObject.SetActive(false);
    if(t.name=="Límite del sendero"&&p.z>35)t.position+=Vector3.forward*8;
   }
   root=new GameObject("10 · Cámara del eco").transform;root.SetParent(world,true);
   // Cut the old landscape only beneath the new enclosed chamber.
   var terrain=GameObject.Find("Terreno");var source=terrain.GetComponent<MeshFilter>().sharedMesh;var cut=Object.Instantiate(source);var vv=cut.vertices;var keep=new List<int>();var tt=cut.triangles;
   for(int i=0;i<tt.Length;i+=3){var p=terrain.transform.TransformPoint((vv[tt[i]]+vv[tt[i+1]]+vv[tt[i+2]])/3);if(p.z>19.8f&&p.z<43.5f&&Mathf.Abs(p.x-17)<ForestLayout.CaveWidth(p.z)+.25f)continue;keep.AddRange(new[]{tt[i],tt[i+1],tt[i+2]});}
   cut.triangles=keep.ToArray();cut.RecalculateNormals();var previous=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"/TerrenoExcavado.asset");if(previous){EditorUtility.CopySerialized(cut,previous);Object.DestroyImmediate(cut);cut=previous;}else AssetDatabase.CreateAsset(cut,Dir+"/TerrenoExcavado.asset");terrain.GetComponent<MeshFilter>().sharedMesh=cut;terrain.GetComponent<MeshCollider>().sharedMesh=cut;
   var grass=GameObject.Find("Praderas suaves");if(grass){var gm=Object.Instantiate(grass.GetComponent<MeshFilter>().sharedMesh);var gv=gm.vertices;var gt=gm.triangles;var gk=new List<int>();for(int i=0;i<gt.Length;i+=3){var p=grass.transform.TransformPoint((gv[gt[i]]+gv[gt[i+1]]+gv[gt[i+2]])/3);if(ForestLayout.InCave(new Vector3(p.x,1.4f,p.z)))continue;gk.AddRange(new[]{gt[i],gt[i+1],gt[i+2]});}gm.triangles=gk.ToArray();var gp=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"/PastoRecortado.asset");if(gp){EditorUtility.CopySerialized(gm,gp);Object.DestroyImmediate(gm);gm=gp;}else AssetDatabase.CreateAsset(gm,Dir+"/PastoRecortado.asset");grass.GetComponent<MeshFilter>().sharedMesh=gm;}
   var stone=Material("CalizaHumeda",C("#72766E"));
   var tex=new Texture2D(512,512);for(int y=0;y<512;y++)for(int x=0;x<512;x++){float n=Mathf.PerlinNoise(x*.035f,y*.065f)*.55f+Mathf.PerlinNoise(x*.15f,y*.12f)*.3f+Mathf.PerlinNoise(x*.63f,y*.53f)*.15f;tex.SetPixel(x,y,Color.Lerp(C("#4B504A"),C("#AAA493"),n));}tex.Apply();System.IO.File.WriteAllBytes(Dir+"/Caliza.png",tex.EncodeToPNG());AssetDatabase.ImportAsset(Dir+"/Caliza.png");stone.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"/Caliza.png"));
   var v=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();int sides=32,rings=48;
   for(int j=0;j<=rings;j++){float z=Mathf.Lerp(19.8f,43.5f,j/(float)rings);float width=ForestLayout.CaveWidth(z);float h=Mathf.Lerp(3.8f,7.5f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(22,31,z)));
    for(int i=0;i<=sides;i++){float a=i*Mathf.PI/sides;float irregular=(Mathf.Sin(j*.83f+i*1.1f)*.12f+Mathf.Sin(j*.29f+i*.7f)*.17f)*Mathf.Sin(a);v.Add(new Vector3(17+Mathf.Cos(a)*(width+irregular),1.4f+Mathf.Sin(a)*(h+irregular),z));uv.Add(new Vector2(i/(float)sides*4,z*.32f));}}
   for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){int k=j*(sides+1)+i;tri.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});}
   MeshObject("Bóveda ampliada",v,tri,uv,stone,true);
   v=new();tri=new();uv=new();for(int j=0;j<=rings;j++){float z=Mathf.Lerp(19.7f,43.5f,j/(float)rings),w=ForestLayout.CaveWidth(z)+.4f;v.Add(new Vector3(17-w,1.4f,z));v.Add(new Vector3(17+w,1.4f,z));uv.Add(new Vector2(0,z*.3f));uv.Add(new Vector2(w*.6f,z*.3f));if(j<rings){int k=j*2;tri.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}}
   MeshObject("Piso de cueva",v,tri,uv,stone,true);
   var back=GameObject.CreatePrimitive(PrimitiveType.Cube);back.name="Fondo de cueva";back.transform.SetParent(root,false);back.transform.position=new Vector3(17,5.4f,43.6f);back.transform.localScale=new Vector3(14.5f,8.4f,.5f);back.GetComponent<Renderer>().sharedMaterial=stone;
   Model("EntradaCueva",new Vector3(17,1.35f,20),7.4f);
   Random.InitState(392);
   for(int j=0;j<9;j++){float z=22+j*2.4f;float w=ForestLayout.CaveWidth(z);foreach(float side in new[]{-1f,1f}){
    var rock=Model("RocaMusgo",new Vector3(17+side*(w-.2f),1.4f,z),Random.Range(2.5f,4.2f),Random.Range(0,360));rock.localScale=Vector3.Scale(rock.localScale,new Vector3(.55f,1,1));
    if(j%2==0)Model("Estalagmitas",new Vector3(17+side*(w-1.3f),1.4f,z+.7f),Random.Range(1.2f,2.2f),Random.Range(0,360));
   }}
   for(int j=0;j<5;j++){float z=28+j*2.8f;var stal=Model("Estalagmitas",new Vector3(15+(j%2)*4,7.8f,z),1.6f,0);stal.rotation=Quaternion.Euler(180,j*47,0);}
   for(int j=0;j<10;j++){var path=Model("SenderoPiedra",new Vector3(17,1.42f,20+j*2.15f),2.8f,0,true);path.localScale=Vector3.Scale(path.localScale,new Vector3(.85f,.12f,1));foreach(var mf in path.GetComponentsInChildren<MeshFilter>())mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;}
   Model("Calcita",new Vector3(21,1.4f,36),2.3f,30);Model("Calcita",new Vector3(12.2f,1.4f,31.5f),1.1f,130);Model("ColumnaRota",new Vector3(17,1.4f,41),2.1f,15);
   var glow=Material("MineralLuz",C("#70B6BB"),true);
   for(int j=0;j<5;j++){float z=22+j*4;float x=17+(j%2==0?-2:2);Model("FarolCueva",new Vector3(x,1.5f,z),.5f);
    Light(new Vector3(x,2.3f,z),C("#FFC47C"),7,7);
   }
   Light(new Vector3(21,3.1f,36),C("#6EBFC7"),10,8);Light(new Vector3(12.2f,2.6f,31.5f),C("#83ACB7"),7,7);Light(new Vector3(17,6,28),C("#9DA9B5"),2,14);
   // Small wet mineral basin set against the side wall, outside the walking route.
   var pool=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pool.name="Charco mineral inaccesible";pool.transform.SetParent(root,false);pool.transform.position=new Vector3(21,1.42f,36);pool.transform.localScale=new Vector3(3,.015f,4);pool.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TP1/Generated/Agua.mat");Object.DestroyImmediate(pool.GetComponent<Collider>());
   new GameObject("CuevaAmpliada_v1").transform.SetParent(world);
   Finish();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("CAVE_EXPANSION_COMPLETE");
  }

  public static void Finish(){
   if(GameObject.Find("CuevaAcabado_v1"))return;
   root=GameObject.Find("10 · Cámara del eco").transform;
   foreach(Transform t in root)if(t.name=="Estalagmitas"&&Vector3.Dot(t.up,Vector3.down)>.9f){
    var p=t.position;float w=ForestLayout.CaveWidth(p.z);float h=Mathf.Lerp(3.8f,7.5f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(22,31,p.z)));
    p.y=1.4f+h*Mathf.Sqrt(1-Mathf.Pow((p.x-17)/w,2))+.2f;t.position=p;
   }
   foreach(var name in new[]{"Bóveda ampliada","Piso de cueva"}){
    var g=root.Find(name);var mesh=g.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;
    for(int i=0;i<v.Length;i++)if(v[i].z<20)v[i].z=16.5f;
    mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();g.GetComponent<MeshCollider>().sharedMesh=null;g.GetComponent<MeshCollider>().sharedMesh=mesh;EditorUtility.SetDirty(mesh);
   }
   foreach(float x in new[]{12.5f,20.5f}){var rock=Model("Acantilado",new Vector3(x,1.4f,43.4f),7.8f,0);rock.localScale=Vector3.Scale(rock.localScale,new Vector3(.8f,1,.17f));}
   new GameObject("CuevaAcabado_v1").transform.SetParent(root);
   EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  }
 }
}
