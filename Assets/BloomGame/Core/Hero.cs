using UnityEngine;

namespace BloomGame.Core
{
    public enum HeroMode : byte { Free, Dodge, Surf, Strike, Hurt, Dead }

    /// <summary>The girl: movement, combos, pigments and resources at 60 ticks per second.</summary>
    public sealed class Hero
    {
        enum Want : byte { None, R, G, B, Jump, Dodge }

        public Vector3 Pos, Vel;
        public float Yaw, Hp;
        public bool Grounded = true;
        public HeroMode Mode;
        public int ModeT, White, Ink, Divine, Dodges, Sprint;

        // current strike
        public StrikeDef Strike;
        public Pigment Base, Shown;
        public int StrikeT, StrikeId, HitsThisStrike;
        public bool Primary, Surfed;
        public Vector3 Origin;
        public float StrikeYaw, Reach, Damage, Width, Poise;
        public int Pulses, Evaded = -1;          // Evaded: the tick of the last perfect dodge
        public Effect Effect; public EvoDef Evo; public bool Finisher;
        public readonly Build Build;
        public float MaxHp => r.hp + Build.MaxHp;
        public Pigment MixFrom;

        // counter: after a perfect dodge the next strike is black and goes where the player points, or back at the attacker
        public Vector3 Rival; public bool RivalIsBoss; public float CounterYaw; public int KillsThisStrike; public bool Countering => Mode == HeroMode.Strike && Shown == Pigment.K; float lunge;

        readonly HeroRules r;
        readonly GameData data;
        readonly int[] step = new int[4], stepExpire = new int[4];
        Pigment last; int lastExpire;
        Pigment h1, h2; int harmonyExpire;
        Want want; int wantT;
        bool ghost; int primaries, pure;
        int immune, refill, coyote, holdT; bool airStrike, airDodge, perfectUsed, counted;
        Vector3 dodgeDir, dodgeFrom, carry;

        public Hero(GameData d) { data = d; r = d.Hero; Hp = r.hp; Dodges = r.dodges; Build = new Build(d); }

