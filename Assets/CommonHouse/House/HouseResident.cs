using System.Collections.Generic;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>
    /// One person in the house: goes to the spot the story gives them, sits or stands there, turns to
    /// whoever is talking to them, and moves while they speak. It never changes story state.
    /// </summary>
    [RequireComponent(typeof(Animator), typeof(CapsuleCollider))]
    public sealed class HouseResident : MonoBehaviour
    {
        public enum Stance { Away, Standing, Walking, SittingDown, Seated, StandingUp }

        private const float WalkSpeed = 1.25f;
        private const float DefaultClipSeconds = 1.4f;
        // Named for what they show. The clip called "talking" is someone talking in a chair.
        private static readonly string[] Small = { "acknowledging", "thoughtful-head-nod", "agreeing" };
        private static readonly string[] Large = { "standing-arguing", "acknowledging", "agreeing" };

        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string standingIdle;

        private readonly Dictionary<string, float> lengths = new Dictionary<string, float>();
        private Animator animator;
        private CapsuleCollider body;
        private Renderer[] renderers;
        private Transform head;
        private Transform listener;
        private Collider player;
        private Vector3[] route;
        private int corner;
        private float elapsed, blocked, headYaw, headPitch;
        private Vector3 sitFrom;
        private HouseSpot goal;
        private string playing;
        private string speech;
        private bool engaged, leaving;

        public string Id => id;
        public string DisplayName => displayName;
        public Stance State { get; private set; }
        /// <summary>The spot this person is at or on the way to; null when they are not in the house.</summary>
        public HouseSpot Spot { get; private set; }
        public bool Present => State != Stance.Away;
        /// <summary>On the way out of this place.</summary>
        public bool Leaving => leaving;
        public bool Settled => State == Stance.Standing || State == Stance.Seated;
        public Vector3 Face => head != null ? head.position : transform.position + Vector3.up * (State == Stance.Seated ? 1.2f : 1.6f);

        public void Configure(string residentId, string shownName, string idle)
        {
            id = residentId;
            displayName = shownName;
            standingIdle = idle;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            body = GetComponent<CapsuleCollider>();
            renderers = GetComponentsInChildren<Renderer>();
            animator.applyRootMotion = false;
            // Heads are turned after the pose is applied, so the pose has to be fresh every frame.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (animator.isHuman) head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (animator.runtimeAnimatorController != null)
                foreach (var clip in animator.runtimeAnimatorController.animationClips) lengths[clip.name] = clip.length;
            Show(false);
            State = Stance.Away;
        }

        public void SetPlayer(Transform view, Collider walker)
        {
            listener = view;
            player = walker;
        }

        /// <summary>Puts this person at a spot at once. Use it only where the player cannot see it happen.</summary>
        public void PlaceAt(HouseSpot spot)
        {
            Spot = spot;
            goal = null;
            route = null;
            leaving = false;
            if (spot == null) { State = Stance.Away; Show(false); return; }
            transform.SetPositionAndRotation(spot.transform.position, spot.transform.rotation);
            Show(true);
            Enter(spot.Seated ? Stance.Seated : Stance.Standing, 0f);
        }

        /// <summary>Walks to a spot, or appears there when no route exists.</summary>
        public void WalkTo(HouseSpot spot)
        {
            if (spot == Spot) return;
            if (spot == null || !Present) { PlaceAt(spot); return; }
            leaving = false;
            Spot = spot;
            goal = spot;
            if (State == Stance.Seated || State == Stance.SittingDown) { Enter(Stance.StandingUp); return; }
            if (State != Stance.StandingUp) SetOut();
        }

        /// <summary>Appears somewhere out of sight and walks in.</summary>
        public void ArriveFrom(Vector3 point, HouseSpot spot)
        {
            transform.position = point;
            Show(true);
            State = Stance.Standing;
            Spot = null;
            WalkTo(spot);
        }

        /// <summary>Walks to a way out and is gone from this place.</summary>
        public void LeaveBy(Vector3 point)
        {
            route = State == Stance.Standing || State == Stance.Walking ? HouseRoutes.Route(transform.position, point) : null;
            if (route == null || route.Length < 2) { PlaceAt(null); return; }
            Spot = null;
            goal = null;
            leaving = true;
            corner = 1;
            blocked = 0f;
            Enter(Stance.Walking);
        }

        /// <summary>Whether this person is taking part in the scene the player is in.</summary>
        public void Engage(bool value)
        {
            engaged = value;
            if (!value) speech = null;
        }

        /// <summary>Starts the movement of someone saying this line, or ends it with null.</summary>
        public void Speak(string line) => speech = line == null ? null : line.Length < 26 ? Small[line.Length % Small.Length] : Large[line.Length % Large.Length];

        private void SetOut()
        {
            route = HouseRoutes.Route(transform.position, goal.Approach);
            corner = 1;
            blocked = 0f;
            if (route == null || route.Length < 2)
            {
                if (Vector3.Distance(transform.position, goal.Approach) < 1f) Arrive();
                else PlaceAt(goal);
                return;
            }
            Enter(Stance.Walking);
        }

        private void Arrive()
        {
            route = null;
            if (leaving) { PlaceAt(null); return; }
            var spot = goal;
            goal = null;
            if (spot.Seated)
            {
                sitFrom = transform.position;
                Enter(Stance.SittingDown);
            }
            else Enter(Stance.Standing);
        }

        public void Tick(float seconds)
        {
            if (!Present) return;
            elapsed += seconds;
            switch (State)
            {
                case Stance.Walking:
                    // Someone who is being spoken to on the way stops until the conversation ends.
                    if (!engaged) Walk(seconds);
                    break;
                case Stance.SittingDown:
                    var share = Mathf.Clamp01(elapsed / Length("stand-to-sit"));
                    transform.position = Vector3.Lerp(sitFrom, Spot.transform.position, Mathf.Clamp01(share * 2f));
                    Turn(Spot.transform.rotation, 360f * seconds);
                    if (share >= 1f) { transform.rotation = Spot.transform.rotation; Enter(Stance.Seated); }
                    break;
                case Stance.StandingUp:
                    if (elapsed >= Length("sit-to-stand")) { transform.position += transform.forward * 0.3f; SetOut(); }
                    break;
                case Stance.Standing:
                    if (engaged) FaceListener(seconds);
                    else if (Spot != null) Turn(Spot.transform.rotation, 120f * seconds);
                    break;
            }
            if (State == Stance.Walking && engaged) FaceListener(seconds);
            Play(Clip());
            // A walking person never blocks the player, who can still stop them to talk.
            if (player != null) Physics.IgnoreCollision(body, player, State == Stance.Walking && !engaged);
            body.center = Vector3.up * (State == Stance.Seated ? 0.65f : 0.9f);
            body.height = State == Stance.Seated ? 1.3f : 1.8f;
        }

        private void Walk(float seconds)
        {
            var target = route[corner];
            target.y = 0f;
            var direction = target - transform.position;
            direction.y = 0f;
            if (listener != null && blocked < 1.5f)
            {
                var gap = listener.position - transform.position;
                gap.y = 0f;
                if (gap.magnitude < 0.8f && Vector3.Dot(gap.normalized, direction.normalized) > 0.3f) { blocked += seconds; return; }
            }
            if (direction.sqrMagnitude > 0.0001f) Turn(Quaternion.LookRotation(direction), 420f * seconds);
            transform.position = Vector3.MoveTowards(transform.position, target, WalkSpeed * seconds);
            if ((transform.position - target).sqrMagnitude > 0.0004f) return;
            blocked = 0f;
            if (++corner >= route.Length) Arrive();
        }

        private void FaceListener(float seconds)
        {
            if (listener == null) return;
            var direction = listener.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f) Turn(Quaternion.LookRotation(direction), 160f * seconds);
        }

        private void Turn(Quaternion rotation, float degrees) => transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, degrees);

        // The head turns after the Animator has posed the body.
        private void LateUpdate()
        {
            if (!Present || head == null || listener == null) return;
            var yaw = 0f;
            var tilt = 0f;
            var toListener = listener.position - head.position;
            var near = toListener.magnitude < 3f && State != Stance.Walking;
            if (engaged || near)
            {
                var local = transform.InverseTransformDirection(toListener);
                var angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                if (engaged || Mathf.Abs(angle) < 75f)
                {
                    yaw = Mathf.Clamp(angle, -65f, 65f);
                    tilt = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -20f, 20f);
                }
            }
            headYaw = Mathf.MoveTowards(headYaw, yaw, 110f * Time.deltaTime);
            headPitch = Mathf.MoveTowards(headPitch, tilt, 70f * Time.deltaTime);
            head.rotation = Quaternion.AngleAxis(headYaw, transform.up) * Quaternion.AngleAxis(headPitch, transform.right) * head.rotation;
        }

        private string Clip()
        {
            var seated = State == Stance.Seated;
            switch (State)
            {
                case Stance.Walking: return engaged ? speech ?? standingIdle : blocked > 0f ? standingIdle : "walking";
                case Stance.SittingDown: return "stand-to-sit";
                case Stance.StandingUp: return "sit-to-stand";
                default:
                    if (speech != null) return seated ? "sitting-talking" : speech;
                    if (engaged) return seated ? "sitting-idle" : standingIdle;
                    return !string.IsNullOrEmpty(Spot.Idle) ? Spot.Idle : seated ? "sitting-idle" : standingIdle;
            }
        }

        private void Enter(Stance stance, float fade = 0.2f)
        {
            State = stance;
            elapsed = 0f;
            Play(Clip(), fade);
        }

        private float Length(string clip) => lengths.TryGetValue(clip, out var length) ? length : DefaultClipSeconds;

        private void Play(string clip, float fade = 0.25f)
        {
            if (playing == clip || animator.runtimeAnimatorController == null) return;
            playing = clip;
            if (animator.isActiveAndEnabled) animator.CrossFadeInFixedTime(StateOf(clip), fade, 0, fade > 0f ? 0f : Mathf.Repeat(id.GetHashCode() * 0.01f, 1.5f));
        }

        /// <summary>The controller names its default state apart from the clip it plays.</summary>
        public static string StateOf(string clip) => clip == "breathing-idle" ? "ResidentIdle" : clip;

        private void Show(bool value)
        {
            foreach (var item in renderers) item.enabled = value;
            body.enabled = value;
            playing = null;
        }
    }
}
