using System.Collections.Generic;
using UnityEngine;

namespace TP1
{
    // Un bardo sentado que toca la lira. El modelo trae solo una caminata (y sin huesos de dedos),
    // así que la pose se arma por código sobre el esqueleto:
    //  - cadera en el asiento y torso inclinado hacia el instrumento, con respiración y vaivén;
    //  - pies apoyados sobre el terreno real (raycast) con IK de dos huesos;
    //  - la lira descansa en el regazo; su marco (alto, ancho y plano de cuerdas) sale de su malla;
    //  - las dos manos trabajan del lado del bardo, como en un arpa: la izquierda sostiene el poste
    //    y de a ratos apaga cuerdas, la derecha recorre las cuerdas pulsando.
    // También es el emisor 3D de su lira en Wwise.
    [ExecuteAlways]
    public class BardoTocando : MonoBehaviour
    {
        static readonly List<BardoTocando> all = new List<BardoTocando>();

        [Header("Escena")]
        public Transform lyre;
        [Tooltip("Altura de la cadera sobre el pie del bardo, en metros.")]
        public float seatHeight = .55f;
        [Header("Pose (en el espacio del bardo, mirando a +Z)")]
        public Vector2 leftFootXZ = new Vector2(-.2f, .42f);
        public Vector2 rightFootXZ = new Vector2(.22f, .38f);
        [Tooltip("Altura del hueso del tobillo sobre el suelo al estar sentado (la suela queda a ras).")]
        public float ankleHeight = .17f;
        public float leanForward = 12;
        [Header("Toque")]
        [Tooltip("Pulsos por segundo de la mano derecha.")]
        public float pluckRate = 2.1f;
        [Header("Wwise")]
        public string playEvent = "Play_Lira_Bosque";
        public string stopEvent = "Stop_Lira_Bosque";

        Transform hips, spine, spine01, spine02, neck, head;
        Transform lUp, lLow, lFoot, lToe, rUp, rLow, rFoot, rToe;
        Transform lArm, lFore, lHand, rArm, rFore, rHand;
        readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>();
        [SerializeField, HideInInspector] Quaternion[] restRotations;
        [SerializeField, HideInInspector] Vector3 restHips;
        [SerializeField, HideInInspector] Vector3 lyreRestPosition;
        [SerializeField, HideInInspector] Quaternion lyreRestRotation;
        ForestExplorer explorer;
        MeshFilter lyreMesh;
        bool playing;
        float seed;

        public static float NearestDistance(Vector3 point)
        {
            float best = float.MaxValue;
            foreach (var b in all) best = Mathf.Min(best, Vector3.Distance(point, b.transform.position));
            return best;
        }

        // La llama el armado de la escena después de ubicar la lira en el regazo.
        public void RememberLyreRest()
        {
            lyreRestPosition = lyre.localPosition;
            lyreRestRotation = lyre.localRotation;
        }

        void OnEnable()
        {
            all.Add(this);
            seed = Mathf.Abs(GetInstanceID() % 100) * .37f;
            Cache();
        }

        void OnDisable()
        {
            all.Remove(this);
            Restore();
            if (playing && Application.isPlaying && AkUnitySoundEngine.IsInitialized())
                AkUnitySoundEngine.PostEvent(stopEvent, gameObject);
            playing = false;
        }

        void Cache()
        {
            rest.Clear();
            var bones = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            Transform B(string n) => bones.TryGetValue(n, out var t) ? t : null;
            hips = B("Hips"); spine = B("Spine"); spine01 = B("Spine01"); spine02 = B("Spine02"); neck = B("neck"); head = B("Head");
            lUp = B("LeftUpLeg"); lLow = B("LeftLeg"); lFoot = B("LeftFoot"); lToe = B("LeftToeBase");
            rUp = B("RightUpLeg"); rLow = B("RightLeg"); rFoot = B("RightFoot"); rToe = B("RightToeBase");
            lArm = B("LeftArm"); lFore = B("LeftForeArm"); lHand = B("LeftHand");
            rArm = B("RightArm"); rFore = B("RightForeArm"); rHand = B("RightHand");
            var posed = new[] { hips, spine, spine01, spine02, neck, head, lUp, lLow, lFoot, rUp, rLow, rFoot, lArm, lFore, lHand, rArm, rFore, rHand };
#if UNITY_EDITOR
            // La pose de reposo sale del FBX, no de la escena: así guardar la escena ya posada no la acumula.
            if (restRotations == null || restRotations.Length != posed.Length)
            {
                restRotations = new Quaternion[posed.Length];
                for (int i = 0; i < posed.Length; i++)
                {
                    var src = posed[i] ? UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(posed[i]) : null;
                    restRotations[i] = src ? src.localRotation : posed[i] ? posed[i].localRotation : Quaternion.identity;
                }
                var hipSrc = hips ? UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(hips) : null;
                restHips = hipSrc ? hipSrc.localPosition : hips ? hips.localPosition : Vector3.zero;
            }
#endif
            for (int i = 0; i < posed.Length; i++)
                if (posed[i] && restRotations != null && i < restRotations.Length) rest[posed[i]] = restRotations[i];
            if (lyre) lyreMesh = lyre.GetComponentInChildren<MeshFilter>();
        }

