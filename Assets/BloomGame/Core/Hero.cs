using UnityEngine;

namespace BloomGame.Core
{
    public enum HeroMode : byte { Free, Dodge, Surf, Strike, Hurt, Dead }

    /// <summary>Sumi: movement, combos, pigments and resources at 60 ticks per second.</summary>
    public sealed class Hero
    {
        enum Want : byte { None, R, Y, B, Jump, Dodge }

        public Vector3 Pos, Vel;
        public float Yaw, Hp;
        public bool Grounded = true;
        public HeroMode Mode;
        public int ModeT, White, Ink, Divine, Dodges, Sprint;

        // current strike
        public StrikeDef Strike;
        public Pigment Base, Shown;
        public int StrikeT, StrikeId, HitsThisStrike;
        public bool Primary, Surfed, Leapt;      // Leapt: this stroke began in the air
        public Vector3 Origin;
        public float StrikeYaw, Reach, Damage, Width, Poise;
        public int Pulses, Evaded = -1;          // Evaded: the tick of the last perfect dodge
        public Effect Effect; public StyleDef Style; public bool Finisher;
        public float MaxHp => r.hp;
        public int S, R;                         // start-up and recovery of this strike in ticks, with buffs
        public bool Crit;

        /// <summary>How close she is to becoming the Goddess, 0 to 1. It only rises while many colours of ink work in her at the same time, and it runs out again when they do not.</summary>
        public float Grace { get; private set; }
        /// <summary>The Goddess would answer now. A little may run out again before the chance is gone.</summary>
        public bool Ripe { get; private set; }
        /// <summary>She has met the Goddess. Before that nothing gathers.</summary>
        public bool Blessed;

        /// <summary>Ticks left of what each colour of ink gives her.</summary>
        public readonly int[] Buff = new int[Pigments.Count];
        public bool Buffed(Pigment p) => Buff[(int)p] > 0;
        /// <summary>How many strokes of a phrase mix: 1 with primaries only, 2 once secondary colours are learned, 3 with tertiary ones.</summary>
        public int Tier = 3;
        /// <summary>The primaries in her brush, as bits (red 1, yellow 2, blue 4). Without its pigment a stroke is dry: it moves like any other and leaves nothing. Grip: the ones she can hold for a heavy stroke.</summary>
        public int Palette = 7, Grip = 1;
        static bool In(int set, Pigment c) => (set >> c.Digit() - 1 & 1) != 0;

        // counter: after a perfect dodge the next strike is black and goes where the player points, or back at the attacker
        public Vector3 Rival; public bool RivalIsBoss; public float CounterYaw; public int KillsThisStrike; public bool Countering => Mode == HeroMode.Strike && Shown == Pigment.K; float lunge;

        readonly HeroRules r;
        readonly GameData data;
        int phrase, next, phraseExpire, wet; Pigment last, lastShown;
        Pigment h1, h2; int harmonyExpire;      // the last two buttons that landed, for a white charge
        Want want; int wantT;
        bool ghost; int primaries, pure;
        int immune, refill, coyote, holdT, aloft, waste; bool crashed, airDodge, perfectUsed, counted, timely, repaid;      // waste: ticks in which the last wasted dodge still dulls the next. timely: this dodge gets away from something. repaid: it has given itself back
        Vector3 dodgeDir, dodgeFrom, carry;

        public Hero(GameData d) { data = d; r = d.Hero; Hp = r.hp; Dodges = r.dodges; Grip = d.Gift.Hold; }

