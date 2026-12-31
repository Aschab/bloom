using BloomGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BloomGame
{
    /// <summary>Rebindable input actions, latched so that no press is lost between simulation ticks.</summary>
    public sealed class Controls
    {
        readonly InputActionMap map = new("Battle");
        readonly InputAction move, look, r, y, b, jump, dodge, white, lt, rt, goddess;
        public readonly InputAction Pause, Report, Finish, More, Less, Oni, Clear, Back, Again, Save, Fresh, Next, Previous, Confirm, Cancel, Click; readonly InputAction navigate, point; Vector2Int navLast; float navT;
        InputFrame latched;
        bool chord;

        public bool Gamepad { get; private set; }

        public Controls()
        {
            move = map.AddAction("Move", InputActionType.Value, "<Gamepad>/leftStick");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            look = map.AddAction("Look", InputActionType.Value, "<Gamepad>/rightStick"); look.AddBinding("<Mouse>/delta");
            r = Button("Red", "<Gamepad>/buttonEast", "<Mouse>/leftButton");
            y = Button("Yellow", "<Gamepad>/buttonNorth", "<Mouse>/rightButton");
            b = Button("Blue", "<Gamepad>/buttonWest", "<Keyboard>/q");
            jump = Button("Jump", "<Gamepad>/buttonSouth", "<Keyboard>/space");
            dodge = Button("Dodge", "<Gamepad>/rightShoulder", "<Keyboard>/leftShift");
            white = Button("White", "<Gamepad>/leftShoulder", "<Keyboard>/e");
            lt = Button("GoddessLeft", "<Gamepad>/leftTrigger"); rt = Button("GoddessRight", "<Gamepad>/rightTrigger");
            goddess = Button("Goddess", "<Keyboard>/f");
            Pause = Button("Pause", "<Gamepad>/start", "<Keyboard>/escape");
            Report = Button("Report", "<Keyboard>/f8"); Finish = Button("Finish", "<Gamepad>/select", "<Keyboard>/tab");
            Back = Button("Back", "<Gamepad>/buttonEast", "<Keyboard>/escape"); Again = Button("Again", "<Gamepad>/buttonSouth", "<Keyboard>/space"); Save = Button("Save", "<Gamepad>/buttonWest", "<Keyboard>/enter"); Fresh = Button("Fresh", "<Gamepad>/buttonNorth", "<Keyboard>/n");
            Next = Button("Next", "<Gamepad>/dpad/right", "<Keyboard>/rightArrow"); Previous = Button("Previous", "<Gamepad>/dpad/left", "<Keyboard>/leftArrow");
            More = Button("More", "<Gamepad>/dpad/up", "<Keyboard>/equals"); Less = Button("Less", "<Gamepad>/dpad/down", "<Keyboard>/minus");
            Oni = Button("Oni", "<Gamepad>/dpad/right", "<Keyboard>/o"); Clear = Button("Clear", "<Gamepad>/dpad/left", "<Keyboard>/p");
            navigate = map.AddAction("Navigate", InputActionType.Value, "<Gamepad>/leftStick"); navigate.AddBinding("<Gamepad>/dpad"); navigate.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            navigate.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d"); point = map.AddAction("Point", InputActionType.Value, "<Mouse>/position");
            Confirm = Button("Confirm", "<Gamepad>/buttonSouth", "<Keyboard>/space", "<Keyboard>/enter"); Cancel = Button("Cancel", "<Gamepad>/buttonEast", "<Keyboard>/escape"); Click = Button("Click", "<Mouse>/leftButton");
            map.Enable();
        }

        InputAction Button(string n, params string[] binds)
        {
            var a = map.AddAction(n, InputActionType.Button);
            foreach (var x in binds) a.AddBinding(x);
            return a;
        }

        public void Dispose() { map.Disable(); map.Dispose(); }

        /// <summary>One menu step per press, then a steady repeat while held.</summary>
        public Vector2Int Nav(float dt)
        {
            var v = navigate.ReadValue<Vector2>(); if (navigate.activeControl != null) Gamepad = navigate.activeControl.device is Gamepad; var n = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2Int(v.x > .5f ? 1 : v.x < -.5f ? -1 : 0, 0) : new Vector2Int(0, v.y > .5f ? 1 : v.y < -.5f ? -1 : 0);
            navT -= dt; if (n == Vector2Int.zero) { navLast = n; return n; } if (n != navLast) { navLast = n; navT = .38f; return n; } if (navT > 0) return Vector2Int.zero; navT = .10f; return n;
        }

        /// <summary>A button of the fight went down in this frame.</summary>
        public bool Pressed => r.WasPressedThisFrame() || y.WasPressedThisFrame() || b.WasPressedThisFrame() || jump.WasPressedThisFrame() || dodge.WasPressedThisFrame() || goddess.WasPressedThisFrame();
        public bool WhiteHeld => white.IsPressed();
        public Vector2 Pointer => point.ReadValue<Vector2>();
        public bool PointerMoved => Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0;

        static readonly System.Collections.Generic.Dictionary<string, string> names = new()
        {
            ["<Gamepad>/buttonEast"] = "B", ["<Gamepad>/buttonSouth"] = "A", ["<Gamepad>/buttonWest"] = "X", ["<Gamepad>/buttonNorth"] = "Y", ["<Gamepad>/leftShoulder"] = "LB", ["<Gamepad>/rightShoulder"] = "RB", ["<Gamepad>/leftTrigger"] = "LT", ["<Gamepad>/rightTrigger"] = "RT",
            ["<Gamepad>/leftStick"] = "Left stick", ["<Gamepad>/rightStick"] = "Right stick", ["<Gamepad>/start"] = "Start", ["<Gamepad>/select"] = "View", ["<Mouse>/leftButton"] = "LMB", ["<Mouse>/rightButton"] = "RMB", ["<Mouse>/delta"] = "Mouse", ["<Keyboard>/leftShift"] = "Shift", ["<Keyboard>/escape"] = "Esc", ["<Keyboard>/enter"] = "Enter", ["<Keyboard>/space"] = "Space", ["<Keyboard>/rightArrow"] = ">", ["<Keyboard>/leftArrow"] = "<", ["<Gamepad>/dpad/right"] = ">", ["<Gamepad>/dpad/left"] = "<"
        };

        /// <summary>The name of the button bound to an action on the device in use, so prompts follow rebinding.</summary>
        public string Label(string action)
        {
            if (Gamepad && action == "Goddess") return Label("GoddessLeft") + " + " + Label("GoddessRight"); if (!Gamepad && action is "Move") return "WASD"; var a = map.FindAction(action); if (a == null) return action;
            foreach (var x in a.bindings) { var path = x.effectivePath; if (x.isComposite || x.isPartOfComposite || string.IsNullOrEmpty(path) || path.StartsWith("<Gamepad>") != Gamepad) continue; return names.TryGetValue(path, out var n) ? n : path[(path.LastIndexOf('/') + 1)..].ToUpperInvariant(); }
            return action;
        }

        /// <summary>Replaces {Action} in a text with the button to press.</summary>
        public string Fill(string text)
        {
            int a; while ((a = text.IndexOf('{')) >= 0) { int b = text.IndexOf('}', a); if (b < 0) break; text = text[..a] + "<b>" + Label(text[(a + 1)..b]) + "</b>" + text[(b + 1)..]; } return text;
        }

        /// <summary>Camera input this frame in degrees.</summary>
        public Vector2 Look(float dt)
        {
            var v = look.ReadValue<Vector2>(); bool pad = look.activeControl?.device is Gamepad;
            if (v.sqrMagnitude > .01f) Gamepad = pad; var s = Store.Settings; v = pad ? new Vector2(v.x * Mathf.Abs(v.x) * 230, v.y * Mathf.Abs(v.y) * 130) * dt : v * .11f; return new Vector2(v.x, s.invert ? -v.y : v.y) * s.look;
        }

        public void Poll(float cameraYaw)
        {
            var used = move.activeControl?.device ?? r.activeControl?.device ?? y.activeControl?.device ?? b.activeControl?.device;
            if (used != null) Gamepad = used is Gamepad;
            latched.R |= r.WasPressedThisFrame(); latched.Y |= y.WasPressedThisFrame(); latched.B |= b.WasPressedThisFrame();
            latched.Jump |= jump.WasPressedThisFrame(); latched.Dodge |= dodge.WasPressedThisFrame();
            bool both = lt.IsPressed() && rt.IsPressed();
            latched.Goddess |= goddess.WasPressedThisFrame() || (both && !chord); chord = both;
            var m = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1); if (m.magnitude < .15f) m = Vector2.zero;
            latched.Move = Quaternion.Euler(0, cameraYaw, 0) * new Vector3(m.x, 0, m.y); latched.CameraYaw = cameraYaw;
            latched.HoldR = r.IsPressed(); latched.HoldY = y.IsPressed(); latched.HoldB = b.IsPressed(); latched.HoldDodge = dodge.IsPressed(); latched.White = white.IsPressed();
        }

        public InputFrame Take()
        {
            var f = latched; latched.R = latched.Y = latched.B = latched.Jump = latched.Dodge = latched.Goddess = false; return f;
        }

        public static void Rumble(float low, float high) { if (!Store.Settings.rumble) low = high = 0; if (UnityEngine.InputSystem.Gamepad.current is { } p) p.SetMotorSpeeds(low, high); }
    }
}
