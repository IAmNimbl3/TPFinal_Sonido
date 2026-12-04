using UnityEngine;
namespace TP1 {
 public class DesertAtmosphere:MonoBehaviour {
  Color forestFog;float forestDensity;
  void Start(){forestFog=RenderSettings.fogColor;forestDensity=RenderSettings.fogDensity;}
  void LateUpdate(){float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-35,-60,transform.position.x));RenderSettings.fogColor=Color.Lerp(forestFog,new Color(.72f,.64f,.49f),t);RenderSettings.fogDensity=Mathf.Lerp(forestDensity,.010f,t);}
  void OnDisable(){if(Application.isPlaying){RenderSettings.fogColor=forestFog;RenderSettings.fogDensity=forestDensity;}}
 }
}