        public Vector3 Forward => Dir(Yaw);
        public static Vector3 Dir(float yaw) => new(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        public bool IsDivine => Divine > 0; int before;      // the count of beaten soldiers when she became the Goddess
        /// <summary>The colours pressed so far, at most three, as in Pigments.Phrase.</summary>
        public int Phrase => phraseExpire > 0 ? phrase : 0;
        /// <summary>The colour that still drips from the brush. It stays longer than the memory for mixtures.</summary>
        public Pigment LastPigment => wet > 0 ? lastShown : Pigment.None;
        /// <summary>How much longer the brush remembers its colours, 1 to 0.</summary>
        public float Memory => phraseExpire / (float)GameData.Ticks(r.memoryMs);
        int Follow(Pigment c) => (Phrase >= 16 ? 0 : Phrase) * 4 + c.Digit();
        /// <summary>The strike a phrase gives. Strokes that cannot mix yet keep their place but stay pure: R then Y is the second yellow stroke.</summary>
        StrikeDef Technique(int p) { int n = Pigments.Strokes(p); return data.Phrases[n <= Tier ? p : p % 4 * (n == 2 ? 5 : 21)]; }
        /// <summary>Two strokes are written and the brush has rested for a moment: the third becomes a finisher of its own, if she knows how.</summary>
        public bool Poised => data.Gift.Breath > 0 && Grounded && Pigments.Strokes(Phrase) == 2 && Pause >= GameData.Ticks(r.pauseMs) && Pause <= GameData.Ticks(r.pauseEndMs);
        int Pause => GameData.Ticks(r.memoryMs) - phraseExpire;
        /// <summary>Two strokes are written and a white charge waits: the third comes out white, whatever its colour.</summary>
        public bool Whitens => White > 0 && Ink == 0 && Divine == 0 && Grounded && Pigments.Strokes(Phrase) == 2;
        /// <summary>The colour the next stroke would have.</summary>
        public Pigment Preview(Pigment c) => Whitens ? Pigment.W : Technique(Follow(c)).Pigment;
        Pigment Wanted => Pigments.Primaries[(int)want - 1];
        public bool Active => Mode == HeroMode.Strike && StrikeT >= S && StrikeT < S + Strike.A;
        public float Progress => Strike == null ? 0 : Mathf.Clamp01((StrikeT - S + 1f) / Strike.A);
        /// <summary>Where attacks look for her. Early in a dodge that is the spot she just left, so a well-timed dodge always counts.</summary>
        public Vector3 Shadow => Mode == HeroMode.Dodge && ModeT <= PerfectTicks && !perfectUsed ? dodgeFrom : Pos;
        /// <summary>This dodge came right after a wasted one: it answers nothing and protects only for a moment.</summary>
        public bool Dull { get; private set; }
        /// <summary>Ticks in which she slides on after a wasted dodge and can neither dodge nor jump.</summary>
        public int Skid { get; private set; }
        /// <summary>The next dodge would answer a blow.</summary>
        public bool Sharp => waste == 0 && Skid == 0 && Dodges > 0;
        /// <summary>For her first lesson: a dodge too early costs nothing yet.</summary>
        public void Forgive() { waste = Skid = 0; Dodges = Mathf.Max(Dodges, 1); }
        /// <summary>How much of all healing reaches her.</summary>
        public float Draught = 1;
        public int PerfectTicks => Dull ? 0 : GameData.Ticks(r.perfectMs + (Buffed(Pigment.I) ? data.Buff.windowMs : 0));
        public Vector3 Left => dodgeFrom;      // where the last dodge began
        public bool Dodging => Mode == HeroMode.Dodge && ModeT < GameData.Ticks(Dull ? r.dullMs : r.immuneMs);
        public bool Immune => immune > 0 || Mercy > 0 || Dodging || (Mode == HeroMode.Strike && Strike.immune);
        /// <summary>Ticks left in which nothing can hurt her after a hit.</summary>
        public int Mercy { get; private set; }
        public int Safe => Mathf.Max(immune, Mercy);
        /// <summary>How many strokes came before this one in the same jump.</summary>
        public int Climb { get; private set; }

        public void Step(in InputFrame i, Battle b)
        {
            Tick(i, b); if (Ink > 0) CounterYaw = b.CounterAim(this, i.Move, out _);
            if (Mode == HeroMode.Dead) { Move(Vector3.zero, b); if (++ModeT > 150 && b.Rank < 0) Revive(b); return; }
            Buffer(i);

            if (i.Goddess && Ripe && Divine == 0 && Grounded)
            {
                Grace = 0; Ripe = false; Divine = GameData.Ticks(r.goddessMs); Heal(MaxHp * r.goddessHeal); before = b.Kills;
                Begin(data.Strikes["Ascend"], Pigment.W, Pigment.W, false, i, b);
                b.Emit(EventKind.Ascend, Pigment.W, Pos);
            }
            else if (want == Want.Dodge && CanDodge(b)) StartDodge(i, b);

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
            for (int k = 1; k < Buff.Length; k++) if (Buff[k] > 0) Buff[k]--;
            if (Buffed(Pigment.G) && b.Tick % 12 == 0) Heal(data.Buff.regen / 5);
            if (Mode != HeroMode.Strike || StrikeT > S + Strike.A)
            {
                if (wet > 0) wet--; if (phraseExpire > 0) { bool was = Poised; phraseExpire--; if (Poised && !was) b.Emit(EventKind.Poised, LastPigment, Pos); }
                if (harmonyExpire > 0 && --harmonyExpire == 0) h1 = h2 = Pigment.None;
            }
            if (immune > 0) immune--; if (Mercy > 0) Mercy--;
            if (Ink > 0) Ink--;
            Kindle(b); if (Divine > 0 && --Divine == 0) { b.Emit(EventKind.Descend, Pigment.W, Pos, size: 13, count: b.Kills - before); b.Farewell(Pos); }
            if (waste > 0) waste--; if (Skid > 0) Skid--;
            if (Mode != HeroMode.Dodge && waste == 0 && Dodges < r.dodges && ++refill >= GameData.Ticks(r.refillMs)) { Dodges++; refill = 0; }
            if (wantT > 0 && --wantT == 0) want = Want.None;
            coyote = Grounded ? 5 : Mathf.Max(0, coyote - 1);
        }

        /// <summary>Colours of ink that work in her right now.</summary>
        public int Colours { get { int n = 0; foreach (int x in Buff) if (x > 0) n++; return n; } }

        void Kindle(Battle b)
        {
            if (!Blessed || IsDivine) { Grace = 0; Ripe = false; return; } int over = Colours - r.graceColours; Grace = Mathf.Clamp01(Grace + (over >= 0 ? (1 + over * .25f) / GameData.Ticks(r.graceMs) : -1f / GameData.Ticks(r.graceLossMs)));
            if (Grace >= 1 && !Ripe) { Ripe = true; b.Emit(EventKind.Ripe, Pigment.W, Pos); } else if (Grace < .75f) Ripe = false;
        }

        /// <summary>Something great has happened, and the Goddess is a step closer.</summary>
        public void Kindled(float by) { if (Blessed && !IsDivine) Grace = Mathf.Min(1, Grace + by); }

        /// <summary>For lessons and automated players: she may become the Goddess now.</summary>
        public void Ripen() { Blessed = Ripe = true; Grace = 1; }

        void Buffer(in InputFrame i)
        {
            var w = i.Dodge ? Want.Dodge : i.Jump ? Want.Jump : i.R ? Want.R : i.Y ? Want.Y : i.B ? Want.B : Want.None;
            if (w == Want.None) return;
            want = w; wantT = GameData.Ticks(r.bufferMs);
        }

        void To(HeroMode m) { Mode = m; ModeT = 0; }
        void Used() { want = Want.None; wantT = 0; }
        bool WantsStrike => want is Want.R or Want.Y or Want.B;

        // ------------------------------------------------------------ movement
        void Free(in InputFrame i, Battle b)
        {
            if (want == Want.Jump && coyote > 0 && Skid == 0) { Jump(b, Vel); return; }
            if (WantsStrike && StartStrike(Wanted, i, b, false)) return;

            float m = Mathf.Min(1, i.Move.magnitude) * (Skid > 0 ? .25f : 1);
            Sprint = m > .8f && Grounded ? Sprint + 1 : 0;
            float speed = (Sprint > GameData.Ticks(r.sprintMs) ? r.sprint : r.run) * Haste;
            var flat = new Vector3(Vel.x, 0, Vel.z);
            var goal = i.Move * speed;
            float rate = (m > .1f ? r.accel : r.brake) * (Grounded ? 1 : .35f) / 60;
            flat = Vector3.MoveTowards(flat, goal, rate);
            if (m > .1f) Yaw = Mathf.MoveTowardsAngle(Yaw, YawOf(i.Move), r.turn / 60);
            Move(flat, b);
        }

        float Haste => Buffed(Pigment.A) ? data.Buff.move : 1;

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
                if (!Grounded) { Grounded = true; airDodge = crashed = false; aloft = 0; b.Emit(EventKind.Land, Pigment.None, Pos, size: -vy); }
                Pos.y = 0; Vel.y = 0;
            }
        }