        void Restore()
        {
            foreach (var kv in rest) if (kv.Key) kv.Key.localRotation = kv.Value;
            if (hips) hips.localPosition = restHips;
            if (lyre && lyreRestRotation != default) { lyre.localPosition = lyreRestPosition; lyre.localRotation = lyreRestRotation; }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (!explorer) explorer = FindFirstObjectByType<ForestExplorer>();
            if (!playing && explorer && explorer.AudioReady)
            {
                if (!GetComponent<AkGameObj>()) gameObject.AddComponent<AkGameObj>();
                AkUnitySoundEngine.PostEvent(playEvent, gameObject);
                playing = true;
            }
        }

        struct Frame { public Vector3 center, up, right, toBard; public float height, width; }

        // Marco de la lira tomado de su malla: el eje más largo es el alto, el más corto la
        // normal de las cuerdas. Orientado según el bardo: right hacia su derecha, toBard hacia él.
        Frame LyreFrame()
        {
            var b = lyreMesh.sharedMesh.bounds;
            var t = lyreMesh.transform;
            Vector3[] axes = { t.TransformVector(Vector3.right * b.size.x), t.TransformVector(Vector3.up * b.size.y), t.TransformVector(Vector3.forward * b.size.z) };
            System.Array.Sort(axes, (p, q) => p.sqrMagnitude.CompareTo(q.sqrMagnitude));
            var root = transform.parent ? transform.parent : transform;
            var f = new Frame { center = t.TransformPoint(b.center), height = axes[2].magnitude, width = axes[1].magnitude };
            f.up = axes[2].normalized; if (Vector3.Dot(f.up, Vector3.up) < 0) f.up = -f.up;
            f.right = axes[1].normalized; if (Vector3.Dot(f.right, root.right) < 0) f.right = -f.right;
            f.toBard = axes[0].normalized; if (Vector3.Dot(f.toBard, -root.forward) < 0) f.toBard = -f.toBard;
            return f;
        }

        void LateUpdate()
        {
            if (lyre && !lyreMesh) lyreMesh = lyre.GetComponentInChildren<MeshFilter>();
            if (!hips || !lyre || !lyreMesh) return;
            Restore();
            float t = Application.isPlaying ? Time.time + seed : seed;
            var root = transform;
            Vector3 W(Vector3 local) => root.TransformPoint(local);

            // Cadera en el asiento, con una respiración apenas visible
            float breath = Mathf.Sin(t * 1.6f) * .006f;
            hips.position = W(new Vector3(0, seatHeight + breath, 0));

            // Torso inclinado hacia la lira, con un vaivén lento; la lira acompaña el vaivén
            float sway = Mathf.Sin(t * .55f) * 2.2f;
            var bend = Quaternion.AngleAxis(leanForward / 3f, root.right) * Quaternion.AngleAxis(sway / 3f, root.forward);
            foreach (var s in new[] { spine02, spine01, spine }) if (s) s.rotation = bend * s.rotation;
            lyre.rotation = Quaternion.AngleAxis(sway * .5f, root.forward) * lyre.rotation;

            // Piernas: pies apoyados sobre el terreno, rodillas adelante
            Leg(lUp, lLow, lFoot, lToe, leftFootXZ, -.25f);
            Leg(rUp, rLow, rFoot, rToe, rightFootXZ, .25f);

            var f = LyreFrame();
            // Mano izquierda: sostiene el poste del lado del bardo y cada tanto se acerca a apagar cuerdas
            float damp = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Sin(t * .35f) * 3 - 2));
            var leftGrip = f.center - f.right * (f.width * .42f) + f.up * (f.height * (.12f + .03f * Mathf.Sin(t * .8f)));
            var leftDamp = f.center - f.right * (f.width * .12f) + f.up * (f.height * .05f);
            var leftContact = Vector3.Lerp(leftGrip, leftDamp, damp);
            var leftWrist = leftContact + f.toBard * .09f - f.right * .02f;
            Arm(lArm, lFore, lHand, leftWrist, leftContact, W(new Vector3(-.6f, .35f, .05f)));

