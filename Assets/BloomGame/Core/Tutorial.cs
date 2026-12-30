using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>Teaches one control at a time. Before each the world stops until the player presses it, then it plays on until it has worked.</summary>
    public sealed class Tutorial
    {
        public sealed class Lesson
        {
            public string Id; public int Times = 1;
            public Action<Battle> Setup; public Func<Battle, bool> Ready = _ => true;      // Ready: the moment to stop the world
            public Func<InputFrame, bool> Press; public Func<Battle, SimEvent, bool> Count; public Func<Battle, float> Measure;      // progress by events, or by a value that reaches 1
        }

        public readonly Lesson[] Lessons; public int At { get; private set; } public bool Frozen { get; private set; } public bool Finished { get; private set; }
        public bool Waiting => wait > 0;      // the short pause after a lesson
        public float Progress { get; private set; } public Lesson Now => Lessons[Mathf.Min(At, Lessons.Length - 1)];
        int wait = 45, t, done; float lookFrom, walked, lastYaw, turned, surfed; bool begun, pressed; Vector3 lastPos;

        public Tutorial()
        {
            bool Any(InputFrame i) => i.R || i.Y || i.B; bool Hit(SimEvent e) => e.Kind == EventKind.StrikeHit;
            void Row(Battle b, int n, float far = 7) { Clear(b); b.SpawnBlock(b.Keep(b.Hero.Pos + Hero.Dir(b.CameraYaw) * far, 0), b.CameraYaw + 180, "Ashigaru " + n, 0, false, 6); }
            bool Close(Battle b) { for (int k = 0; k < b.Count; k++) if ((b.Agents[k].Pos - b.Hero.Pos).magnitude < 5.5f) return true; return t > 200; }
            Lessons = new[]
            {
                new Lesson { Id = "move", Setup = Clear, Press = i => i.Move.sqrMagnitude > .2f, Measure = b => walked / 9 },
                new Lesson { Id = "look", Setup = Clear, Press = i => Mathf.Abs(Mathf.DeltaAngle(i.CameraYaw, lookFrom)) > 4, Measure = b => turned / 70 },
                new Lesson { Id = "red", Times = 3, Setup = b => Row(b, 12), Ready = Close, Press = i => i.R, Count = (b, e) => Hit(e) && b.Hero.Base == Pigment.R },
                new Lesson { Id = "yellow", Times = 3, Setup = b => Row(b, 12), Ready = Close, Press = i => i.Y, Count = (b, e) => Hit(e) && b.Hero.Base == Pigment.Y },
                new Lesson { Id = "blue", Times = 3, Setup = b => Row(b, 12), Ready = Close, Press = i => i.B, Count = (b, e) => Hit(e) && b.Hero.Base == Pigment.B },
                new Lesson { Id = "mix", Times = 1, Setup = b => Row(b, 16), Ready = Close, Press = i => i.R, Count = (b, e) => Hit(e) && e.Pigment == Pigment.O },
                new Lesson { Id = "harmony", Setup = b => { b.Hero.White = 0; Row(b, 24); }, Ready = Close, Press = Any, Count = (b, e) => e.Kind == EventKind.WhiteGained },
                new Lesson { Id = "white", Setup = b => { b.Hero.White = Mathf.Max(1, b.Hero.White); Row(b, 24); }, Ready = Close, Press = i => i.White && Any(i), Count = (b, e) => e.Kind == EventKind.StrikeActive && e.Pigment == Pigment.W },
                new Lesson { Id = "jump", Setup = b => Row(b, 16), Ready = Close, Press = i => i.Jump, Count = (b, e) => e.Kind == EventKind.StrikeActive && e.Strike.id.StartsWith("Air") },
                new Lesson { Id = "dodge", Setup = b => { Clear(b); b.Hero.Ink = 0; b.SpawnBlock(b.Keep(b.Hero.Pos + Hero.Dir(b.CameraYaw) * 5, 0), b.CameraYaw + 180, "Ashigaru 1", 0, false); b.Agents[0].Hold = 2.2f; b.Agents[0].Cool = 45; b.Peaceful = false; }, Ready = Threat, Press = i => i.Dodge, Count = (b, e) => e.Kind == EventKind.PerfectDodge },
                new Lesson { Id = "black", Setup = b => { if (!b.Hero.Countering) b.Hero.Ink = Mathf.Max(b.Hero.Ink, 200); if (b.Count == 0) Row(b, 12, 4); b.Peaceful = true; }, Press = Any, Count = (b, e) => e.Kind == EventKind.StrikeActive && e.Pigment == Pigment.K },
                new Lesson { Id = "surf", Setup = b => { Row(b, 30, 12); b.Peaceful = true; }, Press = i => i.Dodge && i.HoldDodge, Measure = b => surfed / 90 },
                new Lesson { Id = "goddess", Setup = b => { b.Hero.White = b.Data.Hero.whiteMax; Row(b, 40, 9); }, Ready = Close, Press = i => i.Goddess, Measure = b => b.Hero.IsDivine ? (GameData.Ticks(b.Data.Hero.goddessMs) - b.Hero.Divine) / 300f : pressed && t > 400 ? 1 : 0 },
            };
        }

        static void Clear(Battle b) { b.Count = 0; b.Hazards.Clear(); }
        static bool Threat(Battle b) { for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; int left = b.Def(a).Windup - a.T; if (a.State == AgentState.Attack && left is <= 3 and > -2 && (a.Pos - b.Hero.Pos).magnitude < 4.2f) return true; } return false; }

        /// <summary>While the world is stopped: true once the right control was used. Only that input may then reach the battle.</summary>
        public bool Offer(ref InputFrame i)
        {
            if (!Frozen) return false; if (!Now.Press(i)) return false; Frozen = false; pressed = true; t = 0; return true;
        }

        public void Step(Battle b)
        {
            if (Finished) return; var h = b.Hero; h.Hp = Mathf.Max(h.Hp, h.MaxHp * .5f); if (wait > 0) { wait--; if (At == 0) b.Peaceful = true; Track(b); return; }
            if (!begun) { begun = true; pressed = false; done = 0; Progress = 0; t = 0; walked = turned = surfed = 0; lookFrom = b.CameraYaw; b.Population = 0; Now.Setup?.Invoke(b); Track(b); return; }
            t++; Track(b); if (!pressed) { if (Now.Ready(b)) { Frozen = true; lookFrom = b.CameraYaw; } return; }
            if (Now.Measure != null) Progress = Mathf.Clamp01(Now.Measure(b)); else { foreach (var e in b.Events) if (Now.Count(b, e)) done++; Progress = Mathf.Clamp01(done / (float)Now.Times); }
            if (Progress >= 1) { begun = false; wait = Now.Id is "black" or "dodge" ? 24 : 70; if (++At >= Lessons.Length) { Finish(b); } return; }
            if (Now.Id == "dodge") { if (!b.Events.Exists(e => e.Kind == EventKind.PerfectDodge) && t > 60 && Threat(b)) { Frozen = true; pressed = false; } if (b.Count == 0) Now.Setup(b); }
            else if (Now.Count != null && b.Count < 4) Now.Setup(b);      // never run out of paper soldiers
            else if (Now.Id == "white" && h.White == 0) h.White = 1; else if (Now.Id == "surf" && h.Mode == HeroMode.Free && t % 200 == 199) Frozen = !(pressed = false);
        }

        void Track(Battle b)
        {
            var h = b.Hero; walked += pressed ? (h.Pos - lastPos).magnitude : 0; lastPos = h.Pos; turned += pressed ? Mathf.Abs(Mathf.DeltaAngle(lastYaw, b.CameraYaw)) : 0; lastYaw = b.CameraYaw; if (h.Mode == HeroMode.Surf) surfed++;
        }

        public void Skip(Battle b) { if (!Finished) Finish(b); }

        void Finish(Battle b) { Finished = true; Frozen = false; Clear(b); b.Peaceful = false; b.Hero.Hp = b.Hero.MaxHp; b.Hero.White = 0; b.Hero.Ink = 0; b.Hero.Divine = Mathf.Min(b.Hero.Divine, 30); }
    }
}