        /// <summary>Upward speed while a dodge or a stroke holds her in the air. A jump slows down as always; only then does she hang, at floor.</summary>
        float Hang(float floor) => Mathf.Max(floor, Vel.y - r.gravity / 60);

        bool CanDodge(Battle b) => Mode != HeroMode.Hurt && Dodges > 0 && Skid == 0 && (Grounded || !airDodge) && !(Mode == HeroMode.Dodge && Grounded && b.Deep(Pos))
            && !(Mode == HeroMode.Strike && Strike.immune && StrikeT < S + Strike.A) && !(Mode == HeroMode.Dodge && (ModeT < 10 || !timely && !repaid));

        void StartDodge(in InputFrame i, Battle b)
        {
            Used(); Dodges--; refill = 0; perfectUsed = repaid = false; Dull = waste > 0; timely = b.Pressed; waste = timely ? 0 : GameData.Ticks(r.wasteMs);
            if (!Grounded) airDodge = true;
            dodgeFrom = Pos; dodgeDir = i.Move.sqrMagnitude > .04f ? i.Move.normalized : Forward;
            Yaw = YawOf(dodgeDir); To(HeroMode.Dodge);
            b.Emit(EventKind.Dodge, LastPigment, Pos, dodgeDir);
        }

        void Dodge(in InputFrame i, Battle b)
        {
            int n = GameData.Ticks(r.dodgeMs);
            float t = (float)ModeT / n;
            if (WantsStrike && (ModeT > 7 || perfectUsed) && StartStrike(Wanted, i, b, false)) return;
            Vel.y = Grounded ? 0 : Hang(0);
            Move(dodgeDir * (r.dodge * 60 / n * (1.6f - 1.2f * t)), b, false);
            if (ModeT < n) return;
            if (Grounded && i.HoldDodge) { Ride(b); return; }
            To(HeroMode.Free); if (timely || repaid || !Grounded || !b.Tense) return; Skid = GameData.Ticks(r.skidMs); b.Emit(EventKind.Stumble, LastPigment, Pos, dodgeDir);
        }

