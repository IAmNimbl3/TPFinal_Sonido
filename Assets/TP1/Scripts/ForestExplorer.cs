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
        [Range(0,100)] public float stamina = 100;
        public float sprintDuration = 20, staminaRecoveryDuration = 10, staminaRecoveryDelay = 1.5f;
        public bool IsSprinting { get; private set; }
        public bool Exhausted { get; private set; }
        float recoveryWait;
        public string AmbientZone { get; private set; } = "Bosque";
        public string surface = "Grass", enclosure = "Exterior";
        public float riverDistance;
        public bool paused;
        // Movimiento automático para recorridos de prueba (TP1/Medir salida); vacío = teclado.
        [NonSerialized] public Vector2 autoMove;
        [NonSerialized] public bool autoRun;
        public Vector2 desertFadeX = new Vector2(-35, -60);
        CharacterController controller;
        GameObject ambience, wind, listener;
        float ambienceVolume = -1, footSpeed;
        float pitch, vertical;
        Vector3 spawn;
        bool stepsPlaying, initialized;
        bool quitting;
        readonly RaycastHit[] groundHits = new RaycastHit[32];
        Type engine;
        MethodInfo post, rtpc, state, switches;
        public bool AudioReady { get; private set; }
        public float Speed => footSpeed;
        MusicaInteractiva music;
        public string BankStatus { get; private set; } = "Sin cargar";
        public uint LastPlayingId { get; private set; }
        void Start()
        {
            controller = GetComponent<CharacterController>(); spawn = transform.position; music = GetComponent<MusicaInteractiva>();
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
            if(check != null && !(bool)check.Invoke(null,null)) { Invoke(nameof(BeginAudio),.5f); return; }
            var result=AkUnitySoundEngine.LoadBank("TP1_Unity",out uint bankId);
            BankStatus=result.ToString();
            if(result!=AKRESULT.AK_Success && result!=AKRESULT.AK_BankAlreadyLoaded) { Debug.LogError("TP1: banco no cargado: "+result); return; }
            AudioReady = true; SetParameter("Health",health); SetParameter("Cansancio_Jugador",fatigue);
            UpdateAudio();
            state?.Invoke(null,new object[]{"Recinto",enclosure});
            switches?.Invoke(null,new object[]{"Footstep_Type",surface,gameObject});
            StartAmbience();
            foreach(var e in new[]{"Play_HurtMoan","Play_Jugador_Cansancio"}) Post(e);
            initialized=true;
        }
        public void Post(string name) => Post(name,gameObject);
        void Post(string name,GameObject target) { if(AudioReady && target) { LastPlayingId=AkUnitySoundEngine.PostEvent(name,target); if(LastPlayingId==0 && name.StartsWith("Play_")) { AudioReady=false; BankStatus="Evento no disponible: "+name; Debug.LogError("TP1: evento rechazado: "+name); } } }
        void SetParameter(string name,float value) { if(AudioReady) rtpc?.Invoke(null,new object[]{name,value}); }
        public void SetHealth(float value) { health=Mathf.Clamp(value,0,100); SetParameter("Health",health); }
        public void Teleport(Vector3 destination)
        {
            controller.enabled=false; transform.position=destination; controller.enabled=true; vertical=0;
        }
        public void ResetExplorer() { Teleport(spawn); SetHealth(100); fatigue=0; stamina=100; recoveryWait=0; Exhausted=false; }
        // Los tres ambientes suenan siempre: el State Recinto de Wwise baja el bosque y el río
        // (-12 dB con lowpass) y sube la cueva en 2 s, así que Unity no los corta al cruzar.
        void StartAmbience()
        {
            if(!ambience) {
                ambience=new GameObject("Ambientes");
                ambience.transform.SetParent(transform,false);
                ambience.AddComponent<AkGameObj>();
            }
            var ear=FindFirstObjectByType<AkAudioListener>();
            listener=ear?ear.gameObject:null;
            foreach(var e in new[]{"Play_Amb_Bosque","Play_Amb_Rio","Play_Amb_Cueva"}) Post(e,ambience);
            // El viento del cañón va en su propio emisor: al de arriba se le baja el volumen al entrar al desierto.
            if(!wind) {
                wind=new GameObject("Viento");
                wind.transform.SetParent(transform,false);
                wind.AddComponent<AkGameObj>();
            }
            Post("Play_Amb_Desierto",wind);
        }
        // Al entrar al cañón el bosque se aleja y el viento árido crece (RTPC Exposicion_Viento:
        // en Wwise sube el volumen y abre el lowpass, lejano en la entrada y a pleno adentro).
        void FadeAmbienceTowardDesert()
        {
            if(!ambience || !listener) return;
            float volume=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(desertFadeX.x,desertFadeX.y,transform.position.x));
            SetParameter("Exposicion_Viento",(1-volume)*100);
            if(Mathf.Abs(volume-ambienceVolume)<.005f) return;
            ambienceVolume=volume;
            AkUnitySoundEngine.SetGameObjectOutputBusVolume(ambience,listener,volume);
        }
        void UpdateStamina(bool sprinting, float dt)
        {
            if(paused) return;
            if(sprinting) {
                stamina=Mathf.Max(0,stamina-100/Mathf.Max(1,sprintDuration)*dt);
                recoveryWait=staminaRecoveryDelay;
                if(stamina<=0) Exhausted=true;
            } else {
                float recoveryTime=Mathf.Max(0,dt-recoveryWait);
                recoveryWait=Mathf.Max(0,recoveryWait-dt);
                stamina=Mathf.Min(100,stamina+100/Mathf.Max(1,staminaRecoveryDuration)*recoveryTime);
            }
            if(Exhausted && stamina>=25) Exhausted=false;
            // Stamina controls movement; the existing Wwise RTPC follows exertion smoothly.
            fatigue=Mathf.MoveTowards(fatigue,100-stamina,30*dt);
        }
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
                if(autoMove!=Vector2.zero) input=autoMove;
                input=Vector2.ClampMagnitude(input,1);
                if(m!=null && Cursor.lockState==CursorLockMode.Locked)
                {
                    var delta=m.delta.ReadValue()*0.085f;
                    transform.Rotate(0,delta.x,0); pitch=Mathf.Clamp(pitch-delta.y,-78,78);
                    view.localRotation=Quaternion.Euler(pitch,0,0);
                }
            }
            bool running=(k.leftShiftKey.isPressed||autoRun) && input.sqrMagnitude>0.01f && stamina>0 && !Exhausted && health>=15;
            float speed=health<15?1.5f:running?5.7f:3.1f;
            if(controller.isGrounded && vertical<0) vertical=-2;
            vertical-=20*Time.deltaTime;
            controller.Move(((transform.right*input.x+transform.forward*input.y)*speed+Vector3.up*vertical)*Time.deltaTime);
            IsSprinting=running && new Vector2(controller.velocity.x,controller.velocity.z).sqrMagnitude>.1f;
            UpdateStamina(IsSprinting,Time.deltaTime);
            if(transform.position.y < -10) ResetExplorer();
            // Resolve the ground before starting a step, including on zone boundaries.
            UpdateAudio();
            bool moving=AudioReady && !paused && new Vector2(controller.velocity.x,controller.velocity.z).sqrMagnitude>0.03f && controller.isGrounded && health>0;
            if(moving!=stepsPlaying) { Post(moving?"Play_Footsteps":"Stop_Footsteps"); stepsPlaying=moving; }
            UpdateHud();
        }
        void UpdateAudio()
        {
            var p=transform.position;
            riverDistance=ForestLayout.RiverDistance(p.x,p.z);
            string nextEnclosure=ForestLayout.InCave(p)?"Cueva":"Exterior";
            if(nextEnclosure!=enclosure)
            {
                enclosure=nextEnclosure;
                if(AudioReady) state?.Invoke(null,new object[]{"Recinto",enclosure});
                Post(enclosure=="Cueva"?"Set_Recinto_Cueva":"Set_Recinto_Exterior");

            }
            AmbientZone=enclosure=="Cueva"?"Cueva":DesertLayout.InDesert(p)?"Desierto":"Bosque";
            FadeAmbienceTowardDesert();
            // El pulso de Footsteps_Auto sigue a PlayerSpeed: 0.65 s quieto, 0.5 s caminando, 0.3 s corriendo.
            footSpeed=Mathf.MoveTowards(footSpeed,new Vector2(controller.velocity.x,controller.velocity.z).magnitude,12*Time.deltaTime);
            SetParameter("PlayerSpeed",footSpeed);
            string nextSurface=ResolveSurface();
            if(nextSurface!=surface || !initialized)
            { surface=nextSurface; if(AudioReady) switches?.Invoke(null,new object[]{"Footstep_Type",surface,gameObject}); }
            SetParameter("DistanceToRiver",riverDistance); SetParameter("Health",health); SetParameter("Cansancio_Jugador",fatigue);
        }
        public string ResolveSurface()
        {
            var p=transform.position;
            int count=Physics.RaycastNonAlloc(p+Vector3.up*.35f,Vector3.down,groundHits,1.4f,~0,QueryTriggerInteraction.Ignore);
            float nearest=float.MaxValue; RaycastHit ground=default; bool found=false;
            for(int i=0;i<count;i++) {
                var h=groundHits[i];
                if(h.collider.transform.IsChildOf(transform)||h.normal.y<.45f||h.distance>=nearest)continue;
                nearest=h.distance;ground=h;found=true;
            }
            // The rendered water plane is at 0.625 m. Raised stone stays dry.
            float floor=found?ground.point.y:p.y;
            if(enclosure=="Cueva"&&floor<1.55f&&Mathf.Pow((p.x-21)/1.5f,2)+Mathf.Pow((p.z-36)/2f,2)<1)return "Water";
            if(ForestLayout.RiverDistance(p.x,p.z)<=.001f && floor<.65f && p.y<.85f)return "Water";
            if(found)for(var t=ground.collider.transform;t!=null;t=t.parent) {
                if(t.name=="SenderoPiedra"||t.name=="Piso de cueva"||t.name=="ArcoRuina"||t.name=="ColumnaRota"||t.name=="RocaMusgo"||t.name.StartsWith("Vado"))return "Gravel";
                // Cañón (de la rama audio/arena): arena suelta suena a Sand; lajas, rocas y ruinas, a Gravel.
                if(t.name=="Arena del cañón"||t.name=="DunaDesierto")return "Sand";
                if(t.name=="LajaDesierto"||t.name=="RocasDesierto"||t.name=="MesaArenisca"||t.name=="ArcoDesierto"||t.name=="MuroDesierto"||t.name=="PortalDesierto")return "Gravel";
                if(t.name=="Terreno"&&p.x < -34)return "Sand";
                if(t.name=="SueloBosque"||t.name=="Terreno")return "Grass";
            }
            // Lo que no se reconoce toma el suelo de la zona: arena en el cañón, pasto en el bosque.
            return p.x < -34 ? "Sand" : "Grass";
        }
        void UpdateHud()
        {
            if(locationText) locationText.text=DesertLayout.InDesert(transform.position)?"04 / CAÑÓN DEL OCASO":enclosure=="Cueva"?"03 / CUEVA DEL ECO":riverDistance<8?"02 / VADO DEL RÍO":"01 / BOSQUE DE COIHUES";
            if(statsText) statsText.text=$"VIDA {health:0}    •    STAMINA {stamina:0}%\n"+(Exhausted?"RECUPERANDO ALIENTO":DesertLayout.InDesert(transform.position)?"CAÑÓN DEL OCASO":$"{surface.ToUpperInvariant()}    /    RÍO {riverDistance:0.0} m");
            if(healthFill) healthFill.fillAmount=health/100;
            if(staminaFill) {
                staminaFill.fillAmount=stamina/100;
                staminaFill.color=Exhausted?new Color(.8f,.35f,.2f):Color.Lerp(new Color(.85f,.58f,.25f),new Color(.55f,.8f,.77f),stamina/100);
            }
            if(audioText) audioText.text=(AudioReady?"WWISE  /  CONECTADO":"WWISE  /  INTEGRACIÓN PENDIENTE")+(music?(music.Enabled?"    •    MÚSICA ON":"    •    MÚSICA OFF"):"");
            if(hintText) hintText.text=paused?"PAUSA · ESC para continuar":health<15?"Herido · H para recuperar vida":"WASD caminar   SHIFT correr   H herida   F linterna   M música   R volver   ESC cursor";
        }
        void OnApplicationQuit() { quitting=true; }
        void OnDisable()
        {
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            if(quitting || !AudioReady || !AkUnitySoundEngine.IsInitialized())return;
            foreach(var e in new[]{"Stop_Amb_Bosque","Stop_Amb_Rio","Stop_Amb_Cueva"}) Post(e,ambience);
            Post("Stop_Amb_Desierto",wind);
            foreach(var e in new[]{"Stop_Footsteps","Stop_HurtMoan","Stop_Jugador_Cansancio"}) Post(e);
            AudioReady=false; initialized=false; stepsPlaying=false;
        }
    }
    public static class ForestLayout
    {
        public static float CaveWidth(float z)=>Mathf.Lerp(3.2f,7f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(22,31,z)));
        public static bool InCave(Vector3 p)=>p.z>18f&&p.z<43.5f&&Mathf.Abs(p.x-17)<CaveWidth(p.z)&&p.y<9.5f;
        // Shortest planar distance to the finite river ribbon, matching its rendered width.
        public static float RiverDistance(float x,float z) {
            var p=new Vector2(x,z);float best=float.MaxValue;
            for(int i=-45;i<45;i++) {
                var a=new Vector2(RiverX(i),i);var b=new Vector2(RiverX(i+1),i+1);
                var ab=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);
                var q=a+t*ab;float width=1.85f+.125f*Mathf.Sin(q.y*.26f);
                best=Mathf.Min(best,Vector2.Distance(p,q)-width);
            }
            return Mathf.Clamp(best,0,100);
        }
        public static float RiverX(float z)=>DesignRiverX(z*2)*.5f;
        public static float PathDistance(float x,float z)=>DesignPathDistance(x*2,z*2)*.5f;
        public static float Height(float x,float z)=>DesignHeight(x*2,z*2)*.5f;
        public static float DesignRiverX(float z)=>8+7*Mathf.Sin(z*0.036f);
        public static readonly Vector2[] Path={new(-26,-43),new(-21,-28),new(-15,-12),new(-4,2),new(12,15),new(24,23),new(31,34),new(34,46),new(34,68)};
        public static float DesignPathDistance(float x,float z)
        {
            var p=new Vector2(x,z);float d=1000;
            for(int i=1;i<Path.Length;i++){var a=Path[i-1];var b=Path[i];var ab=b-a;var q=a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);d=Mathf.Min(d,Vector2.Distance(p,q));}return d;
        }
        public static float DesignHeight(float x,float z)
        {
            float noise=Mathf.PerlinNoise(x*.025f+30,z*.025f+70)*1.5f+Mathf.PerlinNoise(x*.09f+2,z*.09f+5)*.4f;
            float edge=Mathf.Max(Mathf.Abs(x)-55,Mathf.Abs(z)-67);
            float h=1.8f+noise+Mathf.Pow(Mathf.Max(0,edge)*.13f,2);
            float r=Mathf.Abs(x-DesignRiverX(z));h=Mathf.Lerp(.65f,h,Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,7,r)));
            if(z>39&&z<74&&Mathf.Abs(x-34)<7) h=Mathf.Lerp(h,2.8f,Mathf.Clamp01((7-Mathf.Abs(x-34))/2));
            return h;
        }
    }
}
