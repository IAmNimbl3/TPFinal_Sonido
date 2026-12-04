using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TP1
{
    [RequireComponent(typeof(CharacterController))]
    public class ForestExplorer : MonoBehaviour
    {
        public Transform view;
        public Text locationText, statsText, audioText, hintText;
        public Image healthFill, staminaFill;
        public float health = 100, fatigue;
        public string surface = "Grass", enclosure = "Exterior";
        public float riverDistance;
        public bool paused;
        CharacterController controller;
        float pitch, vertical, lastAudioUpdate;
        Vector3 spawn;
        bool stepsPlaying, initialized;
        Type engine;
        MethodInfo post, rtpc, state, switches;
        public bool AudioReady { get; private set; }
        void Start()
        {
            controller = GetComponent<CharacterController>(); spawn = transform.position;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            engine = AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("AkUnitySoundEngine") ?? a.GetType("AkSoundEngine")).FirstOrDefault(t=>t!=null);
            if(engine != null)
            {
                post=engine.GetMethod("PostEvent", new[]{typeof(string),typeof(GameObject)});
                rtpc=engine.GetMethod("SetRTPCValue",new[]{typeof(string),typeof(float)});
                state=engine.GetMethod("SetState",new[]{typeof(string),typeof(string)});
                switches=engine.GetMethod("SetSwitch",new[]{typeof(string),typeof(string),typeof(GameObject)});
            }
            Invoke(nameof(BeginAudio),1f);
        }
        void BeginAudio()
        {
            if(engine == null || post == null) return;
            var check=engine.GetMethod("IsInitialized",Type.EmptyTypes);
            if(check != null && !(bool)check.Invoke(null,null)) return;
            AudioReady = true; SetParameter("Health",health); SetParameter("Cansancio_Jugador",fatigue);
            state?.Invoke(null,new object[]{"Recinto","Exterior"});
            foreach(var e in new[]{"Play_Amb_Bosque","Play_Amb_Rio","Play_Amb_Cueva","Play_HurtMoan","Play_Jugador_Cansancio"}) Post(e);
            initialized=true;
        }
        public void Post(string name) { if(AudioReady) post?.Invoke(null,new object[]{name,gameObject}); }
        void SetParameter(string name,float value) { if(AudioReady) rtpc?.Invoke(null,new object[]{name,value}); }
        public void SetHealth(float value) { health=Mathf.Clamp(value,0,100); SetParameter("Health",health); }
        public void Teleport(Vector3 destination)
        {
            controller.enabled=false; transform.position=destination; controller.enabled=true; vertical=0;
        }
        public void ResetExplorer() { Teleport(spawn); SetHealth(100); fatigue=0; }
        void Update()
        {
            var k=Keyboard.current; var m=Mouse.current;
            if(k==null) return;
            if(k.escapeKey.wasPressedThisFrame) { paused=!paused; Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=paused; }
            if(k.rKey.wasPressedThisFrame) ResetExplorer();
            if(k.hKey.wasPressedThisFrame) SetHealth(health>15?10:100);
            if(k.fKey.wasPressedThisFrame) { var lamp=view.GetComponentInChildren<Light>(); if(lamp) lamp.enabled=!lamp.enabled; }
            Vector2 input=Vector2.zero;
            if(!paused && health>0)
            {
                if(k.wKey.isPressed) input.y++; if(k.sKey.isPressed) input.y--;
                if(k.dKey.isPressed) input.x++; if(k.aKey.isPressed) input.x--;
                input=Vector2.ClampMagnitude(input,1);
                if(m!=null && Cursor.lockState==CursorLockMode.Locked)
                {
                    var delta=m.delta.ReadValue()*0.085f;
                    transform.Rotate(0,delta.x,0); pitch=Mathf.Clamp(pitch-delta.y,-78,78);
                    view.localRotation=Quaternion.Euler(pitch,0,0);
                }
            }
            bool running=k.leftShiftKey.isPressed && input.sqrMagnitude>0.01f && fatigue<97 && health>=15;
            fatigue=Mathf.Clamp(fatigue+(running?12:-8)*Time.deltaTime,0,100);
            float speed=health<15?1.5f:running?5.7f:3.1f;
            if(controller.isGrounded && vertical<0) vertical=-2;
            vertical-=20*Time.deltaTime;
            controller.Move(((transform.right*input.x+transform.forward*input.y)*speed+Vector3.up*vertical)*Time.deltaTime);
            if(transform.position.y < -10) ResetExplorer();
            bool moving=new Vector2(controller.velocity.x,controller.velocity.z).sqrMagnitude>0.03f && controller.isGrounded && health>0;
            if(moving!=stepsPlaying) { Post(moving?"Play_Footsteps":"Stop_Footsteps"); stepsPlaying=moving; }
            if(Time.time-lastAudioUpdate>0.1f) { UpdateAudio(); lastAudioUpdate=Time.time; }
            UpdateHud();
        }
        void UpdateAudio()
        {
            var p=transform.position;
            riverDistance=Mathf.Clamp(Mathf.Abs(p.x-ForestLayout.RiverX(p.z))-3.4f,0,100);
            string nextEnclosure=p.z>43 && p.z<73 && Mathf.Abs(p.x-34)<5.6f?"Cueva":"Exterior";
            if(nextEnclosure!=enclosure)
            {
                enclosure=nextEnclosure;
                if(AudioReady) state?.Invoke(null,new object[]{"Recinto",enclosure});
                Post(enclosure=="Cueva"?"Set_Recinto_Cueva":"Set_Recinto_Exterior");
            }
            string nextSurface=riverDistance<0.5f && p.y<2?"Water":enclosure=="Cueva"||ForestLayout.PathDistance(p.x,p.z)<1.7f?"Gravel":"Grass";
            if(nextSurface!=surface || !initialized)
            { surface=nextSurface; if(AudioReady) switches?.Invoke(null,new object[]{"Footstep_Type",surface,gameObject}); }
            SetParameter("DistanceToRiver",riverDistance); SetParameter("Health",health); SetParameter("Cansancio_Jugador",fatigue);
        }
        void UpdateHud()
        {
            if(locationText) locationText.text=enclosure=="Cueva"?"03 / CUEVA DEL ECO":riverDistance<8?"02 / VADO DEL RÍO":"01 / BOSQUE DE COIHUES";
            if(statsText) statsText.text=$"VIDA {health:0}    •    CANSANCIO {fatigue:0}%\n{surface.ToUpperInvariant()}    /    RÍO {riverDistance:0.0} m";
            if(healthFill) healthFill.fillAmount=health/100;
            if(staminaFill) staminaFill.fillAmount=1-fatigue/100;
            if(audioText) audioText.text=AudioReady?"WWISE  /  CONECTADO":"WWISE  /  INTEGRACIÓN PENDIENTE";
            if(hintText) hintText.text=paused?"PAUSA · ESC para continuar":health<15?"Herido · H para recuperar vida":"WASD caminar   SHIFT correr   H herida   F linterna   R volver   ESC cursor";
        }
        void OnDisable()
        {
            if(!AudioReady)return;
            foreach(var e in new[]{"Stop_Footsteps","Stop_Amb_Bosque","Stop_Amb_Rio","Stop_Amb_Cueva","Stop_HurtMoan","Stop_Jugador_Cansancio"}) Post(e);
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        }
    }
    public static class ForestLayout
    {
        public static float RiverX(float z)=>8+7*Mathf.Sin(z*0.036f);
        public static readonly Vector2[] Path={new(-26,-43),new(-21,-28),new(-15,-12),new(-4,2),new(12,15),new(24,23),new(31,34),new(34,46),new(34,68)};
        public static float PathDistance(float x,float z)
        {
            var p=new Vector2(x,z);float d=1000;
            for(int i=1;i<Path.Length;i++){var a=Path[i-1];var b=Path[i];var ab=b-a;var q=a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);d=Mathf.Min(d,Vector2.Distance(p,q));}return d;
        }
        public static float Height(float x,float z)
        {
            float noise=Mathf.PerlinNoise(x*.025f+30,z*.025f+70)*1.5f+Mathf.PerlinNoise(x*.09f+2,z*.09f+5)*.4f;
            float edge=Mathf.Max(Mathf.Abs(x)-55,Mathf.Abs(z)-67);
            float h=1.8f+noise+Mathf.Pow(Mathf.Max(0,edge)*.13f,2);
            float r=Mathf.Abs(x-RiverX(z));h=Mathf.Lerp(.65f,h,Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,7,r)));
            if(z>39&&z<74&&Mathf.Abs(x-34)<7) h=Mathf.Lerp(h,2.8f,Mathf.Clamp01((7-Mathf.Abs(x-34))/2));
            return h;
        }
    }
}