        /// <summary>A dodge that got her out of something costs nothing and leaves the next one sharp.</summary>
        public void Refund() { waste = 0; if (repaid && Mode == HeroMode.Dodge) return; repaid = true; Dodges = Mathf.Min(r.dodges, Dodges + 1); }

        public void Ride(Battle b) { if (Mode == HeroMode.Dodge) Refund(); To(HeroMode.Surf); b.Emit(EventKind.SurfStart, LastPigment, Pos, Forward); }
        /// <summary>Too far out over deep water: it pulls her down.</summary>
        public void Sink() { Vel = new Vector3(Vel.x * .9f, Mathf.Min(Vel.y, -14), Vel.z * .9f); if (Mode is HeroMode.Dodge or HeroMode.Strike) To(HeroMode.Free); }

        void Surf(in InputFrame i, Battle b)
        {
            if (i.Move.sqrMagnitude > .04f) Yaw = Mathf.MoveTowardsAngle(Yaw, YawOf(i.Move), r.surfTurn / 60);
            if (want == Want.Jump) { b.Emit(EventKind.SurfEnd, LastPigment, Pos); Jump(b, Forward * (r.surf * Haste)); return; }
            if (WantsStrike && StartStrike(Wanted, i, b, true)) { b.Emit(EventKind.SurfEnd, LastPigment, Pos); return; }
            Move(Vector3.MoveTowards(new Vector3(Vel.x, 0, Vel.z), Forward * (r.surf * Haste), 1.6f), b);
            b.SurfThrough(this);
            if (i.HoldDodge) return;
            b.Emit(EventKind.SurfEnd, LastPigment, Pos); To(HeroMode.Free);
        }

