using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace TP1.Editor {
 public static class ScenePlacementPass {
  const string Dir="Assets/TP1/Generated/Placement";
  static Bounds BoundsOf(Transform t) {var rr=t.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
  [MenuItem("TP1/Acomodar meshes")]
  public static void Apply() {
   var scene=EditorSceneManager.GetActiveScene();
   if(GameObject.Find("PlacementPass_v1"))return;
   EditorSceneManager.SaveScene(scene,"Assets/TP1/Scenes/BosqueSonoro_AntesAjuste.unity",true);
   System.IO.Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
   var world=GameObject.Find("BOSQUE SONORO — TP1").transform;
   var roots=new List<Transform>();foreach(Transform group in world)foreach(Transform t in group)if(t.GetComponentsInChildren<Renderer>().Length>0)roots.Add(t);
   int floorCount=0,grounded=0,moved=0;
   foreach(var t in roots) {
    string n=t.name;var p=t.position;
    if(n=="SueloBosque"||n=="SenderoPiedra") {
     bool path=n=="SenderoPiedra";
     if(!path)t.localScale=Vector3.Scale(t.localScale,new Vector3(.865f,1,.865f));
     var bounds=BoundsOf(t);
     foreach(var mf in t.GetComponentsInChildren<MeshFilter>()) {
      var mesh=Object.Instantiate(mf.sharedMesh);var v=mesh.vertices;var w=new Vector3[v.Length];
      for(int i=0;i<v.Length;i++) {
       w[i]=mf.transform.TransformPoint(v[i]);
       float relief=Mathf.Clamp(w[i].y-bounds.min.y,0,path?.07f:.04f);
       w[i].y=ForestLayout.Height(w[i].x,w[i].z)+(path?.035f:.008f)+relief;
       v[i]=mf.transform.InverseTransformPoint(w[i]);
      }
      for(int sub=0;sub<mesh.subMeshCount;sub++) {
       var old=mesh.GetTriangles(sub);var keep=new List<int>();
       for(int i=0;i<old.Length;i+=3) {
        var c=(w[old[i]]+w[old[i+1]]+w[old[i+2]])/3f;
        bool river=ForestLayout.RiverDistance(c.x,c.z)<.08f;
        bool corridor=!path&&ForestLayout.PathDistance(c.x,c.z)<1.15f;
        if(!river&&!corridor)keep.AddRange(new[]{old[i],old[i+1],old[i+2]});
       }
       mesh.SetTriangles(keep,sub);
      }
      mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();
      string assetPath=Dir+"/Floor_"+(floorCount++)+".asset";
      var existing=AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
      if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}
      else AssetDatabase.CreateAsset(mesh,assetPath);
      mf.sharedMesh=mesh;
      if(path) {var col=mf.GetComponent<MeshCollider>();if(!col)col=mf.gameObject.AddComponent<MeshCollider>();col.sharedMesh=mesh;}
     }
     continue;
    }
    if(n=="ArcoRuina"){t.rotation=Quaternion.Euler(0,45,0);t.position+=Vector3.down*.4f;}
    if(n=="ColumnaRota"&&p.x< -8){p.x=-12.5f;t.position=p;moved++;}
    if(n=="ColumnaRota"&&p.x>0&&p.x<6&&p.z<0){p.x=-4;p.z=-13;t.position=p;moved++;}
    if(n=="Pino"||n=="Coihue"||n=="Helecho"||n=="ArbustoRojo"||n=="Raices"||n=="Escombros"||n=="TroncoCaido"||n=="ColumnaRota") {
     p=t.position;var b=BoundsOf(t);float radius=Mathf.Min(2,Mathf.Min(b.extents.x,b.extents.z));
     if(n!="ColumnaRota" && ForestLayout.PathDistance(p.x,p.z)<1.4f+radius) {
      float eps=.15f;float dx=ForestLayout.PathDistance(p.x+eps,p.z)-ForestLayout.PathDistance(p.x-eps,p.z);
      float dz=ForestLayout.PathDistance(p.x,p.z+eps)-ForestLayout.PathDistance(p.x,p.z-eps);
      var dir=new Vector3(dx,0,dz).normalized;if(dir.sqrMagnitude<.1f)dir=Vector3.left;
      for(int j=0;j<20&&ForestLayout.PathDistance(p.x,p.z)<1.4f+radius;j++)p+=dir*.25f;
      t.position=p;moved++;
     }
     b=BoundsOf(t);t.position+=Vector3.up*(ForestLayout.Height(p.x,p.z)-b.min.y-.025f);grounded++;
    }
    if(n=="RocaMusgo"&&p.z>22&&p.z<37) {
     var b=BoundsOf(t);
     if(p.y>=3.8f) {if(b.min.y<3.65f)t.position+=Vector3.up*(3.65f-b.min.y);}
     else if(p.x>10&&p.x<16&&b.max.x>14.5f)t.position+=Vector3.left*(b.max.x-14.5f);
     else if(p.x>18&&p.x<24&&b.min.x<19.5f)t.position+=Vector3.right*(19.5f-b.min.x);
    }
   }
   // Match the visible bank to its actual water line; leave the ford open.
   new GameObject("PlacementPass_v1").transform.SetParent(world);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
   Debug.Log($"PLACEMENT conformed={floorCount} grounded={grounded} cleared={moved}");
  }
 }
}
