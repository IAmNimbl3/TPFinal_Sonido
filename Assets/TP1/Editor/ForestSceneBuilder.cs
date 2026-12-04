using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Unity.Cinemachine;
using Object=UnityEngine.Object;
using Random=UnityEngine.Random;

namespace TP1.Editor
{
 public static class ForestSceneBuilder
 {
  const string Root="Assets/TP1";
  static Transform world, trees, rocks, plants;
  static Material stone, bark, soil, grass, water, gold, dark;
  static readonly Dictionary<string,GameObject> models=new();
  static readonly Dictionary<string,Material> modelMats=new();
  static Color Hex(string h){ColorUtility.TryParseHtmlString(h,out var c);return c;}
  [MenuItem("TP1/Construir bosque sonoro")]
  public static void Build()
  {
   Random.InitState(7531);
   Directory.CreateDirectory(Root+"/Generated");Directory.CreateDirectory(Root+"/Scenes");
   AssetDatabase.Refresh();
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   world=new GameObject("BOSQUE SONORO — TP1").transform;
   trees=Group("01 · Bosque");rocks=Group("02 · Rocas y orillas");plants=Group("03 · Sotobosque");
   stone=Mat("Granito",Hex("#626A64"));bark=Mat("Madera",Hex("#493B2C"));soil=Mat("Sendero",Hex("#81735A"));
   gold=Mat("Latón",Hex("#C2A56C"));dark=Mat("Señalética",Hex("#182C2B"));
   grass=Mat("Pasto",Color.white,"TP1/ForestGrass");water=Mat("Agua",Hex("#173F40"),"TP1/River");
   LoadModels(); Landscape(); River(); Paths(); Vegetation(); Cave(); Wayfinding(); world.localScale=Vector3.one*.5f; Details(); Lighting(); PlayerAndUI();
   AudioIntegrationSetup.Configure();
   PlayerSettings.productName="Bosque Sonoro — TP1";PlayerSettings.companyName="TP de Sonido";
   PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
   PlayerSettings.runInBackground=true;QualitySettings.vSyncCount=1;
   var rp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
   if(rp){rp.shadowDistance=90;rp.msaaSampleCount=4;rp.supportsHDR=true;EditorUtility.SetDirty(rp);}
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Root+"/Scenes/BosqueSonoro.unity",true)};
   EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),Root+"/Scenes/BosqueSonoro.unity");
   ScenePlacementPass.Apply();
   ArtDirectionPass.Apply();ArtDirectionPass.FineTune();
   CaveExpansion.Apply();
   DesertExpansion.Apply();
   AssetDatabase.SaveAssets();
   if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(5,4,8),Quaternion.Euler(32,-25,0),95);
  }
  static Transform Group(string n){var g=new GameObject(n);g.transform.SetParent(world);return g.transform;}
  static Material Mat(string name,Color c,string shader="Universal Render Pipeline/Lit")
  {
   string path=Root+"/Generated/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}else m.shader=Shader.Find(shader);
   m.SetColor("_BaseColor",c);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.2f);m.enableInstancing=true;return m;
  }
  static void LoadModels()
  {
   models.Clear();modelMats.Clear();
   foreach(var name in new[]{"Pino","Coihue","RocaMusgo","Helecho","TroncoCaido","EntradaCueva","SueloBosque","SenderoPiedra","Acantilado","ArcoRuina","ColumnaRota","Escombros","Raices","ArbustoRojo"})
   {
    string folder=Root+"/Art/Meshy/"+name;
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/"+name+".fbx");if(!prefab)throw new Exception("Falta modelo "+name);
    var m=Mat(name+"_URP",Color.white);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+name+"_textures/base_color.png"));
    var np=folder+"/"+name+"_textures/normal.png";var ni=AssetImporter.GetAtPath(np) as TextureImporter;
    if(ni && ni.textureType!=TextureImporterType.NormalMap){ni.textureType=TextureImporterType.NormalMap;ni.SaveAndReimport();}
    m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(np));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.55f);
    m.SetFloat("_Cull",0);m.SetFloat("_Smoothness",.15f);models[name]=prefab;modelMats[name]=m;
   }
  }
  static GameObject Model(string name,Vector3 p,float size,Transform parent,float yaw=0,bool length=false)
  {
   var root=new GameObject(name);root.transform.position=Vector3.zero;
   var g=(GameObject)PrefabUtility.InstantiatePrefab(models[name]);g.transform.SetParent(root.transform,false);
   var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   float scale=size/Mathf.Max(.001f,length?Mathf.Max(b.size.x,b.size.z):b.size.y);
   g.transform.localScale*=scale;g.transform.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z)*scale;
   foreach(var r in rs){r.sharedMaterials=Enumerable.Repeat(modelMats[name],r.sharedMaterials.Length).ToArray();r.gameObject.isStatic=true;}
   root.transform.SetParent(parent,true);root.transform.position=p;root.transform.rotation=Quaternion.Euler(0,yaw,0);
   if(name=="ArcoRuina"||name=="ColumnaRota")foreach(var mf in root.GetComponentsInChildren<MeshFilter>())mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
   return root;
  }
  static GameObject Box(string n,Vector3 p,Vector3 scale,Material m,Transform parent,bool collision=true)
  {var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(parent);g.transform.position=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());g.isStatic=true;return g;}
  static GameObject MeshObject(string name,List<Vector3> v,List<int> t,List<Vector2> uv,Material m,Transform parent,bool collider=false,List<Color> colors=null)
  {
   var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetTriangles(t,0);if(uv!=null)mesh.SetUVs(0,uv);if(colors!=null)mesh.SetColors(colors);mesh.RecalculateNormals();mesh.RecalculateBounds();
   string path=Root+"/Generated/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
   var g=new GameObject(name);g.transform.SetParent(parent);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=m;if(collider)g.AddComponent<MeshCollider>().sharedMesh=mesh;g.isStatic=true;return g;
  }
  static void Landscape()
  {
   var terrainMat=Mat("SueloBosque",Color.white);
   var tex=new Texture2D(256,256);for(int y=0;y<256;y++)for(int x=0;x<256;x++)
   {float n=Mathf.PerlinNoise(x*.06f,y*.06f)*.6f+Mathf.PerlinNoise(x*.33f+10,y*.33f)*.4f;tex.SetPixel(x,y,Color.Lerp(Hex("#4A5140"),Hex("#A2A379"),n));}
   tex.Apply();File.WriteAllBytes(Root+"/Generated/ForestGround.png",tex.EncodeToPNG());AssetDatabase.ImportAsset(Root+"/Generated/ForestGround.png");
   terrainMat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Generated/ForestGround.png"));terrainMat.SetTexture("_BaseMap",modelMats["SueloBosque"].GetTexture("_BaseMap"));terrainMat.SetTextureScale("_BaseMap",new Vector2(45,45));soil.SetColor("_BaseColor",Color.white);soil.SetTexture("_BaseMap",modelMats["SenderoPiedra"].GetTexture("_BaseMap"));
   var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();int ngrid=180;
   for(int z=0;z<=ngrid;z++)for(int x=0;x<=ngrid;x++){float wx=x-90,wz=z-90;v.Add(new Vector3(wx,ForestLayout.DesignHeight(wx,wz),wz));uv.Add(new Vector2(x/(float)ngrid,z/(float)ngrid));}
   for(int z=0;z<ngrid;z++)for(int x=0;x<ngrid;x++){int i=z*(ngrid+1)+x;t.AddRange(new[]{i,i+ngrid+1,i+1,i+1,i+ngrid+1,i+ngrid+2});}
   MeshObject("Terreno",v,t,uv,terrainMat,world,true);
   // Mountain silhouettes enclose the valley without blocking the traversable route.
   for(int i=0;i<28;i++)
   {float a=i*Mathf.PI*2/28;float x=Mathf.Cos(a)*Random.Range(90,100);float z=Mathf.Sin(a)*Random.Range(90,100);var r=Model("Acantilado",new Vector3(x,0,z),Random.Range(24,35),rocks,Random.Range(0,360));r.transform.localScale=new Vector3(1.2f,1,.65f);}
   foreach(var b in new[]{new Vector3(-79,12,0),new Vector3(79,12,0),new Vector3(0,12,-79),new Vector3(0,12,79)})
   {var g=Box("Límite del sendero",b,Mathf.Abs(b.x)>1?new Vector3(1,40,160):new Vector3(160,40,1),stone,world);g.GetComponent<Renderer>().enabled=false;}
  }
  static void River()
  {
   var root=Group("04 · Río del bosque");var v=new List<Vector3>();var t=new List<int>();var u=new List<Vector2>();
   for(int i=0;i<=180;i++){float z=i-90;float x=ForestLayout.DesignRiverX(z);float w=3.7f+.25f*Mathf.Sin(z*.13f);v.Add(new Vector3(x-w,1.25f,z));v.Add(new Vector3(x+w,1.25f,z));u.Add(new Vector2(0,i*.2f));u.Add(new Vector2(1,i*.2f));if(i<180){int k=i*2;t.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}}
   MeshObject("Cauce",v,t,u,water,root);
   for(int i=0;i<110;i++){float z=Random.Range(-75,75);float x=ForestLayout.DesignRiverX(z)+(Random.value>.5f?1:-1)*Random.Range(3.5f,6.6f);Model("RocaMusgo",new Vector3(x,ForestLayout.DesignHeight(x,z)-.18f,z),Random.Range(.25f,1.2f),rocks,Random.Range(0,360));}
   // Walkable shallows, intentionally open to demonstrate Water footsteps.
   Box("Vado — fondo transitable",new Vector3(ForestLayout.DesignRiverX(15),.65f,15),new Vector3(9,.45f,7),stone,root);
  }
  static void Paths()
  {
   var v=new List<Vector3>();var t=new List<int>();var u=new List<Vector2>();int count=0;
   for(int seg=1;seg<ForestLayout.Path.Length;seg++)
   {
    var a=ForestLayout.Path[seg-1];var b=ForestLayout.Path[seg];int steps=Mathf.CeilToInt(Vector2.Distance(a,b)*2);
    var perp=new Vector2(-(b-a).y,(b-a).x).normalized;
    for(int j=0;j<=steps;j++)
    {var c=Vector2.Lerp(a,b,j/(float)steps);for(int s=0;s<2;s++){var p=c+perp*(s==0?-1.7f:1.7f);v.Add(new Vector3(p.x,ForestLayout.DesignHeight(p.x,p.y)+.025f,p.y));u.Add(new Vector2(s,count*.15f));}if(j<steps){int k=v.Count-2;t.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}count++;}
   }
   var go=MeshObject("Sendero de grava",v,t,u,soil,world);go.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cull",0);
  }
  static void Vegetation()
  {
   for(int i=0;i<230;i++)
   {
    float x=Random.Range(-71,71),z=Random.Range(-70,73);
    if(Mathf.Abs(x-ForestLayout.DesignRiverX(z))<8||ForestLayout.DesignPathDistance(x,z)<11||x>25&&x<44&&z>37)continue;
    float h=Random.Range(15,25);var tree=Model("Pino",new Vector3(x,ForestLayout.DesignHeight(x,z),z),h,trees,Random.Range(0,360));
    var col=tree.AddComponent<CapsuleCollider>();col.radius=.34f;col.height=h*.65f;col.center=new Vector3(0,col.height*.5f,0);
   }
   for(int i=0;i<310;i++)
   {
    float x=Random.Range(-58,58),z=Random.Range(-62,67);
    if(Mathf.Abs(x-ForestLayout.DesignRiverX(z))<5.5||ForestLayout.DesignPathDistance(x,z)<2||x>26&&x<42&&z>39)continue;
    Model("Helecho",new Vector3(x,ForestLayout.DesignHeight(x,z),z),Random.Range(.9f,2.2f),plants,Random.Range(0,360));
   }
   for(int i=0;i<28;i++){float x=Random.Range(-55,55),z=Random.Range(-60,62);if(Mathf.Abs(x-ForestLayout.DesignRiverX(z))<7||ForestLayout.DesignPathDistance(x,z)<3||x>24&&z>37)continue;Model(i%3==0?"TroncoCaido":"RocaMusgo",new Vector3(x,ForestLayout.DesignHeight(x,z)-.1f,z),Random.Range(1,2.2f),rocks,Random.Range(0,360));}
   // Chunked blade meshes: real silhouette and wind, not a green flat floor.
   for(int cz=-4;cz<5;cz++)for(int cx=-4;cx<5;cx++)
   {
    var v=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();var colors=new List<Color>();
    for(int n=0;n<1250;n++)
    {
     float x=cx*15+Random.value*15,z=cz*15+Random.value*15;
     if(Mathf.Abs(x-ForestLayout.DesignRiverX(z))<5.3f||ForestLayout.DesignPathDistance(x,z)<1.85f||x>26&&x<42&&z>39)continue;
     float y=ForestLayout.DesignHeight(x,z);float a=Random.value*6.28f;float width=Random.Range(.022f,.055f),height=Random.Range(.19f,.57f);
     var side=new Vector3(Mathf.Cos(a)*width,0,Mathf.Sin(a)*width);var bend=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*height*.35f;var p=new Vector3(x,y,z);int k=v.Count;
     v.AddRange(new[]{p-side,p+side,p+Vector3.up*height*.6f+bend*.4f-side*.45f,p+Vector3.up*height*.6f+bend*.4f+side*.45f,p+Vector3.up*height+bend});
     tri.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3,k+2,k+4,k+3});uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,.6f),new Vector2(1,.6f),new Vector2(.5f,1)});
     Color c=Color.Lerp(Hex("#3B542D"),Hex("#647344"),Random.value);colors.Add(c*.66f);colors.Add(c*.66f);colors.Add(c);colors.Add(c);colors.Add(Color.Lerp(c,Hex("#899558"),.25f));
    }
    var g=MeshObject("Pasto_"+cx+"_"+cz,v,tri,uv,grass,plants,false,colors);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
   }
  }
  static void Cave()
  {
   var root=Group("05 · Cueva del eco");
   var portal=Model("EntradaCueva",new Vector3(34,2.7f,44),9,root,0);
   // Real traversable tunnel, with inward-facing rock surfaces and a solid back wall.
   var v=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();int sides=14,rings=14;
   for(int j=0;j<=rings;j++)for(int i=0;i<=sides;i++)
   {float a=i/(float)sides*Mathf.PI;float rr=5.5f+Mathf.Sin(j*.8f+i*.7f)*.5f;v.Add(new Vector3(34+Mathf.Cos(a)*rr,2.8f+Mathf.Sin(a)*rr,43+j*2));uv.Add(new Vector2(i*.3f,j*.5f));}
   for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){int k=j*(sides+1)+i;tri.AddRange(new[]{k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1});}
   var caveMat=Mat("CuevaInterior",Hex("#68716C"));caveMat.SetTexture("_BaseMap",modelMats["RocaMusgo"].GetTexture("_BaseMap"));caveMat.SetFloat("_Cull",0);
   MeshObject("Bóveda rocosa",v,tri,uv,caveMat,root,true);
   Box("Piso de cueva",new Vector3(34,2.6f,58),new Vector3(11,.4f,29),caveMat,root);
   Box("Fondo de cueva",new Vector3(34,6,71.5f),new Vector3(12,8,2),caveMat,root);
   for(int j=0;j<10;j++)
   {float z=45+j*2.6f;foreach(float x in new[]{25f,43f}){var r=Model("RocaMusgo",new Vector3(x,2.5f,z),Random.Range(6,10),rocks,Random.Range(0,360));r.transform.localScale=new Vector3(.4f,1,1.1f);}Model("RocaMusgo",new Vector3(34,8.2f,z),Random.Range(3,5),rocks,Random.Range(0,360));}
   for(int j=0;j<3;j++)
   {float z=49+j*8;Box("Baliza",new Vector3(30,3.1f,z),new Vector3(.2f,.55f,.2f),gold,root);var l=new GameObject("Luz de baliza").AddComponent<Light>();l.transform.SetParent(root);l.transform.position=new Vector3(30,3.5f,z);l.color=Hex("#F5C482");l.intensity=2.2f;l.range=8;l.shadows=LightShadows.None;}
  }
  static void Details()
  {
   var root=Group("08 · Ruinas y suelo Meshy");root.localScale=Vector3.one*2;
   // Ground assets sit over the collision terrain; their silhouettes remain shallow.
   for(int z=-30;z<=32;z+=5)for(int x=-27;x<=29;x+=5)
   {
    if(Mathf.Abs(x-ForestLayout.RiverX(z))<3.2f||x>12&&x<22&&z>19)continue;
    var floor=Model("SueloBosque",new Vector3(x,ForestLayout.Height(x,z)+.025f,z),5.8f,root,Random.Range(0,4)*90,true);
    floor.transform.localScale=new Vector3(1,.14f,1);
   }
   for(int i=0;i<ForestLayout.Path.Length-1;i++)
   {
    var a=ForestLayout.Path[i]*.5f;var b=ForestLayout.Path[i+1]*.5f;
    int n=Mathf.CeilToInt(Vector2.Distance(a,b)/2.5f);
    for(int j=0;j<n;j++) {var v=Vector2.Lerp(a,b,j/(float)n);if(Mathf.Abs(v.x-ForestLayout.RiverX(v.y))<2.8f)continue;
     var g=Model("SenderoPiedra",new Vector3(v.x,ForestLayout.Height(v.x,v.y)+.09f,v.y),3,root,Mathf.Atan2(b.x-a.x,b.y-a.y)*Mathf.Rad2Deg,true);g.transform.localScale=new Vector3(.72f,.18f,1);}
   }
   Model("ArcoRuina",new Vector3(-2,ForestLayout.Height(-2,1),1),14,root,12);
   foreach(var p in new[]{new Vector3(-10,0,-9),new Vector3(3,0,-4),new Vector3(10,0,13),new Vector3(22,0,18)})
   {var q=p;q.y=ForestLayout.Height(q.x,q.z);Model("ColumnaRota",q,Random.Range(4,7),root,Random.Range(-20,20));}
   for(int i=0;i<140;i++)
   {float x=Random.Range(-29,30),z=Random.Range(-30,32);if(Mathf.Abs(x-ForestLayout.RiverX(z))<3||ForestLayout.PathDistance(x,z)<1.5f||x>12&&x<22&&z>19)continue;
    string name=i%8==0?"Raices":i%5==0?"Escombros":"ArbustoRojo";
    Model(name,new Vector3(x,ForestLayout.Height(x,z),z),name=="ArbustoRojo"?Random.Range(.45f,1.1f):Random.Range(1.3f,2.4f),root,Random.Range(0,360),name!="ArbustoRojo");}
  }
  static void Wayfinding()
  {
   var root=Group("06 · Señalética del recorrido");
   Sign("BOSQUE SONORO","RESERVA DEL ECO\n01  BOSQUE  /  02  RÍO  /  03  CUEVA",new Vector3(-30,0,-37),25,root);
   Sign("VADO DEL RÍO","02  /  AGUA POCO PROFUNDA\nCruzar hacia la cueva →",new Vector3(5,0,11),-20,root);
   Sign("CUEVA DEL ECO","03  /  INTERIOR\nF · encender linterna",new Vector3(27,0,39),0,root);
  }
  static void Sign(string title,string body,Vector3 p,float yaw,Transform parent)
  {
   p.y=ForestLayout.DesignHeight(p.x,p.z);var r=new GameObject(title).transform;r.SetParent(parent);r.position=p;r.rotation=Quaternion.Euler(0,yaw,0);
   foreach(float x in new[]{-.9f,.9f}){var g=Box("Poste",Vector3.zero,new Vector3(.14f,2.2f,.14f),bark,r);g.transform.localPosition=new Vector3(x,1.1f,0);g.transform.localRotation=Quaternion.identity;}
   var board=Box("Panel",Vector3.zero,new Vector3(2.5f,1.05f,.12f),dark,r);board.transform.localPosition=new Vector3(0,1.75f,0);board.transform.localRotation=Quaternion.identity;
   Label3D(title,new Vector3(0,1.98f,-.07f),.075f,Hex("#E5D6B8"),r);
   Label3D(body,new Vector3(0,1.62f,-.07f),.038f,Hex("#B6C8AF"),r);
  }
  static void Label3D(string text,Vector3 p,float size,Color color,Transform parent)
  {var g=new GameObject("Texto");g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localRotation=Quaternion.identity;var tm=g.AddComponent<TextMesh>();tm.text=text;tm.fontSize=64;tm.characterSize=size;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=color;}
  static void Lighting()
  {
   var root=Group("07 · Luz y atmósfera");var sun=new GameObject("Sol de tarde").AddComponent<Light>();sun.transform.SetParent(root);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(38,-42,0);sun.color=Hex("#FFE3AE");sun.intensity=1.45f;sun.shadows=LightShadows.Soft;sun.shadowBias=.035f;RenderSettings.sun=sun;
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Hex("#8BA6AA");RenderSettings.ambientEquatorColor=Hex("#788A7B");RenderSettings.ambientGroundColor=Hex("#3F4739");RenderSettings.ambientIntensity=1.4f; var fill=new GameObject("Luz difusa del cielo").AddComponent<Light>();fill.type=LightType.Directional;fill.transform.rotation=Quaternion.Euler(65,145,0);fill.color=new Color(.68f,.78f,1);fill.intensity=.65f;fill.shadows=LightShadows.None; UnityEngine.DynamicGI.UpdateEnvironment();
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=Hex("#A1B6B1");RenderSettings.fogDensity=.007f;
   var sky=Mat("Cielo",Hex("#A0BABB"),"Skybox/Procedural");sky.SetColor("_SkyTint",Hex("#819EA3"));sky.SetColor("_GroundColor",Hex("#586D5D"));sky.SetFloat("_Exposure",1.15f);sky.SetFloat("_AtmosphereThickness",.8f);RenderSettings.skybox=sky;
   var volume=new GameObject("Color y exposición").AddComponent<Volume>();volume.transform.SetParent(root);volume.isGlobal=true;
   var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);var bloom=profile.Add<Bloom>();bloom.intensity.Override(.25f);bloom.threshold.Override(1.15f);var vig=profile.Add<Vignette>();vig.intensity.Override(.18f);var col=profile.Add<ColorAdjustments>();col.postExposure.Override(.25f);col.contrast.Override(8);col.saturation.Override(-5);
   string vp=Root+"/Generated/ForestVolume.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(vp))AssetDatabase.DeleteAsset(vp);AssetDatabase.CreateAsset(profile,vp);foreach(var c in profile.components)AssetDatabase.AddObjectToAsset(c,profile);volume.sharedProfile=profile;
  }
  static void PlayerAndUI()
  {
   var player=new GameObject("Explorador");player.transform.position=new Vector3(-13,ForestLayout.Height(-13,-21.5f)+.1f,-21.5f);player.transform.rotation=Quaternion.Euler(0,28,0);
   var cc=player.AddComponent<CharacterController>();cc.height=1.78f;cc.radius=.28f;cc.center=new Vector3(0,.89f,0);cc.stepOffset=.32f;cc.slopeLimit=48;
   var view=new GameObject("Mirada").transform;view.SetParent(player.transform,false);view.localPosition=new Vector3(0,1.66f,0);
   var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.nearClipPlane=.07f;camera.farClipPlane=380;camera.fieldOfView=65;camera.transform.SetPositionAndRotation(view.position,view.rotation);camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=true;camera.gameObject.AddComponent<AudioListener>();camera.gameObject.AddComponent<CinemachineBrain>();
   var rig=new GameObject("Cámara primera persona").AddComponent<CinemachineCamera>();rig.Follow=view;rig.Lens.FieldOfView=65;rig.Lens.NearClipPlane=.07f;rig.Lens.FarClipPlane=380;rig.gameObject.AddComponent<CinemachineHardLockToTarget>();rig.gameObject.AddComponent<CinemachineRotateWithFollowTarget>();
   var flashlight=new GameObject("Linterna").AddComponent<Light>();flashlight.transform.SetParent(view,false);flashlight.type=LightType.Spot;flashlight.range=25;flashlight.spotAngle=65;flashlight.innerSpotAngle=35;flashlight.intensity=5;flashlight.color=Hex("#DFE6D4");flashlight.shadows=LightShadows.Soft;flashlight.enabled=false;
   var explorer=player.AddComponent<ForestExplorer>();explorer.view=view;
   var canvas=new GameObject("HUD · Bosque Sonoro").AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;var scaler=canvas.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);
   var panel=Panel(canvas.transform,"Cabecera",new Vector2(35,-32),new Vector2(480,118),new Vector2(0,1),Hex("#142B28"));
   UIText(panel,"RESERVA DEL ECO",new Vector2(22,-16),new Vector2(430,21),13,Hex("#B7BD91"));
   UIText(panel,"BOSQUE SONORO",new Vector2(20,-40),new Vector2(440,40),30,Hex("#F0EAD8"));
   explorer.locationText=UIText(panel,"01 / BOSQUE DE COIHUES",new Vector2(22,-88),new Vector2(430,22),13,Hex("#B9C6B8"));
   var stats=Panel(canvas.transform,"Estado",new Vector2(35,40),new Vector2(320,116),new Vector2(0,0),new Color(.07f,.14f,.13f,.88f));
   explorer.statsText=UIText(stats,"VIDA 100 · CANSANCIO 0%",new Vector2(18,-14),new Vector2(285,45),13,Hex("#DDE2CA"));
   explorer.healthFill=Bar(stats,new Vector2(18,-71),Hex("#A8B97A"));explorer.staminaFill=Bar(stats,new Vector2(18,-91),Hex("#C3AA74"));
   explorer.hintText=UIText(canvas.transform,"WASD caminar   SHIFT correr   H herida   F linterna   R volver   ESC cursor",new Vector2(390,85),new Vector2(1100,32),12,Hex("#EEEBD9"),new Vector2(0,0));
   explorer.audioText=UIText(canvas.transform,"WWISE / INTEGRACIÓN PENDIENTE",new Vector2(390,54),new Vector2(650,24),11,Hex("#B4C5B6"),new Vector2(0,0));
   var dot=Panel(canvas.transform,"Retícula",Vector2.zero,new Vector2(3,3),new Vector2(.5f,.5f),Hex("#E8E8D2"));
  }
  static RectTransform Panel(Transform parent,string name,Vector2 p,Vector2 size,Vector2 anchor,Color color)
  {var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.anchoredPosition=p;r.sizeDelta=size;g.GetComponent<Image>().color=color;return r;}
  static Text UIText(Transform parent,string text,Vector2 p,Vector2 size,int fontSize,Color color,Vector2? anchor=null)
  {var g=new GameObject("Texto",typeof(RectTransform),typeof(Text));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=anchor??new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=p;r.sizeDelta=size;var txt=g.GetComponent<Text>();txt.text=text;txt.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");txt.fontSize=fontSize;txt.color=color;txt.raycastTarget=false;return txt;}
  static Image Bar(Transform parent,Vector2 p,Color c)
  {var bg=Panel(parent,"Barra",p,new Vector2(280,5),new Vector2(0,1),Hex("#354940"));var fill=Panel(bg,"Valor",Vector2.zero,new Vector2(280,5),new Vector2(0,1),c).GetComponent<Image>();fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;return fill;}
 }
}