        // ------------------------------------------------------------ strikes
        bool StartStrike(Pigment c, in InputFrame i, Battle b, bool surfed)
        {
            StrikeDef d; Pigment shown; bool dry = !In(Palette, c), black = !dry && Ink > 0, white = !dry && Whitens, air = !Grounded && !black, primary = false; 
            if (air) { if (crashed || aloft > data.Gift.Wings) return false; Climb = aloft++; crashed = c == Pigment.R; } else Climb = 0;      // red falls on whoever is below and ends the flight
            next = Follow(c); var technique = Technique(next);
            if (dry) { d = air ? data.Strikes["Air" + c] : technique; shown = Pigment.None; }
            else if (white) { White--; h1 = h2 = Pigment.None; harmonyExpire = 0; Heal(r.dawn); d = data.Strikes["W" + c]; shown = Pigment.W; }
            else if (black) { Ink = 0; d = data.Strikes["K" + c]; shown = Pigment.K; }
            else
            {
                primary = true; d = technique; shown = d.Pigment;
                if (air) d = data.Strikes[(Climb == 2 && c != Pigment.R ? "Fall" : "Air") + c];
                else if (Mode is HeroMode.Dodge or HeroMode.Surf && In(data.Gift.Dash, c)) { next = c.Digit(); d = data.Strikes["Dash" + c]; shown = c; }
                else if (Poised) d = data.Strikes["Rest" + c];
            }
            Begin(d, c, shown, primary, i, b, surfed); if (dry) Damage = Poise = 0; else if (d.id == "AirR") { float rise = r.climb * Climb; Damage *= 1 + rise; Poise *= 1 + rise; Reach *= 1 + rise * .4f; }
            return true;
        }

        void Begin(StrikeDef d, Pigment c, Pigment shown, bool primary, in InputFrame i, Battle b, bool surfed = false)
        {
            Used(); Strike = d; Base = c; Shown = shown; Primary = primary; Surfed = surfed; Leapt = !Grounded; StrikeT = 0; HitsThisStrike = KillsThisStrike = 0; counted = false; holdT = 0; Sprint = 0;
            StrikeId = b.NextId(); var buff = data.Buff; S = Mathf.Max(3, Mathf.RoundToInt(d.S * (Buffed(Pigment.Y) ? buff.speed : 1))); R = Mathf.RoundToInt(d.R * (Buffed(Pigment.Y) ? buff.speed : 1) * (Buffed(Pigment.B) ? buff.recovery : 1)); if (b.Wild) { S = Mathf.Max(3, Mathf.RoundToInt(S * .7f)); R = Mathf.RoundToInt(R * .55f); }
            int stroke = Pigments.Strokes(next); bool written = primary && d == Technique(next); Finisher = primary && (written ? stroke == 3 : d.id.StartsWith("Fall") || d.id.StartsWith("Rest")); Style = written ? data.Gift.For(c, stroke) : null; float grow = (IsDivine ? r.goddessReach : 1) * (Buffed(Pigment.O) ? buff.reach : 1) * (b.Wild ? 1.15f : 1);
            Reach = d.reach * grow * (Style?.reach ?? 1) * data.Gift.Reach[(int)shown];
            Width = d.width * grow * (Style?.width ?? 1);
            Damage = d.damage * (IsDivine ? r.goddessDamage : 1) * (Style?.damage ?? 1) * data.Gift.Damage[(int)shown] * (shown == Pigment.K && Buffed(Pigment.K) ? buff.counter : 1) * (Buffed(Pigment.R) ? buff.damage : 1);
            Crit = Buffed(Pigment.P) && b.Rng.Value < buff.crit; if (Crit) Damage *= buff.critDamage;
            Poise = d.poise * (Style?.poise ?? 1); Pulses = Style is { pulses: > 0 } ? Style.pulses : d.pulses; Effect = Style != null && Style.effect != "" ? (Effect)System.Enum.Parse(typeof(Effect), Style.effect, true) : d.Effect;
            if (primary) { primaries++; ghost = data.Gift.Ghost > 0 && primaries % data.Gift.Ghost == 0 || Buffed(Pigment.M) && primaries % buff.phantom == 0; }
            Yaw = b.Aim(Pos, i.Move.sqrMagnitude > .06f ? YawOf(i.Move) : Yaw, i.Move.sqrMagnitude > .06f ? 16 : 70, Reach + 1.5f);
            carry = new Vector3(Vel.x, 0, Vel.z) * .25f; lunge = 0;
            if (shown == Pigment.K) { Yaw = b.CounterAim(this, i.Move, out float gap); lunge = Mathf.Clamp(gap - Reach * .4f, 0, r.counterDash); immune = Mathf.Max(immune, S + d.A + 12); b.Emit(EventKind.Counter, c, Pos, Forward, size: lunge); }
            To(HeroMode.Strike);
            b.Emit(EventKind.StrikeStart, shown, Pos, Forward, this);
        }

