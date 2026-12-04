using UnityEngine;
namespace TP1 {
 public static class DesertLayout {
  public static bool InDesert(Vector3 p)=>p.x < -42;
  public static readonly Vector2[] Route={new(-14,-12),new(-28,-9),new(-40,-8),new(-52,-7),new(-65,-4),new(-76,3),new(-87,14),new(-96,23)};
  public static float PathDistance(float x,float z){
   var p=new Vector2(x,z);float d=1000;
   for(int i=1;i<Route.Length;i++){var a=Route[i-1];var ab=Route[i]-a;d=Mathf.Min(d,Vector2.Distance(p,a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude)));}return d;
  }
  public static float Height(float x,float z){
   float dune=2.6f+Mathf.PerlinNoise(x*.045f+90,z*.045f+100)*2.3f+.45f*Mathf.Sin(z*.18f+x*.1f);
   float rim=Mathf.Max(Mathf.Abs(z)-27,-x-101);dune+=Mathf.Pow(Mathf.Clamp(rim,0,10)*.15f,2);
   float path=PathDistance(x,z);dune=Mathf.Lerp(3.1f,dune,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,8,path)));
   float edgeBlend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,12,Mathf.Abs(z+8)));
   float seam=ForestLayout.Height(Mathf.Max(-45,x),z);
   float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-29,-51,x));
   if(x>-45)t*=1-edgeBlend;
   else t=Mathf.Lerp(t,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-45,-61,x)),edgeBlend);
   return Mathf.Lerp(seam,dune,t);
  }
 }
}
