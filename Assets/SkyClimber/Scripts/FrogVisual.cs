using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyClimber
{
    public class FrogVisual : MonoBehaviour
    {
        public float[] idleDurations = { 0.30f, 0.12f, 0.175f, 0.12f, 0.30f };
        public float[] jumpDurations = { 0.075f, 0.075f, 0.075f, 0.075f, 0.075f, 0.075f, 0.095f, 0.10f, 0.115f, 0.12f, 0.10f };
        public float[] tongueDurations = { 0.10f, 0.08f, 0.09f, 0.11f, 0.20f, 0.11f, 0.09f, 0.08f, 0.10f };
        [Tooltip("Brzina jezika ka muvi (jedinica u sekundi).")]
        public float tongueOutSpeed = 32f;
        [Tooltip("Brzina kojom jezik vraća muvu u usta.")]
        public float tongueBackSpeed = 24f;
        [Tooltip("Koliko puta brže od crteža se otvaraju i zatvaraju usta (1 = kao u Aseprite-u).")]
        public float mouthSpeedUp = 2f;
        public int sortingOrder = 10;
        [Tooltip("Dok se žaba penje brže od ovoga, prikazuje se ispružena sličica. Veći broj = kraće ispružena.")]
        public float stretchSpeed = 5f;

        const int LaunchFrame = 6, RiseFrame = 7, FallFrame = 8, LandFrame = 9, RecoverFrame = 10;

        enum State { Idle, Air, Land }

        Sprite[] idle, jump, tongue;
        Sprite tongueBodySprite, tongueTipSprite;
        SpriteRenderer sr;
        PlayerController player;
        Rigidbody2D rb;

        State state = State.Idle;
        int frame;
        float timer;
        float airTime;

        enum TonguePhase { None, Open, Out, Back, Close }
        const int MouthOpenFrame = 3, CloseFirstFrame = 5;     
        const float Px = 1f / FrogPixels;                     
        const int FrogPixels = 24;
        static readonly Vector2 MouthPx = new Vector2(5f, 7.5f);

        TonguePhase tonguePhase = TonguePhase.None;
        int tongueFrame;
        float tongueTimer, tongueLength;
        Vector2 tongueDir = Vector2.right;
        bool grabbed;
        Transform tongueTarget, tongueRoot, tongueBody, tongueTip;
        System.Action onGrab;
        System.Action<Vector3> onEaten;

        public bool IsEating => tonguePhase == TonguePhase.Open || tonguePhase == TonguePhase.Out || tonguePhase == TonguePhase.Back;
        public bool CanUseTongue => enabled && tongue != null && tongue[tongue.Length - 1] != null && tongueBodySprite != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AttachToPlayer()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p != null && p.GetComponent<FrogVisual>() == null)
                p.gameObject.AddComponent<FrogVisual>();
        }

        static Sprite[] LoadFrames(string folder, string prefix, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++)
                arr[i] = Resources.Load<Sprite>($"{folder}/{prefix}{i}");
            return arr;
        }

        void Start()
        {
            player = GetComponent<PlayerController>();
            rb = GetComponent<Rigidbody2D>();
            if (!BuildVisual()) enabled = false;
        }

        public bool BuildVisual()
        {
            idle = LoadFrames("FrogIdle", "frog_idle_", idleDurations.Length);
            jump = LoadFrames("FrogJump", "frog_jump_", jumpDurations.Length);
            tongue = LoadFrames("FrogTongue", "frog_tongue_", tongueDurations.Length);
            tongueBodySprite = Resources.Load<Sprite>("FrogTongue/tongue_body");
            tongueTipSprite = Resources.Load<Sprite>("FrogTongue/tongue_tip");
            if (idle[0] == null)
            {
                Debug.LogWarning("FrogVisual: nisu pronađene slike u Resources/FrogIdle, ostaje stari izgled igrača.");
                return false;
            }

            var frogT = transform.Find("Frog");

            Material mat = null;
            foreach (var old in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (frogT != null && old.transform == frogT) continue;
                if (mat == null) mat = old.sharedMaterial;
                old.enabled = false;
            }

            if (frogT == null)
            {
                frogT = new GameObject("Frog").transform;
                frogT.SetParent(transform, false);
            }
            var col = GetComponent<BoxCollider2D>();
            float bottom = col != null ? col.offset.y - col.size.y / 2f : -0.45f;
            frogT.localPosition = new Vector3(0f, bottom, 0f); 

            sr = frogT.GetComponent<SpriteRenderer>();
            if (sr == null) sr = frogT.gameObject.AddComponent<SpriteRenderer>();
            if (mat != null && sr.sharedMaterial != mat) sr.sharedMaterial = mat;
            sr.sortingOrder = sortingOrder;
            sr.enabled = true;
            Show(idle[0]);
            return true;
        }

        void Update()
        {
            bool grounded = player == null || player.IsGrounded;
            float vy = rb != null ? rb.linearVelocity.y : 0f;

            if (!grounded) airTime += Time.deltaTime;
            else if (state != State.Air) airTime = 0f;

            if (tonguePhase != TonguePhase.None && UpdateTongue(grounded)) return;

            switch (state)
            {
                case State.Idle:
                    if (!grounded && (vy > 1f || airTime > 0.1f))
                    {
                        if (vy > 1f) SpawnDust(); 
                        state = State.Air;
                        timer = 0f;
                        UpdateAir(vy);
                    }
                    else
                    {
                        PlayIdle();
                    }
                    break;

                case State.Air:
                    if (grounded)
                    {
                        SpawnDust(); 
                        state = State.Land;
                        frame = LandFrame;
                        timer = 0f;
                        airTime = 0f;
                        Show(jump[LandFrame]);
                    }
                    else
                    {
                        timer += Time.deltaTime;
                        UpdateAir(vy);
                    }
                    break;

                case State.Land:
                    if (!grounded && vy > 1f) 
                    {
                        SpawnDust();
                        state = State.Air;
                        timer = 0f;
                        UpdateAir(vy);
                        break;
                    }
                    timer += Time.deltaTime;
                    if (timer >= jumpDurations[frame])
                    {
                        timer = 0f;
                        if (frame == LandFrame) { frame = RecoverFrame; Show(jump[RecoverFrame]); }
                        else { state = State.Idle; frame = 0; Show(idle[0]); }
                    }
                    break;
            }

            UpdateFacing();
        }

        public void PlayTongue(Transform target, System.Action grab, System.Action<Vector3> eaten)
        {
            if (!CanUseTongue || target == null) return;
            tongueTarget = target;
            onGrab = grab;
            onEaten = eaten;
            grabbed = false;
            tongueLength = 0f;
            tonguePhase = TonguePhase.Open;
            tongueFrame = 0;
            tongueTimer = 0f;
            BuildTongue();
            FaceTarget();
            Show(tongue[0]);
        }

        bool UpdateTongue(bool grounded)
        {
            float dt = Time.deltaTime;
            switch (tonguePhase)
            {
                case TonguePhase.Open: 
                    FaceTarget();
                    if (StepFrames(dt, MouthOpenFrame + 1))
                    {
                        tonguePhase = TonguePhase.Out;
                        tongueLength = 0f;
                    }
                    Show(tongue[Mathf.Min(tongueFrame, MouthOpenFrame)]);
                    break;

                case TonguePhase.Out:
                {
                    Show(tongue[MouthOpenFrame]);
                    if (tongueTarget == null) { tonguePhase = TonguePhase.Back; break; }
                    FaceTarget();
                    Vector3 mouth = MouthPosition();
                    Vector2 to = tongueTarget.position - mouth;
                    float dist = to.magnitude;
                    if (dist > 0.001f) tongueDir = to / dist;
                    tongueLength = Mathf.Min(tongueLength + tongueOutSpeed * dt, dist);
                    if (tongueLength >= dist - 0.02f)
                    {
                        grabbed = true;
                        onGrab?.Invoke();
                        tonguePhase = TonguePhase.Back;
                    }
                    DrawTongue(mouth);
                    break;
                }

                case TonguePhase.Back: 
                {
                    Show(tongue[MouthOpenFrame]);
                    Vector3 mouth = MouthPosition();
                    tongueLength = Mathf.Max(0f, tongueLength - tongueBackSpeed * dt);
                    if (grabbed && tongueTarget != null)
                    {
                        Vector3 tip = mouth + (Vector3)(tongueDir * tongueLength);
                        tongueTarget.position = new Vector3(tip.x, tip.y, tongueTarget.position.z);
                    }
                    DrawTongue(mouth);
                    if (tongueLength <= 0f)
                    {
                        if (grabbed) onEaten?.Invoke(mouth);
                        tongueTarget = null;
                        tonguePhase = TonguePhase.Close;
                        tongueFrame = CloseFirstFrame;
                        tongueTimer = 0f;
                    }
                    break;
                }

                case TonguePhase.Close: 
                    if (StepFrames(dt, tongue.Length))
                    {
                        tonguePhase = TonguePhase.None;
                        state = grounded ? State.Idle : State.Air;
                        frame = 0;
                        timer = 0f;
                        return false;
                    }
                    Show(tongue[tongueFrame]);
                    break;
            }
            return true;
        }

        bool StepFrames(float dt, int end)
        {
            tongueTimer += dt;
            float speed = Mathf.Max(0.1f, mouthSpeedUp);
            while (tongueFrame < end && tongueTimer >= tongueDurations[tongueFrame] / speed)
            {
                tongueTimer -= tongueDurations[tongueFrame] / speed;
                tongueFrame++;
            }
            return tongueFrame >= end;
        }

        void FaceTarget()
        {
            if (tongueTarget != null) sr.flipX = tongueTarget.position.x < sr.transform.position.x;
        }

        // Usta su 5 px ispred i 7.5 px iznad nogu žabe (vidi crtež frog_tongue_4)
        Vector3 MouthPosition()
        {
            Vector3 p = sr.transform.position;
            return p + new Vector3((sr.flipX ? -MouthPx.x : MouthPx.x) * Px, MouthPx.y * Px, 0f);
        }

        // Pravi jezik od dva dela: ružičasto telo (1 px) i tamniji vrh (2 px)
        void BuildTongue()
        {
            if (tongueRoot != null) return;
            tongueRoot = new GameObject("Tongue").transform;
            tongueRoot.SetParent(transform, false);
            tongueBody = NewTonguePart("Body", tongueBodySprite);
            tongueTip = NewTonguePart("Tip", tongueTipSprite != null ? tongueTipSprite : tongueBodySprite);
            tongueRoot.gameObject.SetActive(false);
        }

        Transform NewTonguePart(string name, Sprite sprite)
        {
            var part = new GameObject(name);
            part.transform.SetParent(tongueRoot, false);
            var r = part.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = sr.sharedMaterial;
            r.sortingOrder = sortingOrder + 1; 
            return part.transform;
        }

        void DrawTongue(Vector3 mouth)
        {
            bool visible = tongueLength > 0.01f;
            tongueRoot.gameObject.SetActive(visible);
            if (!visible) return;
            tongueRoot.position = mouth;
            tongueRoot.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tongueDir.y, tongueDir.x) * Mathf.Rad2Deg);
            float tipLen = Mathf.Min(tongueLength, 2f * Px);
            float bodyLen = tongueLength - tipLen;
            tongueBody.localScale = new Vector3(bodyLen / Px, 1f, 1f);         
            tongueTip.localPosition = new Vector3(bodyLen, 0f, 0f);
            tongueTip.localScale = new Vector3(tipLen / (2f * Px), 1f, 1f);
        }

        void OnDisable()
        {
            if (tonguePhase == TonguePhase.None) return;
            if (tongueTarget != null) Destroy(tongueTarget.gameObject);
            tongueTarget = null;
            tonguePhase = TonguePhase.None;
            if (tongueRoot != null) tongueRoot.gameObject.SetActive(false);
        }

        void SpawnDust()
        {
            DustPuff.Spawn(sr.transform.position + Vector3.down * Px, sr.sharedMaterial, sortingOrder - 1);
        }

        void UpdateFacing()
        {
            var kb = Keyboard.current;
            if (kb != null && player != null && player.ControlsEnabled && !GameMenu.IsOpen)
            {
                if (kb.aKey.isPressed && !kb.dKey.isPressed) sr.flipX = true;
                else if (kb.dKey.isPressed && !kb.aKey.isPressed) sr.flipX = false;
            }
        }

        void UpdateAir(float vy)
        {
            int f;
            if (vy > stretchSpeed || (vy > 0f && timer < jumpDurations[LaunchFrame])) f = LaunchFrame; 
            else if (vy > 0f) f = RiseFrame;                                            
            else f = FallFrame;                            
            Show(jump[f]);
        }

        void PlayIdle()
        {
            timer += Time.deltaTime;
            if (frame >= idle.Length) frame = 0;
            if (timer >= idleDurations[frame])
            {
                timer -= idleDurations[frame];
                frame = (frame + 1) % idle.Length;
            }
            Show(idle[frame]);
        }

        void Show(Sprite s)
        {
            if (s != null) sr.sprite = s;
        }
    }
}
