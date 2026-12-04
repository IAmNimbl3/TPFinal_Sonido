using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
namespace TP1.Editor {
 public static class AudioSurfaceVerification {
  static ForestExplorer player;static int index,phase;static double next;static List<string> report;
  static readonly string[] Labels={"Pasto","Piedra","Agua","Cueva","Sano","Herido","Descansado","Agotado"};
  static readonly Vector2[] Points={new(-20,-20),new(-13,-21.5f),new(ForestLayout.RiverX(7.5f),7.5f),new(17,26),new(-20,-20),new(-20,-20),new(-20,-20),new(-20,-20)};
  public static void Run(){
   player=Object.FindFirstObjectByType<ForestExplorer>();
   if(!Application.isPlaying||!player.AudioReady)throw new System.Exception("Audio no disponible");
   player.paused=true;report=new();index=0;phase=0;next=0;
   EditorApplication.update-=Tick;EditorApplication.update+=Tick;
  }
  static void Tick(){
   if(!Application.isPlaying||!player){EditorApplication.update-=Tick;return;}
   player.fatigue=index==7?90:0;player.health=index==5?10:100;
   if(EditorApplication.timeSinceStartup<next)return;
   if(phase==0){
    var p=Points[index];player.Teleport(new Vector3(p.x,ForestLayout.Height(p.x,p.y)+.15f,p.y));
    next=EditorApplication.timeSinceStartup+1.5;phase=1;return;
   }
   if(phase==1){
    AkUnitySoundEngine.StopAll();uint sw;var result=AkUnitySoundEngine.GetSwitch("Footstep_Type",AkUnitySoundEngine.GetAkGameObjectID(player.gameObject),out sw);
    var expected=index==0?"Grass":index==2?"Water":"Gravel";
    string ev=index<4?"Play_Footsteps":index<6?"Play_HurtMoan":"Play_Jugador_Cansancio";
    var capture=AkUnitySoundEngine.StartOutputCapture("Prueba-"+Labels[index]+".wav");
    uint id=AkUnitySoundEngine.PostEvent(ev,player.gameObject);
    report.Add(Labels[index]+" floor="+player.surface+" switch="+sw+" expected="+(index<4?AkUnitySoundEngine.GetIDFromString(expected):sw)+" query="+result+" enclosure="+player.enclosure+" event="+ev+" playingId="+id+" capture="+capture);
    File.WriteAllText("Verificacion/PruebaActual.txt",Labels[index]);
    next=EditorApplication.timeSinceStartup+(index==5?9:5);phase=2;return;
   }
   AkUnitySoundEngine.StopOutputCapture();AkUnitySoundEngine.StopAll();index++;phase=0;
   if(index<Labels.Length)return;
   File.WriteAllLines("Verificacion/Superficies-audio.txt",report);
   EditorApplication.update-=Tick;player.ResetExplorer();player.paused=true;
   Debug.Log("AUDIO_SURFACE_VERIFICATION_COMPLETE");
  }
 }
}
