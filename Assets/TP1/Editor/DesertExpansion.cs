using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using Random=UnityEngine.Random;
namespace TP1.Editor {
 public static class DesertExpansion {
  const string Dir="Assets/TP1/Generated/Desert";
  static Transform root;
  static readonly Dictionary<string,Material> mats=new();
  static readonly string[] Kinds={"MesaArenisca","ArcoDesierto","AgujaDesierto","RocasDesierto","LajaDesierto","DunaDesierto","CactusCandelabro","CactusRedondo","AgaveDesierto","MatorralDesierto","ArbolDesierto","TroncoDesierto","PortalDesierto","MuroDesierto","AnforasDesierto","CarretaDesierto"};
  static Color C(string h){ColorUtility.TryParseHtmlString(h,out var c);return c;}
  static Bounds B(Transform t){var rr=t.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
  static Material Mat(string name,string shader,Color c){
   string path=Dir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}m.shader=Shader.Find(shader);
   m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.12f);m.enableInstancing=true;return m;
  }
  static Mesh SaveMesh(Mesh mesh,string name){
   mesh.name=name;string path=Dir+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(old){old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.triangles=mesh.triangles;old.uv=mesh.uv;old.normals=mesh.normals;old.colors=mesh.colors;old.bounds=mesh.bounds;old.name=name;old.UploadMeshData(false);EditorUtility.SetDirty(old);Object.DestroyImmediate(mesh);return old;}
   AssetDatabase.CreateAsset(mesh,path);return mesh;
  }
  static Transform Model(string kind,float x,float z,float size,float yaw=0,bool horizontal=false,float sink=.04f){
   string folder="Assets/TP1/Art/Meshy/"+kind;
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/"+kind+".fbx");
   var g=new GameObject(kind).transform;
   var child=(GameObject)PrefabUtility.InstantiatePrefab(prefab);child.transform.SetParent(g,false);
   var b=B(g);float s=size/(horizontal?Mathf.Max(b.size.x,b.size.z):b.size.y);
   child.transform.localScale*=s;child.transform.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z)*s;
   if(!mats.TryGetValue(kind,out var m)){
    m=Mat(kind,"Universal Render Pipeline/Lit",Color.white);m.SetFloat("_Cull",0);
    m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+kind+"_textures/base_color.png"));
    string np=folder+"/"+kind+"_textures/normal.png";
    var imp=AssetImporter.GetAtPath(np) as TextureImporter;
    if(imp){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(np));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.6f);}
    mats[kind]=m;
   }
   foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=Enumerable.Repeat(m,r.sharedMaterials.Length).ToArray();r.gameObject.isStatic=true;}
   g.SetParent(root,true);g.position=new Vector3(x,DesertLayout.Height(x,z)-sink,z);g.rotation=Quaternion.Euler(0,yaw,0);
   if(kind=="MesaArenisca"||kind=="RocasDesierto"||kind=="LajaDesierto"){
    var bounds=B(g);float floor=DesertLayout.Height(x,z);
    foreach(float dx in new[]{-.4f,0f,.4f})foreach(float dz in new[]{-.4f,0f,.4f})floor=Mathf.Min(floor,DesertLayout.Height(x+bounds.size.x*dx,z+bounds.size.z*dz));
    g.position=new Vector3(x,floor-sink,z);
   }
   if(kind=="ArbolDesierto"){var c=g.gameObject.AddComponent<CapsuleCollider>();c.height=size*.5f;c.radius=.32f;c.center=Vector3.up*c.height*.5f;}
   else if(kind!="AgaveDesierto"&&kind!="MatorralDesierto") foreach(var mf in g.GetComponentsInChildren<MeshFilter>())mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
   return g;
  }
  static void Barrier(Vector3 p,Vector3 size){
   var g=new GameObject("Límite del cañón");g.transform.SetParent(root,false);g.transform.position=p;g.AddComponent<BoxCollider>().size=size;
  }
  static void Ground(){
   var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();const int nx=166,nz=200;
   for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){float px=-128+x*.5f,pz=-50+z*.5f;v.Add(new Vector3(px,DesertLayout.Height(px,pz),pz));uv.Add(new Vector2(px*.2f,pz*.2f));}
   for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){int i=z*(nx+1)+x;t.AddRange(new[]{i,i+nx+1,i+1,i+1,i+nx+1,i+nx+2});}
   var mesh=new Mesh{name="Arena del cañón"};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();mesh=SaveMesh(mesh,"Arena");
   var g=new GameObject("Arena del cañón");g.transform.SetParent(root,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshCollider>().sharedMesh=mesh;
   var sand=Mat("Arena","TP1/DesertSand",C("#C5A16D"));sand.SetColor("_RockColor",C("#8A6345"));g.AddComponent<MeshRenderer>().sharedMaterial=sand;
   // Deform a corridor in the existing terrain. Both meshes share exactly the x=-45 seam.
   var terrain=GameObject.Find("Terreno");var tm=Object.Instantiate(terrain.GetComponent<MeshFilter>().sharedMesh);var vv=tm.vertices;
   for(int i=0;i<vv.Length;i++){var p=terrain.transform.TransformPoint(vv[i]);if(p.x<-29&&Mathf.Abs(p.z+8)<12){p.y=DesertLayout.Height(p.x,p.z);vv[i]=terrain.transform.InverseTransformPoint(p);}}
   tm.vertices=vv;tm.RecalculateNormals();tm.RecalculateBounds();tm=SaveMesh(tm,"TerrenoConPaso");terrain.GetComponent<MeshFilter>().sharedMesh=tm;terrain.GetComponent<MeshCollider>().sharedMesh=tm;
   // Remove grass strands from the open crossing, retaining the woodland shoulders.
   var grass=GameObject.Find("Praderas suaves");
   if(grass){var gm=Object.Instantiate(grass.GetComponent<MeshFilter>().sharedMesh);var gv=gm.vertices;var gt=gm.triangles;var keep=new List<int>();
    for(int i=0;i<gt.Length;i+=3){var p=grass.transform.TransformPoint((gv[gt[i]]+gv[gt[i+1]]+gv[gt[i+2]])/3);if(p.x<-23&&Mathf.Abs(p.z+8)<6)continue;keep.AddRange(new[]{gt[i],gt[i+1],gt[i+2]});}
    gm.triangles=keep.ToArray();grass.GetComponent<MeshFilter>().sharedMesh=SaveMesh(gm,"PastoConPaso");
   }
  }
  static void ClearCrossing(Transform world){
   var all=new List<Transform>();foreach(Transform group in world)foreach(Transform t in group)all.Add(t);
   foreach(var t in all){
    var p=t.position;
    if(p.x<-18&&p.x>-42&&DesertLayout.PathDistance(p.x,p.z)<4)t.gameObject.SetActive(false);
    if(t.name=="Acantilado"&&p.x<-35&&p.z>-20&&p.z<4)t.gameObject.SetActive(false);
   }
   foreach(Transform t in world)if(t.name=="Límite del sendero"&&t.position.x<-38)t.gameObject.SetActive(false);
   Barrier(new Vector3(-39.5f,10,-30),new Vector3(.5f,30,20));
   Barrier(new Vector3(-39.5f,10,23),new Vector3(.5f,30,38));
   Barrier(new Vector3(-116,15,0),new Vector3(.5f,50,84));
   Barrier(new Vector3(-80,15,-39),new Vector3(73,50,.5f));
   Barrier(new Vector3(-80,15,39),new Vector3(73,50,.5f));
  }
  static void Landmarks(){
   // A distant arch and a lower caravan ruin give the path two distinct destinations.
   Model("ArcoDesierto",-78,6,13,132);
   Model("AgujaDesierto",-84,0,7,28,false,.3f);
   Model("PortalDesierto",-96,25,5.7f,132);
   Model("MuroDesierto",-102,24,3.2f,118);
   Model("MuroDesierto",-94,31,2.5f,32);
   Model("MuroDesierto",-101,31,1.6f,20);
   Model("CarretaDesierto",-90,21,2.2f,135);
   Model("AnforasDesierto",-97,29,.85f,35);
   Model("AnforasDesierto",-103,22,.6f,170);
   Model("TroncoDesierto",-85,22,4.5f,28,true);
   Model("ArbolDesierto",-89,29,6.8f,15);
   Model("ArbolDesierto",-62,-15,5.2f,225);
   Model("ArbolDesierto",-101,5,5.6f,50);
   Model("ArbolDesierto",-53,9,4.3f,92);
   // Perimeter silhouettes overlap and stay off the main walking route.
   for(int i=0;i<8;i++){
    float x=-49-i*9.1f;
    Model("MesaArenisca",x,-35-Random.Range(0,3),Random.Range(10,17),Random.Range(0,360),false,2.6f);
    Model("MesaArenisca",x,36+Random.Range(0,3),Random.Range(11,18),Random.Range(0,360),false,2.7f);
   }
   for(int i=0;i<6;i++)Model("MesaArenisca",-117,-30+i*12,Random.Range(12,18),Random.Range(0,360),false,3);
   foreach(var p in new[]{new Vector2(-48,-20),new Vector2(-51,6),new Vector2(-71,22),new Vector2(-83,-20),new Vector2(-106,-12),new Vector2(-105,31)}){
    Model("AgujaDesierto",p.x,p.y,Random.Range(6,10),Random.Range(0,360),false,.5f);
    Model("RocasDesierto",p.x+3,p.y-1,Random.Range(2,3.5f),Random.Range(0,360),false,.3f);
   }
   foreach(var p in new[]{new Vector2(-59,13),new Vector2(-72,-19),new Vector2(-96,-13),new Vector2(-109,12)}){
    var dune=Model("DunaDesierto",p.x,p.y,Random.Range(9,13),Random.Range(0,360),true,.5f);
    dune.localScale=Vector3.Scale(dune.localScale,new Vector3(1,.32f,1));
    foreach(var r in dune.GetComponentsInChildren<Renderer>())r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Arena.mat");
   }
   for(int i=0;i<18;i++){
    float x=Random.Range(-109,-48),z=Random.Range(-30,32);if(DesertLayout.PathDistance(x,z)<4)continue;
    var slab=Model("LajaDesierto",x,z,Random.Range(2.3f,5),Random.Range(0,360),true,.2f);slab.localScale=Vector3.Scale(slab.localScale,new Vector3(1,.27f,1));
   }
  }
  static void Details(){
   // Cluster plants around rocks; retain broad empty sand between clusters.
   for(int i=0;i<25;i++){
    float x=Random.Range(-108,-46),z=Random.Range(-29,30);
    if(DesertLayout.PathDistance(x,z)<5)continue;
    Model("RocasDesierto",x,z,Random.Range(.65f,1.6f),Random.Range(0,360),false,.17f);
    Model("CactusCandelabro",x+1.4f,z-.6f,Random.Range(1.9f,3.9f),Random.Range(0,360));
    Model("CactusRedondo",x-.8f,z+.9f,Random.Range(.4f,.75f),Random.Range(0,360));
    Model("AgaveDesierto",x+.9f,z+1.7f,Random.Range(.45f,.9f),Random.Range(0,360));
    for(int j=0;j<3;j++)Model("MatorralDesierto",x+Random.Range(-3,3),z+Random.Range(-3,3),Random.Range(.3f,.6f),Random.Range(0,360));
   }
   Model("CactusCandelabro",-59,-10,3.8f,175);
   Model("AgaveDesierto",-55,-11,.85f,30);
   Model("CactusRedondo",-56,-12,.65f,76);
   Model("TroncoDesierto",-67,11,3.4f,140,true);
   Model("TroncoDesierto",-98,-23,3.7f,17,true);
   Model("MatorralDesierto",-40,-12,.5f,90);
   Model("MatorralDesierto",-43,-5,.6f,20);
  }
  static void Sign(float x,float z,float yaw,string title,string subtitle){
   var g=new GameObject("Señal · "+title).transform;g.SetParent(root,true);g.position=new Vector3(x,ForestLayout.Height(x,z),z);g.rotation=Quaternion.Euler(0,yaw,0);
   var wood=Mat("Poste","Universal Render Pipeline/Lit",C("#493F2D"));
   var pole=GameObject.CreatePrimitive(PrimitiveType.Cube);pole.transform.SetParent(g,false);pole.transform.localPosition=new Vector3(0,.7f,0);pole.transform.localScale=new Vector3(.1f,1.4f,.1f);pole.GetComponent<Renderer>().sharedMaterial=wood;
   var board=GameObject.CreatePrimitive(PrimitiveType.Cube);board.transform.SetParent(g,false);board.transform.localPosition=new Vector3(0,1.4f,0);board.transform.localScale=new Vector3(1.8f,.65f,.1f);board.GetComponent<Renderer>().sharedMaterial=wood;
   var text=new GameObject("Inscripción").AddComponent<TextMesh>();text.transform.SetParent(g,false);text.transform.localPosition=new Vector3(0,1.4f,-.06f);text.text=title+"\n"+subtitle;text.fontSize=48;text.characterSize=.035f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=C("#E9D5A1");
  }
  static void Hud(){
   var e=Object.FindFirstObjectByType<ForestExplorer>();e.stamina=100;e.sprintDuration=20;e.staminaRecoveryDuration=10;e.staminaRecoveryDelay=1.5f;
   if(!e.GetComponent<DesertAtmosphere>())e.gameObject.AddComponent<DesertAtmosphere>();
   var panel=e.statsText.transform.parent as RectTransform;panel.sizeDelta=new Vector2(320,139);
   e.statsText.rectTransform.sizeDelta=new Vector2(285,45);
   e.healthFill.rectTransform.parent.GetComponent<RectTransform>().anchoredPosition=new Vector2(18,-69);
   var bar=e.staminaFill.rectTransform.parent.GetComponent<RectTransform>();bar.anchoredPosition=new Vector2(18,-116);bar.sizeDelta=new Vector2(280,9);
   e.staminaFill.rectTransform.sizeDelta=new Vector2(280,9);
   string spritePath=Dir+"/UIBar.png";
   if(!System.IO.File.Exists(spritePath)){var tex=new Texture2D(4,4);tex.SetPixels(Enumerable.Repeat(Color.white,16).ToArray());tex.Apply();System.IO.File.WriteAllBytes(spritePath,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(spritePath);}
   var ti=(TextureImporter)AssetImporter.GetAtPath(spritePath);if(ti.textureType!=TextureImporterType.Sprite){ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;ti.SaveAndReimport();}
   var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
   e.staminaFill.sprite=sprite;e.healthFill.sprite=sprite;
   e.staminaFill.type=Image.Type.Filled;e.staminaFill.fillMethod=Image.FillMethod.Horizontal;e.staminaFill.fillOrigin=0;
   e.healthFill.type=Image.Type.Filled;e.healthFill.fillMethod=Image.FillMethod.Horizontal;e.healthFill.fillOrigin=0;
   if(!panel.Find("StaminaLabel")){
    var label=Object.Instantiate(e.statsText,panel);label.name="StaminaLabel";label.text="STAMINA   /   SPRINT";label.fontSize=11;label.rectTransform.anchoredPosition=new Vector2(18,-91);label.rectTransform.sizeDelta=new Vector2(280,20);
   }
   EditorUtility.SetDirty(e);
  }
  [MenuItem("TP1/Agregar desierto")]
  public static void Apply(){
   if(Application.isPlaying)throw new Exception("Salir de Play");
   if(GameObject.Find("11 · Cañón del ocaso")){Hud();return;}
   foreach(var k in Kinds)if(!AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TP1/Art/Meshy/"+k+"/"+k+".fbx"))throw new Exception("Falta "+k);
   System.IO.Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
   var world=GameObject.Find("BOSQUE SONORO — TP1").transform;
   root=new GameObject("11 · Cañón del ocaso").transform;root.SetParent(world,true);
   Random.InitState(7042);mats.Clear();ClearCrossing(world);Ground();Landmarks();Details();Sign(-17,-10,-20,"CAÑÓN DEL OCASO","← Paso de arenisca");Hud();
   EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
   Debug.Log("DESERT_EXPANSION_COMPLETE");
  }
 }
}
