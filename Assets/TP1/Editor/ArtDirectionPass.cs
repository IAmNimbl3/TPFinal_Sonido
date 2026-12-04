using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
using Random=UnityEngine.Random;
namespace TP1.Editor {
 public static class ArtDirectionPass {
  const string Root="Assets/TP1";
  static Color C(string h){ColorUtility.TryParseHtmlString(h,out var c);return c;}
  static Material Mat(string name,string shader){
   string path=Root+"/Generated/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}else m.shader=Shader.Find(shader);
   m.enableInstancing=true;return m;
  }
  static Bounds B(Transform t){var rs=t.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
  static void Ground(Transform t){var p=t.position;var b=B(t);t.position+=Vector3.up*(ForestLayout.Height(p.x,p.z)-b.min.y-.025f);}
  static readonly Dictionary<string,Material> mats=new();
  static void Tree(string kind,Vector2 p,float h,float yaw,Transform parent){
   string folder=Root+"/Art/Meshy/"+kind;
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/"+kind+".fbx");
   if(!prefab)throw new Exception("Falta "+kind);
   var g=new GameObject(kind).transform;
   var child=(GameObject)PrefabUtility.InstantiatePrefab(prefab);child.transform.SetParent(g,false);
   var b=B(g);float s=h/b.size.y;child.transform.localScale*=s;child.transform.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z)*s;
   if(!mats.TryGetValue(kind,out var m)){
    m=Mat(kind+"_URP","Universal Render Pipeline/Lit");
    m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.12f);m.SetFloat("_Cull",0);
    m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+kind+"_textures/base_color.png"));
    string np=folder+"/"+kind+"_textures/normal.png";var imp=AssetImporter.GetAtPath(np) as TextureImporter;
    if(imp!=null){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(np));m.SetFloat("_BumpScale",.4f);m.EnableKeyword("_NORMALMAP");}
    mats[kind]=m;
   }
   foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=Enumerable.Repeat(m,r.sharedMaterials.Length).ToArray();r.gameObject.isStatic=true;}
   g.SetParent(parent,true);g.position=new Vector3(p.x,ForestLayout.Height(p.x,p.y),p.y);g.rotation=Quaternion.Euler(0,yaw,0);
   var col=g.gameObject.AddComponent<CapsuleCollider>();col.radius=kind=="RobleMusgo"?.5f:.25f;col.height=h*.38f;col.center=Vector3.up*col.height*.5f;
  }
  [MenuItem("TP1/Aplicar direccion visual")]
  public static void Apply(){
   if(Application.isPlaying)throw new Exception("Salir de Play");
   if(GameObject.Find("DireccionVisual_v1"))return;
   foreach(string k in new[]{"AbedulOtono","CedroBosque","RobleMusgo","ArbolSeco"})if(!AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Art/Meshy/"+k+"/"+k+".fbx"))throw new Exception("Falta "+k);
   var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,Root+"/Scenes/BosqueSonoro_AntesArte.unity",true);
   var world=GameObject.Find("BOSQUE SONORO — TP1").transform;
   Random.InitState(187);mats.Clear();
   var roots=new List<Transform>();foreach(Transform group in world)foreach(Transform t in group)roots.Add(t);
   int disabled=0;
   foreach(var t in roots){
    string n=t.name;
    if(n=="Pino"||n=="Coihue"||n=="SueloBosque"||n.StartsWith("Pasto_")){t.gameObject.SetActive(false);disabled++;continue;}
    if(n=="Helecho"||n=="ArbustoRojo"||n=="Escombros"||n=="Raices"){
     var p=t.position;bool keep=Random.value<(n=="Helecho"?.18f:.25f)&&ForestLayout.PathDistance(p.x,p.z)>2.2f;
     t.gameObject.SetActive(keep);if(!keep){disabled++;continue;}t.localScale*=n=="Helecho"?.6f:.8f;Ground(t);
    }
   }
   var ground=Mat("SueloMusgoShader","TP1/MossGround");ground.SetColor("_BaseColor",C("#485C36"));ground.SetColor("_EarthColor",C("#60503A"));ground.SetColor("_StoneColor",C("#7E8070"));
   GameObject.Find("Terreno").GetComponent<Renderer>().sharedMaterial=ground;
   var fern=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Generated/Helecho_URP.mat");fern.SetColor("_BaseColor",C("#A9B78B"));fern.SetFloat("_BumpScale",.25f);
   var path=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Generated/SenderoPiedra_URP.mat");path.SetColor("_BaseColor",C("#D6C8A7"));path.SetFloat("_BumpScale",.32f);
   var water=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Generated/Agua.mat");water.SetColor("_BaseColor",C("#234A45"));water.SetColor("_FoamColor",C("#72928A"));
   var groupNew=new GameObject("09 · Arboleda de otoño").transform;groupNew.SetParent(world,true);
   var used=new List<Vector2>();
   // Distinct foreground groups frame the route; the central sightline stays open.
   var anchors=new[]{new Vector2(-19,-17),new Vector2(-22,-8),new Vector2(-13,1),new Vector2(-10,10),new Vector2(-5,17),new Vector2(2,23),new Vector2(24,11),new Vector2(27,24),new Vector2(23,-5),new Vector2(15,-16),new Vector2(-22,-28)};
   for(int i=0;i<anchors.Length;i++){Tree(i%3==0?"RobleMusgo":"AbedulOtono",anchors[i],i%3==0?10:12,Random.Range(0,360),groupNew);used.Add(anchors[i]);}
   for(int i=0;i<160;i++){
    var p=new Vector2(Random.Range(-37,37),Random.Range(-37,38));
    if(ForestLayout.RiverDistance(p.x,p.y)<3.5f||ForestLayout.PathDistance(p.x,p.y)<5||p.x>11&&p.x<25&&p.y>19||used.Any(q=>Vector2.Distance(p,q)<5))continue;
    string k=i%11==0?"ArbolSeco":i%4==0?"RobleMusgo":i%3==0?"AbedulOtono":"CedroBosque";
    Tree(k,p,k=="ArbolSeco"?Random.Range(5,8):Random.Range(9,15),Random.Range(0,360),groupNew);used.Add(p);
   }
   Grass(world);
   var sun=RenderSettings.sun;sun.transform.rotation=Quaternion.Euler(38,18,0);sun.color=C("#FFE2AC");sun.intensity=1.5f;
   foreach(var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(l.name=="Luz difusa del cielo")l.intensity=.22f;
   RenderSettings.ambientSkyColor=C("#92ABB8");RenderSettings.ambientEquatorColor=C("#738679");RenderSettings.ambientGroundColor=C("#454334");
   RenderSettings.ambientIntensity=1;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.017f;RenderSettings.fogColor=C("#A4B5AE");
   var sky=RenderSettings.skybox;sky.SetFloat("_AtmosphereThickness",1.35f);sky.SetColor("_SkyTint",C("#A6B8B7"));sky.SetFloat("_Exposure",1.05f);
   foreach(var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)){
    var profile=volume.sharedProfile;if(!profile)continue;
    if(profile.TryGet<ColorAdjustments>(out var ca)){ca.postExposure.Override(.15f);ca.contrast.Override(12);ca.saturation.Override(-12);}
    if(profile.TryGet<Bloom>(out var bloom)){bloom.intensity.Override(.16f);bloom.threshold.Override(1.3f);}
    if(profile.TryGet<Vignette>(out var vig))vig.intensity.Override(.2f);
    EditorUtility.SetDirty(profile);
   }
   var rp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;if(rp){rp.shadowDistance=65;rp.msaaSampleCount=4;EditorUtility.SetDirty(rp);}
   new GameObject("DireccionVisual_v1").transform.SetParent(world);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();DynamicGI.UpdateEnvironment();
   Debug.Log("ART_PASS trees="+used.Count+" hidden="+disabled);
  }
  public static void Grass(Transform world){
   var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();var colors=new List<Color>();
   // Low tufts in irregular islands; broad moss shading carries the rest of the ground.
   for(int i=0;i<22000;i++){
    float x=Random.Range(-34,34),z=Random.Range(-34,36);
    if(Mathf.PerlinNoise(x*.17f+20,z*.17f+30)<.60f||ForestLayout.RiverDistance(x,z)<.5f||ForestLayout.PathDistance(x,z)<1.6f||x>13&&x<21&&z>20)continue;
    float y=ForestLayout.Height(x,z)+.015f;float h=Random.Range(.12f,.28f),w=Random.Range(.012f,.025f),a=Random.value*6.28f;
    var p=new Vector3(x,y,z);var side=new Vector3(Mathf.Cos(a)*w,0,Mathf.Sin(a)*w);int k=vertices.Count;
    vertices.AddRange(new[]{p-side,p+side,p+Vector3.up*h+side*.4f});triangles.AddRange(new[]{k,k+2,k+1});uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(.5f,1)});
    var c=Color.Lerp(C("#374A2A"),C("#667444"),Random.value);colors.Add(c*.7f);colors.Add(c*.7f);colors.Add(c);
   }
   var mesh=new Mesh{name="Praderas suaves"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.RecalculateNormals();mesh.RecalculateBounds();
   string mp=Root+"/Generated/PraderasSuaves.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(mp);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,mp);
   var g=new GameObject("Praderas suaves");g.transform.SetParent(world,true);g.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Generated/Pasto.mat");renderer.shadowCastingMode=ShadowCastingMode.Off;
  }
  public static void FineTune(){
   if(Application.isPlaying||GameObject.Find("DireccionVisual_v2"))return;
   var world=GameObject.Find("BOSQUE SONORO — TP1").transform;
   foreach(var t in world.GetComponentsInChildren<Transform>())if(t.name=="ColumnaRota"&&t.parent.name.StartsWith("08")){t.localScale*=.68f;Ground(t);}
   var stone=Mat("PiedraMeteorada","TP1/WeatheredStone");stone.SetColor("_BaseColor",C("#79796C"));stone.SetColor("_EarthColor",C("#565D55"));stone.SetColor("_StoneColor",C("#5C6747"));
   foreach(var t in world.GetComponentsInChildren<Transform>())if((t.name=="Acantilado"||t.name=="RocaMusgo")&&t.parent!=null&&(t.parent.name.StartsWith("02")||t.parent.name.StartsWith("05")))foreach(var r in t.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(stone,r.sharedMaterials.Length).ToArray();
   var old=GameObject.Find("Praderas suaves");if(old)Object.DestroyImmediate(old);Random.InitState(913);Grass(world);
   new GameObject("DireccionVisual_v2").transform.SetParent(world);
   EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  }
 }
}
