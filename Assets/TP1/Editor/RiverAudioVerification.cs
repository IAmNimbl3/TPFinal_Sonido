using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
namespace TP1.Editor {
 public static class RiverAudioVerification {
  static ForestExplorer player;static int step;static double next;static List<string> report;
  public static void Run() {
   player=Object.FindFirstObjectByType<ForestExplorer>();
   if(!Application.isPlaying||!player.AudioReady)throw new System.Exception("Audio no disponible");
   player.paused=true;AkUnitySoundEngine.StopAll();
   report=new List<string>();step=0;next=EditorApplication.timeSinceStartup+1;
   EditorApplication.update-=Tick;EditorApplication.update+=Tick;
  }
  static void Tick() {
   if(!Application.isPlaying||!player){EditorApplication.update-=Tick;return;}
   if(EditorApplication.timeSinceStartup<next)return;
   if(step%2==0&&step<6) {
    if(step>0)AkUnitySoundEngine.StopOutputCapture();
    float d=step==0?0:step==2?12:32;
    float x=ForestLayout.RiverX(0)-1.85f-d;
    player.Teleport(new Vector3(x,ForestLayout.Height(x,0)+.1f,0));
    next=EditorApplication.timeSinceStartup+1;step++;return;
   }
   if(step<6) {
    int type=(int)AkQueryRTPCValue.RTPCValue_Global;float value;
    AkUnitySoundEngine.GetRTPCValue("DistanceToRiver",AkUnitySoundEngine.AK_INVALID_GAME_OBJECT,0,out value,ref type);
    string label=step==1?"cerca":step==3?"medio":"lejos";
    AkUnitySoundEngine.StopAll();
    uint id=AkUnitySoundEngine.PostEvent("Play_Amb_Rio",player.gameObject);
    var result=AkUnitySoundEngine.StartOutputCapture("Rio-"+label+".wav");
    report.Add(label+" distance="+player.riverDistance+" rtpc="+value+" playingId="+id+" capture="+result);
    next=EditorApplication.timeSinceStartup+5;step++;return;
   }
   AkUnitySoundEngine.StopOutputCapture();AkUnitySoundEngine.StopAll();
   File.WriteAllLines("Verificacion-Rio.txt",report);
   player.ResetExplorer();player.paused=false;
   player.Post("Play_Amb_Bosque");player.Post("Play_Amb_Rio");player.Post("Play_HurtMoan");player.Post("Play_Jugador_Cansancio");
   EditorApplication.update-=Tick;Debug.Log("RIVER_VERIFICATION_COMPLETE "+string.Join(" | ",report));
  }
 }
}