            // Mano derecha: recorre las cuerdas de un lado al otro y pulsa (un tirón hacia el bardo)
            float sweep = Mathf.Sin(t * .9f) * .6f + Mathf.Sin(t * 2.3f) * .25f;
            float phase = t * pluckRate % 1f;
            float pluck = phase < .18f ? Mathf.Sin(phase / .18f * Mathf.PI) : 0;
            var rightContact = f.center + f.right * (f.width * .2f * sweep) - f.up * (f.height * (.08f - .04f * Mathf.Sin(t * 1.3f)));
            var rightWrist = rightContact + f.toBard * (.1f + .03f * pluck) + f.right * .03f - f.up * .02f;
            Arm(rArm, rFore, rHand, rightWrist, rightContact, W(new Vector3(.6f, .5f, -.15f)));

            // Cabeza hacia las cuerdas
            if (head)
            {
                var look = (f.center - head.position).normalized;
                head.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(root.forward, look), .35f) * head.rotation;
            }
        }

        void Leg(Transform up, Transform low, Transform foot, Transform toe, Vector2 xz, float side)
        {
            if (!foot) return;
            var root = transform;
            var p = root.TransformPoint(new Vector3(xz.x, 0, xz.y));
            // El suelo bajo el pie, sin contar al propio bardo ni su roca
            float ground = float.MinValue;
            var self = root.parent ? root.parent : root;
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(self)) ground = Mathf.Max(ground, h.point.y);
            if (ground == float.MinValue) ground = root.position.y;
            TwoBone(up, low, foot, new Vector3(p.x, ground + ankleHeight, p.z), root.TransformPoint(new Vector3(side, .6f, 1.2f)));
            // Pie plano: la punta mira adelante y apenas hacia abajo
            if (toe)
            {
                var want = (root.forward * .9f + Vector3.down * .45f).normalized;
                foot.rotation = Quaternion.FromToRotation(toe.position - foot.position, want) * foot.rotation;
            }
        }

        // Brazo con IK hasta la muñeca y la mano orientada hacia el punto que toca.
        static void Arm(Transform upper, Transform lower, Transform hand, Vector3 wrist, Vector3 contact, Vector3 hint)
        {
            TwoBone(upper, lower, hand, wrist, hint);
            if (!hand || !lower) return;
            var along = hand.position - lower.position;
            hand.rotation = Quaternion.FromToRotation(along, contact - hand.position) * hand.rotation;
        }

        // IK analítica de dos huesos: apunta el hueso superior al codo/rodilla calculado y el inferior al objetivo.
        static void TwoBone(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 hint)
        {
            if (!upper || !lower || !end) return;
            Vector3 a = upper.position, b = lower.position, c = end.position;
            float ab = Vector3.Distance(a, b), bc = Vector3.Distance(b, c);
            var toTarget = target - a;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(ab - bc) + 1e-3f, ab + bc - 1e-3f);
            var dir = toTarget.normalized;
            var pole = Vector3.ProjectOnPlane(hint - a, dir).normalized;
            if (pole.sqrMagnitude < 1e-6f) pole = Vector3.Cross(dir, Vector3.right).normalized;
            float cosA = (ab * ab + dist * dist - bc * bc) / (2 * ab * dist);
            float angle = Mathf.Acos(Mathf.Clamp(cosA, -1, 1));
            var elbow = a + (dir * Mathf.Cos(angle) + pole * Mathf.Sin(angle)) * ab;
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            var bNow = lower.position;
            lower.rotation = Quaternion.FromToRotation(end.position - bNow, (a + dir * dist) - bNow) * lower.rotation;
        }
    }
}