        public Vector3 Forward => Dir(Yaw);
        public static Vector3 Dir(float yaw) => new(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        public bool IsDivine => Divine > 0;
        public int StepOf(Pigment p) => stepExpire[(int)p] > 0 ? step[(int)p] : 0;
        public Pigment LastPigment => lastExpire > 0 ? last : Pigment.None;
        public bool Active => Mode == HeroMode.Strike && StrikeT >= Strike.S && StrikeT < Strike.S + Strike.A;
        public float Progress => Strike == null ? 0 : Mathf.Clamp01((StrikeT - Strike.S + 1f) / Strike.A);
        /// <summary>Where attacks look for her. Early in a dodge that is the spot she just left, so a well-timed dodge always counts.</summary>
        public Vector3 Shadow => Mode == HeroMode.Dodge && ModeT <= PerfectTicks && !perfectUsed ? dodgeFrom : Pos;
        public int PerfectTicks => GameData.Ticks(r.perfectMs);
        public Vector3 Left => dodgeFrom;      // where the last dodge began
        public bool Dodging => Mode == HeroMode.Dodge && ModeT < GameData.Ticks(r.immuneMs);
        public bool Immune => immune > 0 || Mercy > 0 || Dodging || (Mode == HeroMode.Strike && Strike.immune);
        /// <summary>Ticks left in which nothing can hurt her after a hit.</summary>
        public int Mercy { get; private set; }
        public int Safe => Mathf.Max(immune, Mercy);

        public void Step(in InputFrame i, Battle b)
        {
            Tick(i, b); if (Ink > 0) CounterYaw = b.CounterAim(this, i.Move, out _);
            if (Mode == HeroMode.Dead) { Move(Vector3.zero, b); if (++ModeT > 150 && b.Rank < 0) Revive(b); return; }
            Buffer(i);

            if (i.Goddess && White >= r.whiteMax && Divine == 0 && Grounded && Mode != HeroMode.Hurt)
            {
                White = 0; Divine = GameData.Ticks(r.goddessMs);
                Begin(data.Strikes["Ascend"], Pigment.W, Pigment.W, false, i, b);
                b.Emit(EventKind.Ascend, Pigment.W, Pos);
            }
            else if (want == Want.Dodge && CanDodge()) StartDodge(i, b);

            ModeT++;
            switch (Mode)
            {
                case HeroMode.Free: Free(i, b); break;
                case HeroMode.Dodge: Dodge(i, b); break;
                case HeroMode.Surf: Surf(i, b); break;
                case HeroMode.Strike: Striking(i, b); break;
                case HeroMode.Hurt: Move(Vel * .86f, b); if (ModeT > 14) To(HeroMode.Free); break;
            }
        }

        void Tick(in InputFrame i, Battle b)
        {
            if (Mode != HeroMode.Strike || StrikeT > Strike.S + Strike.A)
            {
                for (int k = 1; k < 4; k++) if (stepExpire[k] > 0) stepExpire[k]--;
                if (lastExpire > 0) lastExpire--;
                if (harmonyExpire > 0 && --harmonyExpire == 0) h1 = h2 = Pigment.None;
            }
            if (immune > 0) immune--; if (Mercy > 0) Mercy--;
            if (Ink > 0) Ink--;
            if (Divine > 0 && --Divine == 0) b.Emit(EventKind.Descend, Pigment.W, Pos);
            if (Mode != HeroMode.Dodge && Dodges < r.dodges && ++refill >= GameData.Ticks(r.refillMs)) { Dodges = r.dodges; refill = 0; }
            if (wantT > 0 && --wantT == 0) want = Want.None;
            coyote = Grounded ? 5 : Mathf.Max(0, coyote - 1);
        }

        void Buffer(in InputFrame i)
        {
            var w = i.Dodge ? Want.Dodge : i.Jump ? Want.Jump : i.R ? Want.R : i.G ? Want.G : i.B ? Want.B : Want.None;
            if (w == Want.None) return;
            want = w; wantT = GameData.Ticks(r.bufferMs);
        }

        void To(HeroMode m) { Mode = m; ModeT = 0; }
        void Used() { want = Want.None; wantT = 0; }
        bool WantsStrike => want is Want.R or Want.G or Want.B;

        // ------------------------------------------------------------ movement
        void Free(in InputFrame i, Battle b)
        {
            if (want == Want.Jump && coyote > 0) { Jump(b, Vel); return; }
            if (WantsStrike && StartStrike((Pigment)want, i, b, false)) return;

            float m = Mathf.Min(1, i.Move.magnitude);
            Sprint = m > .8f && Grounded ? Sprint + 1 : 0;
            float speed = Sprint > GameData.Ticks(r.sprintMs) ? r.sprint : r.run;
            var flat = new Vector3(Vel.x, 0, Vel.z);
            var goal = i.Move * speed;
            float rate = (m > .1f ? r.accel : r.brake) * (Grounded ? 1 : .35f) / 60;
            flat = Vector3.MoveTowards(flat, goal, rate);
            if (m > .1f) Yaw = Mathf.MoveTowardsAngle(Yaw, YawOf(i.Move), r.turn / 60);
            Move(flat, b);
        }

        void Jump(Battle b, Vector3 momentum)
        {
            Used(); To(HeroMode.Free); coyote = 0; Grounded = false;
            Vel = new Vector3(momentum.x, r.jump, momentum.z);
            b.Emit(EventKind.Jump, Pigment.None, Pos);
            Move(new Vector3(Vel.x, 0, Vel.z), b);
        }

        void Move(Vector3 flat, Battle b, bool gravity = true)
        {
            float vy = Vel.y;
            if (!Grounded && gravity) vy -= r.gravity / 60;
            Vel = new Vector3(flat.x, vy, flat.z);
            Pos += Vel / 60;
            Pos = b.Keep(Pos, 0);
            if (Pos.y <= 0)
            {
                if (!Grounded) { Grounded = true; airStrike = airDodge = false; b.Emit(EventKind.Land, Pigment.None, Pos, size: -vy); }
                Pos.y = 0; Vel.y = 0;
            }
        }

        /// <summary>Upward speed while a dodge or a stroke holds her in the air. A jump slows down as always; only then does she hang, at floor.</summary>
        float Hang(float floor) => Mathf.Max(floor, Vel.y - r.gravity / 60);

        bool CanDodge() => Mode != HeroMode.Hurt && Dodges > 0 && (Grounded || !airDodge)
            && !(Mode == HeroMode.Strike && Strike.immune && StrikeT < Strike.S + Strike.A) && !(Mode == HeroMode.Dodge && ModeT < 10);

        void StartDodge(in InputFrame i, Battle b)
        {
            Used(); Dodges--; refill = 0; perfectUsed = false;
            if (!Grounded) airDodge = true;
            dodgeFrom = Pos; dodgeDir = i.Move.sqrMagnitude > .04f ? i.Move.normalized : Forward;
            Yaw = YawOf(dodgeDir); To(HeroMode.Dodge);
            b.Emit(EventKind.Dodge, LastPigment, Pos, dodgeDir);
        }

        void Dodge(in InputFrame i, Battle b)
        {
            int n = GameData.Ticks(r.dodgeMs);
            float t = (float)ModeT / n;
            if (WantsStrike && (ModeT > 7 || perfectUsed) && StartStrike((Pigment)want, i, b, false)) return;
            Vel.y = Grounded ? 0 : Hang(0);
            Move(dodgeDir * (r.dodge * 60 / n * (1.6f - 1.2f * t)), b, false);
            if (ModeT < n) return;
            if (Grounded && i.HoldDodge) { To(HeroMode.Surf); b.Emit(EventKind.SurfStart, LastPigment, Pos, Forward); }
            else To(HeroMode.Free);
        }

        void Surf(in InputFrame i, Battle b)
        {
            if (i.Move.sqrMagnitude > .04f) Yaw = Mathf.MoveTowardsAngle(Yaw, YawOf(i.Move), r.surfTurn / 60);
            if (want == Want.Jump) { b.Emit(EventKind.SurfEnd, LastPigment, Pos); Jump(b, Forward * (r.surf * Build.SurfSpeed)); return; }
            if (WantsStrike && StartStrike((Pigment)want, i, b, true)) { b.Emit(EventKind.SurfEnd, LastPigment, Pos); return; }
            Move(Vector3.MoveTowards(new Vector3(Vel.x, 0, Vel.z), Forward * (r.surf * Build.SurfSpeed), 1.6f), b);
            b.SurfThrough(this);
            if (i.HoldDodge) return;
            b.Emit(EventKind.SurfEnd, LastPigment, Pos); To(HeroMode.Free);
        }

        // ------------------------------------------------------------ strikes
        bool StartStrike(Pigment c, in InputFrame i, Battle b, bool surfed)
        {
            StrikeDef d; Pigment shown; bool primary = false;
            if (i.White && White > 0 && Grounded) { White--; d = data.Strikes["W" + c]; shown = Pigment.W; }
            else if (Ink > 0) { Ink = 0; d = data.Strikes["K" + c]; shown = Pigment.K; }
            else if (!Grounded) { if (airStrike) return false; airStrike = true; d = data.Strikes["Air" + c]; shown = Pigments.Mix(LastPigment, c); }
            else
            {
                primary = true; shown = Pigments.Mix(LastPigment, c);
                d = Build.Tech[(int)c].Chain[StepOf(c)];
            }
            Begin(d, c, shown, primary, i, b, surfed);
            return true;
        }

        void Begin(StrikeDef d, Pigment c, Pigment shown, bool primary, in InputFrame i, Battle b, bool surfed = false)
        {
            Used(); Strike = d; Base = c; Shown = shown; Primary = primary; Surfed = surfed; StrikeT = 0; HitsThisStrike = KillsThisStrike = 0; counted = false; holdT = 0; Sprint = 0;
            MixFrom = shown is Pigment.M or Pigment.Y or Pigment.C ? last : Pigment.None;
            StrikeId = b.NextId();
            Finisher = primary && d == Build.Tech[(int)c].Chain[2]; Evo = primary ? Build.For(c, d) : null; float grow = IsDivine ? r.goddessReach : 1;
            Reach = d.reach * grow * (primary ? Build.Reach : 1) * (Evo?.reach ?? 1) + (MixFrom == Pigment.B && c == Pigment.G ? 3 : 0);
            Width = d.width * grow * (Evo?.width ?? 1);
            Damage = d.damage * (IsDivine ? r.goddessDamage : 1) * (Evo?.damage ?? 1) * (c == Pigment.None || c > Pigment.B ? 1 : Build.Colour[(int)c]) * (shown == Pigment.W ? Build.White : shown == Pigment.K ? Build.Black : 1)
                * (d.id.StartsWith("Air") ? Build.Air : 1) * (surfed ? Build.Surf : 1) * (Finisher && shown == c ? Build.Mono : 1);
            Poise = d.poise * Build.Poise * (Evo?.poise ?? 1); Pulses = Evo is { pulses: > 0 } ? Evo.pulses : d.pulses; Effect = Evo != null && Evo.effect != "" ? (Effect)System.Enum.Parse(typeof(Effect), Evo.effect, true) : d.Effect;
            if (primary && Build.Ghost > 0) ghost = ++primaries % Build.Ghost == 0;
            Yaw = b.Aim(Pos, i.Move.sqrMagnitude > .06f ? YawOf(i.Move) : Yaw, i.Move.sqrMagnitude > .06f ? 16 : 70, Reach + 1.5f);
            carry = new Vector3(Vel.x, 0, Vel.z) * .25f; lunge = 0;
            if (shown == Pigment.K) { Yaw = b.CounterAim(this, i.Move, out float gap); lunge = Mathf.Clamp(gap - Reach * .4f, 0, r.counterDash); immune = Mathf.Max(immune, d.S + d.A + 12); b.Emit(EventKind.Counter, c, Pos, Forward, size: lunge); }
            To(HeroMode.Strike);
            b.Emit(EventKind.StrikeStart, shown, Pos, Forward, this);
        }

        void Striking(in InputFrame i, Battle b)
        {
            var d = Strike;
            holdT = i.Held(Base) ? holdT + 1 : -999;
            bool dive = d.id == "AirR";
            if (dive && !Grounded && StrikeT >= d.S - 1)
            {
                StrikeT = d.S - 1; Vel.y = -34; Move(Forward * 3, b, false);
                if (!Grounded) return;
            }
            StrikeT++;
            if (StrikeT == d.S)
            {
                Origin = Pos; StrikeYaw = Yaw;
                if (Primary)
                {
                    int k = (int)Base; step[k] = (StepOf(Base) + 1) % 3; stepExpire[k] = GameData.Ticks(r.memoryMs);
                    last = Base; lastExpire = GameData.Ticks(r.memoryMs);
                }
                b.StrikeActive(this);
            }

            float move = d.move + (Surfed ? 3 : 0);
            var flat = Vector3.zero;
            if (Active) flat = Forward * (move * 60 / d.A);
            else if (StrikeT < d.S) { flat = lunge > 0 ? Forward * (lunge * 60 / (d.S - 1)) : carry; carry *= .85f; }
            bool held = !Grounded && StrikeT <= d.S + d.A; if (held) Vel.y = Shown == Pigment.K ? -Pos.y * 60 / Mathf.Max(1, d.S - StrikeT) : d.id == "AirB" ? 0 : Hang(d.id == "AirG" ? 1.5f : -2f);      // a counter from the air dives at its target
            Move(flat, b, !held);
            if (Active) b.Sweep(this);

            int into = StrikeT - d.S - d.A;
            if (into < 0) return; if (into == 0 && KillsThisStrike >= 12) b.Emit(EventKind.Great, Shown, Pos + Forward * 2, count: KillsThisStrike);
            if (ghost && into == 0) { ghost = false; StrikeT = d.S - 1; StrikeId = b.NextId(); Primary = false; b.Emit(EventKind.Echo, Shown, Pos, Forward, this); return; }
            if (into >= d.R) { To(HeroMode.Free); return; }
            if (into < d.R * (1 - r.cancel)) return;
            if (Primary && White > 0 && holdT >= GameData.Ticks(r.holdMs) && Grounded)
            {
                var w = i; w.White = true; StartStrike(Base, w, b, false); return;
            }
            if (WantsStrike) StartStrike((Pigment)want, i, b, false);
            else if (want == Want.Jump && Grounded) Jump(b, Vector3.zero);
            else if (into > d.R * .75f && i.Move.sqrMagnitude > .25f) To(HeroMode.Free);
        }

        /// <summary>Called on the first contact of a primary. Three different colours in a row earn a white charge.</summary>
        public void Connected(Battle b)
        {
            if (!Primary || counted) return;
            counted = true;
            var c = Base;
            if (Build.PureWhite > 0 && Finisher) { pure = Shown == c ? pure + 1 : 0; if (pure >= Build.PureWhite) { pure = 0; Charge(b); } }
            if (h1 != Pigment.None && h2 != Pigment.None && h1 != h2 && c != h1 && c != h2)
            {
                h1 = h2 = Pigment.None; harmonyExpire = 0;
                Charge(b); return;
            }
            h1 = h2; h2 = c; harmonyExpire = GameData.Ticks(r.memoryMs);
        }

        void Charge(Battle b) { if (White < r.whiteMax && !IsDivine) { White++; b.Emit(EventKind.WhiteGained, Pigment.W, Pos); } }

        public Pigment HarmonyA => h1;
        public Pigment HarmonyB => h2;

        // ------------------------------------------------------------ being hit
        /// <summary>From is where the blow lands from, foe who struck it when that is somewhere else.</summary>
        public bool TakeHit(float dmg, Vector3 from, Battle b, Vector3? foe = null)
        {
            if (Mode == HeroMode.Dead) return false;
            if (Mode == HeroMode.Dodge && ModeT <= PerfectTicks && !perfectUsed)
            {
                perfectUsed = true; Evaded = b.Tick; Rival = foe ?? from; RivalIsBoss = foe != null; immune = 34; Ink = GameData.Ticks(r.inkMs + Build.InkMs); CounterYaw = YawOf(Rival - Pos);
                b.Emit(EventKind.PerfectDodge, Pigment.K, dodgeFrom, (Rival - Pos).normalized);
                return false;
            }
            if (Immune) return false;
            bool heavy = dmg >= 90; Hp -= dmg; Mercy = GameData.Ticks(heavy ? r.mercyHeavyMs : r.mercyMs);
            var dir = Pos - from; dir.y = 0; dir = dir.sqrMagnitude > .01f ? dir.normalized : -Forward;
            b.Emit(EventKind.HeroHurt, Pigment.None, Pos, dir, size: dmg);
            if (Hp <= 0) { Hp = 0; Vel = Vector3.zero; Divine = 0; To(HeroMode.Dead); b.Emit(EventKind.HeroDead, Pigment.None, Pos); return true; }
            if (heavy || (Mode != HeroMode.Strike && Mode != HeroMode.Surf)) { Vel = dir * (heavy ? 13 : 5); To(HeroMode.Hurt); }
            return true;
        }

        void Revive(Battle b)
        {
            Hp = MaxHp; immune = 120; To(HeroMode.Free); b.Emit(EventKind.HeroRevive, Pigment.W, Pos);
        }

        public void Heal(float hp) { if (Mode != HeroMode.Dead) Hp = Mathf.Min(MaxHp, Hp + hp); }
        /// <summary>A soldier painted white gives a little life back when it bursts.</summary>
        public void Mend(float hp, Vector3 at, Battle b) { if (Mode == HeroMode.Dead || Hp >= MaxHp) return; Heal(hp); b.Emit(EventKind.Mend, Pigment.W, at, size: hp); }
        public void Refresh() { Dodges = r.dodges; refill = 0; }

        public void Take(string card) { float before = MaxHp; Build.Take(card); Hp += MaxHp - before; }

        /// <summary>The last stroke against a boss: a white strike in the chosen colour that cannot be interrupted.</summary>
        public void Finish(Pigment p, Vector3 towards, Battle b)
        {
            Grounded = true; Pos.y = 0; Vel = Vector3.zero; if (towards.sqrMagnitude > .1f) Yaw = YawOf(towards); Mode = HeroMode.Free; var i = default(InputFrame); float yaw = Yaw; Begin(data.Strikes["WB"], Pigment.W, p, false, i, b); Yaw = yaw; immune = 240;
        }
    }
}