        void Striking(in InputFrame i, Battle b)
        {
            var d = Strike;
            holdT = i.Held(Base) ? holdT + 1 : -999;
            bool dive = d.id == "AirR";
            if (dive && !Grounded && StrikeT >= S - 1)
            {
                StrikeT = S - 1; Vel.y = -34; Move(Forward * 3, b, false);
                if (!Grounded) return;
            }
            if (want == Want.Jump && Grounded && !(Strike.immune && StrikeT < S + d.A)) { Jump(b, Vector3.zero); return; }      // what rolls along the ground does not wait for the end of a stroke
            StrikeT++;
            if (StrikeT == S)
            {
                Origin = Pos; StrikeYaw = Yaw;
                if (Primary || Strike.id[0] == 'W') { phrase = next; last = Base; lastShown = Shown; phraseExpire = GameData.Ticks(r.memoryMs); wet = GameData.Ticks(r.wetMs); }
                b.StrikeActive(this);
            }

            float move = d.move + (Surfed ? 3 : 0);
            var flat = Vector3.zero;
            if (Active) flat = Forward * (move * 60 / d.A);
            else if (StrikeT < S) { flat = lunge > 0 ? Forward * (lunge * 60 / (S - 1)) : carry; carry *= .85f; }
            bool held = !Grounded && StrikeT <= S + d.A; if (held) Vel.y = Shown == Pigment.K ? -Pos.y * 60 / Mathf.Max(1, S - StrikeT) : d.id switch { "AirB" => 0, "AirY" or "FallY" => Hang(1.5f), "FallB" => StrikeT < S ? Hang(0) : -Mathf.Max(8, Origin.y * 60 / d.A), _ => Hang(-2f) };      // a counter from the air dives at its target
            Move(flat, b, !held);
            if (Active) b.Sweep(this);

            int into = StrikeT - S - d.A;
            if (into < 0) return; if (into == 0 && KillsThisStrike >= 12) b.Emit(EventKind.Great, Shown, Pos + Forward * 2, count: KillsThisStrike);
            if (ghost && into == 0) { ghost = false; StrikeT = S - 1; StrikeId = b.NextId(); Primary = false; b.Emit(EventKind.Echo, Shown, Pos, Forward, this); return; }
            if (into >= R) { To(HeroMode.Free); return; }
            if (into < R * (1 - r.cancel)) return;
            if (Primary && In(Grip, Base) && holdT >= GameData.Ticks(r.holdMs) && Grounded) { Begin(data.Strikes["H" + Base], Base, Base, false, i, b); return; }
            if (WantsStrike) StartStrike(Wanted, i, b, false);
            else if (want == Want.Jump && Grounded) Jump(b, Vector3.zero);
            else if (into > R * .75f && i.Move.sqrMagnitude > .25f) To(HeroMode.Free);
        }

        /// <summary>Called on the first contact of a stroke that belongs to a phrase. Three different colours in a row earn a white charge, which the end of a later phrase spends.</summary>
        public void Connected(Battle b)
        {
            if (!Primary || counted) return;
            counted = true;
            var c = Base;
            if (data.Gift.Pure > 0 && Finisher) { pure = Shown == c ? pure + 1 : 0; if (pure >= data.Gift.Pure) { pure = 0; Charge(b); } }
            if (h1 != Pigment.None && h2 != Pigment.None && h1 != h2 && c != h1 && c != h2)
            {
                h1 = h2 = Pigment.None; harmonyExpire = 0;
                Charge(b); return;
            }
            h1 = h2; h2 = c; harmonyExpire = GameData.Ticks(r.memoryMs);
        }

        void Charge(Battle b) { if (White < r.whiteMax && !IsDivine) { White++; b.Emit(EventKind.WhiteGained, Pigment.W, Pos); } }

        // ------------------------------------------------------------ being hit
        /// <summary>From is where the blow lands from, foe who struck it when that is somewhere else.</summary>
        public bool TakeHit(float dmg, Vector3 from, Battle b, Vector3? foe = null, Blow blow = Blow.Plain)
        {
            if (Mode == HeroMode.Dead) return false;
            if (Mode == HeroMode.Dodge && blow != Blow.Sweep && ModeT <= PerfectTicks && !perfectUsed)
            {
                perfectUsed = true; Refund(); Evaded = b.Tick; immune = blow == Blow.Plain ? 34 : 22; var back = ((foe ?? from) - Pos).normalized; if (blow == Blow.Plain) { Rival = foe ?? from; RivalIsBoss = foe != null; Ink = GameData.Ticks(r.inkMs); CounterYaw = YawOf(Rival - Pos); }
                b.Emit(EventKind.PerfectDodge, Pigment.K, dodgeFrom, back, count: blow == Blow.Plain ? 0 : 1);
                return false;
            }
            if (Dodging && blow != Blow.Sweep) { Refund(); return false; } if (immune > 0 || Mercy > 0 || Mode == HeroMode.Strike && Strike.immune) return false; Wound(dmg, from, b, blow == Blow.Plain ? 0 : blow == Blow.Heavy ? 2 : 3); return true;
        }

