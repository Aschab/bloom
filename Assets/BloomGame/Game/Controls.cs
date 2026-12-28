using BloomGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BloomGame
{
    /// <summary>Rebindable input actions, latched so that no press is lost between simulation ticks.</summary>
    public sealed class Controls
    {
        readonly InputActionMap map = new("Battle");
        readonly InputAction move, look, r, g, b, jump, dodge, white, lt, rt, goddess;
        public readonly InputAction Pause, Finish, More, Less, Oni, Clear, Back, Again, Save, Fresh, Next, Previous;
        InputFrame latched;
        bool chord;

        public bool Gamepad { get; private set; }

        public Controls()
        {
            move = map.AddAction("Move", InputActionType.Value, "<Gamepad>/leftStick");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            look = map.AddAction("Look", InputActionType.Value, "<Gamepad>/rightStick"); look.AddBinding("<Mouse>/delta");
            r = Button("Red", "<Gamepad>/buttonEast", "<Mouse>/leftButton");
            g = Button("Green", "<Gamepad>/buttonSouth", "<Mouse>/rightButton");
            b = Button("Blue", "<Gamepad>/buttonWest", "<Keyboard>/q");
            jump = Button("Jump", "<Gamepad>/buttonNorth", "<Keyboard>/space");
            dodge = Button("Dodge", "<Gamepad>/rightShoulder", "<Keyboard>/leftShift");
            white = Button("White", "<Gamepad>/leftShoulder", "<Keyboard>/e");
            lt = Button("GoddessLeft", "<Gamepad>/leftTrigger"); rt = Button("GoddessRight", "<Gamepad>/rightTrigger");
            goddess = Button("Goddess", "<Keyboard>/f");
            Pause = Button("Pause", "<Gamepad>/start", "<Keyboard>/escape");
            Finish = Button("Finish", "<Gamepad>/select", "<Keyboard>/tab");
            Back = Button("Back", "<Gamepad>/buttonEast", "<Keyboard>/escape"); Again = Button("Again", "<Gamepad>/buttonSouth", "<Keyboard>/space"); Save = Button("Save", "<Gamepad>/buttonWest", "<Keyboard>/enter"); Fresh = Button("Fresh", "<Gamepad>/buttonNorth", "<Keyboard>/n");
            Next = Button("Next", "<Gamepad>/dpad/right", "<Keyboard>/rightArrow"); Previous = Button("Previous", "<Gamepad>/dpad/left", "<Keyboard>/leftArrow");
            More = Button("More", "<Gamepad>/dpad/up", "<Keyboard>/equals"); Less = Button("Less", "<Gamepad>/dpad/down", "<Keyboard>/minus");
            Oni = Button("Oni", "<Gamepad>/dpad/right", "<Keyboard>/o"); Clear = Button("Clear", "<Gamepad>/dpad/left", "<Keyboard>/p");
            map.Enable();
        }

        InputAction Button(string n, params string[] binds)
        {
            var a = map.AddAction(n, InputActionType.Button);
            foreach (var x in binds) a.AddBinding(x);
            return a;
        }

        public void Dispose() { map.Disable(); map.Dispose(); }

        /// <summary>Camera input this frame in degrees.</summary>
        public Vector2 Look(float dt)
        {
            var v = look.ReadValue<Vector2>(); bool pad = look.activeControl?.device is Gamepad;
            return pad ? new Vector2(v.x * Mathf.Abs(v.x) * 230, v.y * Mathf.Abs(v.y) * 130) * dt : v * .11f;
        }

        public void Poll(float cameraYaw)
        {
            var used = move.activeControl?.device ?? r.activeControl?.device ?? g.activeControl?.device ?? b.activeControl?.device;
            if (used != null) Gamepad = used is Gamepad;
            latched.R |= r.WasPressedThisFrame(); latched.G |= g.WasPressedThisFrame(); latched.B |= b.WasPressedThisFrame();
            latched.Jump |= jump.WasPressedThisFrame(); latched.Dodge |= dodge.WasPressedThisFrame();
            bool both = lt.IsPressed() && rt.IsPressed();
            latched.Goddess |= goddess.WasPressedThisFrame() || (both && !chord); chord = both;
            var m = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1); if (m.magnitude < .15f) m = Vector2.zero;
            latched.Move = Quaternion.Euler(0, cameraYaw, 0) * new Vector3(m.x, 0, m.y); latched.CameraYaw = cameraYaw;
            latched.HoldR = r.IsPressed(); latched.HoldG = g.IsPressed(); latched.HoldB = b.IsPressed(); latched.HoldDodge = dodge.IsPressed(); latched.White = white.IsPressed();
        }

        public InputFrame Take()
        {
            var f = latched; latched.R = latched.G = latched.B = latched.Jump = latched.Dodge = latched.Goddess = false; return f;
        }

        public static void Rumble(float low, float high) { if (UnityEngine.InputSystem.Gamepad.current is { } p) p.SetMotorSpeeds(low, high); }
    }
}
