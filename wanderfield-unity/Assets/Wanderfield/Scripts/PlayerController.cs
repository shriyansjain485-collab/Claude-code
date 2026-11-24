using UnityEngine;

namespace Wanderfield
{
    /// <summary>First-person walker: run, jump, swim, a stamina pool and a lantern for the night.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 5.2f;
        public float runSpeed = 9.5f;
        public float swimSpeed = 3.2f;
        public float jumpSpeed = 5.5f;
        public float gravity = 20f;
        public float mouseSensitivity = 2f;
        public float fov = 70f;

        public Camera Cam { get; private set; }
        public Light Lantern { get; private set; }
        public float Stamina { get; private set; } = 1f;
        public bool Exhausted { get; private set; }
        public bool Swimming { get; private set; }
        public bool Frozen { get; set; } = true;
        public bool InputBlocked { get; set; }
        public float DistanceWalked { get; set; }

        CharacterController cc;
        float yaw, pitch, vy, bob, fovKick;
        bool lanternOn = true;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.5f;

            var camGo = new GameObject("Player Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            Cam = camGo.AddComponent<Camera>();
            Cam.nearClipPlane = 0.08f;
            Cam.farClipPlane = 2400f;
            Cam.fieldOfView = fov;
            Cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();

            var lg = new GameObject("Lantern");
            lg.transform.SetParent(camGo.transform, false);
            lg.transform.localPosition = new Vector3(0.35f, -0.35f, 0.3f);
            Lantern = lg.AddComponent<Light>();
            Lantern.type = LightType.Point;
            Lantern.range = 16f;
            Lantern.intensity = 1.4f;
            Lantern.color = new Color(1f, 0.75f, 0.45f);
            Lantern.shadows = LightShadows.None;
        }

        public void Teleport(Vector3 pos)
        {
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            vy = 0;
        }

        public void SetLook(float yawDeg, float pitchDeg) { yaw = yawDeg; pitch = pitchDeg; }
        public float Yaw => yaw;

        void Update()
        {
            float dt = Time.deltaTime;
            if (Frozen) return;

            if (!InputBlocked)
            {
                Vector2 look = In.Look() * mouseSensitivity;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                if (In.Down(K.F)) lanternOn = !lanternOn;
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            Vector2 mv = InputBlocked ? Vector2.zero : In.Move();
            bool wantRun = !InputBlocked && (In.Held(K.Shift) || In.GamepadSprint()) && mv.y > 0.1f;
            float waterSurface = WorldGen.SeaLevel;
            Swimming = transform.position.y < waterSurface - 1.1f;

            bool running = wantRun && !Exhausted && !Swimming && mv.sqrMagnitude > 0.01f;
            if (running) { Stamina -= dt * 0.16f; if (Stamina <= 0) { Stamina = 0; Exhausted = true; } }
            else { Stamina = Mathf.Min(1f, Stamina + dt * 0.12f); if (Exhausted && Stamina > 0.35f) Exhausted = false; }

            float speed = Swimming ? swimSpeed : running ? runSpeed : walkSpeed;
            Vector3 move = (transform.right * mv.x + transform.forward * mv.y) * speed;

            if (Swimming)
            {
                // float with the head just above the surface
                float target = waterSurface - 1.35f;
                vy = Mathf.Lerp(vy, (target - transform.position.y) * 2.5f, dt * 4f);
                if (!InputBlocked && In.Held(K.Space)) vy = 2f;
            }
            else if (cc.isGrounded)
            {
                vy = -2f;
                if (!InputBlocked && (In.Down(K.Space) || In.GamepadJump())) vy = jumpSpeed;
            }
            else vy -= gravity * dt;

            move.y = vy;
            Vector3 before = transform.position;
            cc.Move(move * dt);
            Vector3 delta = transform.position - before; delta.y = 0;
            DistanceWalked += delta.magnitude;

            // camera: pitch, gentle head bob, run FOV kick
            float horiz = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            if (cc.isGrounded && horiz > 0.5f) bob += dt * horiz * 1.6f;
            float bobY = Mathf.Sin(bob * 2f) * 0.035f * Mathf.Clamp01(horiz / 5f);
            Cam.transform.localPosition = new Vector3(0, (Swimming ? 1.45f : 1.65f) + bobY, 0);
            Cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            fovKick = Mathf.Lerp(fovKick, running ? 6f : 0f, dt * 4f);
            Cam.fieldOfView = fov + fovKick;

            float dark = DayNight.Instance != null ? DayNight.Instance.Darkness : 0f;
            Lantern.enabled = lanternOn && dark > 0.2f;
            Lantern.intensity = 1.6f * Mathf.Clamp01((dark - 0.15f) * 2f) * (1f + WanderfieldWorld.LanternBoost);
        }
    }
}