        /// <summary>A blow nothing protects from: a guardian strikes back.</summary>
        public void Suffer(float dmg, Vector3 from, Battle b) { if (Mode == HeroMode.Dead) return; Ink = immune = 0; Wound(dmg, from, b, 1); }

        void Wound(float dmg, Vector3 from, Battle b, int what)
        {
            if (IsDivine) dmg *= r.goddessGuard; bool heavy = (dmg >= 90 || what == 1) && !IsDivine; if (!heavy && Buffed(Pigment.T)) { Buff[(int)Pigment.T] = 0; immune = 30; b.Emit(EventKind.Shield, Pigment.T, Pos, (from - Pos).normalized); return; }
            Hp -= dmg; Mercy = GameData.Ticks(heavy ? r.mercyHeavyMs : r.mercyMs);
            var dir = Pos - from; dir.y = 0; dir = dir.sqrMagnitude > .01f ? dir.normalized : -Forward;
            Grace = Mathf.Max(0, Grace - r.graceWound); b.Emit(EventKind.HeroHurt, Pigment.None, Pos, dir, size: dmg, count: what);
            if (Hp <= 0) { Hp = 0; Vel = Vector3.zero; Divine = 0; To(HeroMode.Dead); b.Emit(EventKind.HeroDead, Pigment.None, Pos); return; }
            if (heavy || (Mode != HeroMode.Strike && Mode != HeroMode.Surf && !IsDivine)) { Vel = dir * (heavy ? 13 : 5); To(HeroMode.Hurt); }
        }

        void Revive(Battle b)
        {
            Hp = MaxHp; immune = 120; To(HeroMode.Free); b.Emit(EventKind.HeroRevive, Pigment.W, Pos);
        }

        /// <summary>Whole: a gift that nothing makes smaller.</summary>
        public void Heal(float hp, bool whole = false) { if (Mode != HeroMode.Dead) Hp = Mathf.Min(MaxHp, Hp + hp * (whole ? 1 : Draught)); }
        /// <summary>A soldier painted white gives a little life back when it bursts.</summary>
        public void Mend(float hp, Vector3 at, Battle b, bool whole = false) { if (Mode == HeroMode.Dead || Hp >= MaxHp || hp <= 0) return; if (!whole) hp *= Draught; Heal(hp, true); b.Emit(EventKind.Mend, Pigment.W, at, size: hp); }
        /// <summary>The ink of a beaten soldier reaches her: five more seconds of what its colour gives.</summary>
        public void Soak(Pigment p) { if (p is not (Pigment.None or Pigment.W)) Buff[(int)p] = GameData.Ticks(data.Buff.ms); }
        /// <summary>Stands still, whatever she was doing.</summary>
        public void Rest() { Vel = Vector3.zero; Pos.y = 0; Grounded = true; Sprint = 0; Used(); if (Mode != HeroMode.Dead) To(HeroMode.Free); }
        public void Refresh() { Dodges = r.dodges; refill = 0; }

        /// <summary>The last stroke against a guardian: nothing interrupts it, and she keeps its last pose. Carry: how many metres it takes her forward. Rest: ticks before she moves again.</summary>
        public void Finish(StrikeDef d, Pigment p, Vector3 towards, float carry, int rest, Battle b)
        {
            Rest(); if (Mode == HeroMode.Dead) To(HeroMode.Free); Yaw = YawOf(towards); d = d.Moving(carry); float yaw = Yaw; Begin(d, Pigment.R, p, false, default, b); Yaw = yaw; Crit = false; S = d.S; R = rest; immune = d.S + d.A + rest + 90;
        }
        /// <summary>Ticks from the beginning of a strike to the end of its swing.</summary>
        public int StrikeLands => S + Strike.A;
    }
}
