using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Stages a last stroke: a sky painted over in its colour with a sun behind the guardian, weather, and a few composed shots.</summary>
    public sealed class LastView
    {
        readonly ParticleSystem petals, drops, flakes, lights; FinaleDef way; Vector3 her, him; float line, size, t, landed, sky, side, owed; int shot; Color tint; Vector4 paper; Rng rng = new(17);
        public bool On => way != null; public float Amount = 1;

        public LastView(ArtCatalog a)
        {
            petals = Make("Last petals", a.petal, false, .7f); drops = Make("Last rain", a.drop, true, 0); flakes = Make("Last flakes", a.drop, false, .5f); var m = new Material(a.light); m.SetFloat("_Kind", 4); lights = Make("Last lights", m, false, .35f); Clear();
        }

        static ParticleSystem Make(string name, Material mat, bool stretch, float noise)
        {
            var ps = new GameObject(name).AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 1600; m.playOnAwake = false; m.loop = true; var e = ps.emission; e.enabled = false;
            var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(1, .75f), new GradientAlphaKey(0, 1) }); c.color = g;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.maxParticleSize = .12f; if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1; } if (noise > 0) { var n = ps.noise; n.enabled = true; n.strength = noise; n.frequency = .35f; }
            if (name.EndsWith("petals")) { var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-3, 3); } ps.Play(); return ps;
        }

        public void Clear() { if (On) Shader.SetGlobalVector("_BloomPaper", paper); way = null; sky = 0; Shader.SetGlobalVector("_BloomLast", Vector4.zero); Shader.SetGlobalFloat("_BloomLastNight", 0); foreach (var p in new[] { petals, drops, flakes, lights }) p.Clear(); }

        /// <summary>Towards: from her to the guardian. Turned: from which side it can be seen best, 1 or -1.</summary>
        public void Begin(FinaleDef w, Vector3 guardian, Vector3 towards, float large, Pigment p, float turned)
        {
            Clear(); way = w; him = guardian; him.y = 0; line = Hero.YawOf(towards); her = him - Hero.Dir(line) * large; size = large; side = turned; t = 0; landed = -1; shot = -1; owed = 0; tint = Look.Of(p); paper = Shader.GetGlobalVector("_BloomPaper");
        }
        public void Land() => landed = 0;

        /// <summary>Places the camera. Pos: where she is now.</summary>
        public void Film(CameraRig rig, Vector3 pos, float dt)
        {
            int k = 0; while (k + 1 < way.shots.Length && way.shots[k + 1].at <= t) k++; var s = way.shots[k]; float scale = Mathf.Lerp(1, size / 5.6f, .8f), yaw = line + s.yaw * side; var at = Vector3.Lerp(pos, him, s.on); at.y = pos.y * (1 - s.on) * .6f + s.high * Mathf.Lerp(1, scale, s.on);
            bool cut = k != shot && s.glide <= 0; shot = k; var d = him - (at - Quaternion.Euler(s.pitch, yaw, 0) * Vector3.forward * s.far * scale); d.y = 0; d = d.sqrMagnitude > .01f ? d.normalized : Hero.Dir(yaw); if (Vector3.Dot(d, Hero.Dir(yaw)) < .3f) d = Hero.Dir(yaw); d = (d + Vector3.up * way.rise).normalized; sun = cut ? d : Vector3.Slerp(sun, d, 1 - Mathf.Exp(-dt * 1.6f)); if (cut) rig.Cut(at, yaw, s.pitch, s.far * scale);
            else rig.Cinema(at, yaw + (s.glide > 0 ? 0 : (t - s.at) * 3 * side), s.pitch, s.far * scale, s.glide > 0 ? s.glide : 2, dt);
        }
        Vector3 sun = Vector3.forward;

        /// <summary>Over: the rules have let her go, and the sky clears again.</summary>
        public void Update(float dt, bool over)
        {
            if (!On || dt <= 0) return; t += dt; if (landed >= 0) landed += dt; float goal = over ? 0 : landed < 0 ? Mathf.Clamp01(t * .5f) * .34f : 1; sky = Mathf.MoveTowards(sky, goal, dt * (over ? .8f : landed < 0 ? .5f : 1.7f)); if (over && sky <= 0) { Clear(); return; }
            var c = tint.linear; Shader.SetGlobalVector("_BloomLast", new Vector4(c.r, c.g, c.b, sky)); Shader.SetGlobalVector("_BloomLastSun", new Vector4(sun.x, sun.y, sun.z, way.sun * Mathf.SmoothStep(.6f, 1, sky))); float night = way.dark * Mathf.SmoothStep(.1f, 1, sky); Shader.SetGlobalFloat("_BloomLastNight", night); Shader.SetGlobalVector("_BloomPaper", Vector4.Lerp(Vector4.Lerp(paper, c, .30f * sky), (Vector4)(c * .20f) + new Vector4(.012f, .012f, .022f, 0), night)); if (!over) Weather(dt);
        }

        void Weather(float dt)
        {
            float burst = landed is >= 0 and < .25f ? 5 : landed >= 0 ? 1.5f : .6f, rate = way.weather switch { "rain" => 420, "snow" => 90, "maple" => 70, "petal" => 80, "spark" => 46, "lantern" => 15, "spray" => 90, _ => 34 }; owed += rate * burst * Amount * dt; var mid = Vector3.Lerp(her, him, .6f); var wind = Hero.Dir(line + 90 * side);
            for (; owed >= 1; owed--)
            {
                Vector3 In(float wide, float low, float high) => mid + new Vector3(rng.Range(-wide, wide), rng.Range(low, high), rng.Range(-wide, wide)); var e = new ParticleSystem.EmitParams { rotation = rng.Range(0f, 360f) };
                switch (way.weather)
                {
                    case "maple": e.position = In(15, .2f, 7) - wind * 7; e.velocity = wind * rng.Range(5f, 10f) + Vector3.up * rng.Range(-.8f, .8f); e.startSize = rng.Range(.13f, .30f); e.startLifetime = rng.Range(1.6f, 3); e.startColor = Color.Lerp(Color.Lerp(tint, Look.Of(rng.Value < .5f ? Pigment.V : Pigment.A), rng.Value * .6f), Look.Ink, rng.Value * .2f); petals.Emit(e, 1); break;
                    case "petal": e.position = In(9, 0, 3); e.velocity = Vector3.Cross(Vector3.up, e.position - him).normalized * rng.Range(1.5f, 3.5f) + Vector3.up * rng.Range(.6f, 2.2f); e.startSize = rng.Range(.10f, .22f); e.startLifetime = rng.Range(2f, 4); e.startColor = Color.Lerp(tint, Color.white, rng.Range(.2f, .85f)); petals.Emit(e, 1); break;
                    case "rain": e.position = In(17, 9, 15); e.velocity = Vector3.down * rng.Range(24f, 32f) + wind * 3; e.startSize = rng.Range(.015f, .035f); e.startLifetime = .55f; e.startColor = Color.Lerp(Color.Lerp(tint, Color.white, .55f), Look.Ink, rng.Value < .3f ? .8f : 0); drops.Emit(e, 1); break;
                    case "spray": e.position = him + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(1f, size * 1.2f); e.velocity = Vector3.up * rng.Range(5f, 13f) + wind * rng.Range(-3f, 5f); e.startSize = rng.Range(.04f, .13f); e.startLifetime = rng.Range(.6f, 1.2f); e.startColor = Color.Lerp(tint, Color.white, rng.Value * .8f); drops.Emit(e, 1); break;
                    case "snow": e.position = In(15, 1, 10); e.velocity = Vector3.down * rng.Range(.6f, 1.3f) + wind * .4f; e.startSize = rng.Range(.04f, .12f); e.startLifetime = rng.Range(3f, 6); e.startColor = Color.Lerp(Color.white, tint, rng.Value * .25f); flakes.Emit(e, 1); break;
                    case "spark": e.position = In(9, .2f, 5); e.velocity = new Vector3(rng.Range(-1f, 1f), rng.Range(-.2f, 1f), rng.Range(-1f, 1f)) * 7; e.startSize = rng.Range(.10f, .28f); e.startLifetime = rng.Range(.15f, .5f); e.startColor = Color.Lerp(tint, Color.white, .5f); lights.Emit(e, 1); break;
                    case "lantern": e.position = In(9, 0, 1.5f); e.velocity = Vector3.up * rng.Range(.9f, 1.8f); e.startSize = rng.Range(.55f, 1.15f); e.startLifetime = rng.Range(4f, 7); e.startColor = Color.Lerp(tint, new Color(1, .90f, .58f), rng.Range(.55f, .95f)); lights.Emit(e, 1); break;
                    default: e.position = In(12, 0, 4); e.velocity = Vector3.up * rng.Range(.2f, 1f) + wind * .8f; e.startSize = rng.Range(.04f, .10f); e.startLifetime = rng.Range(2f, 4); e.startColor = Color.Lerp(tint, new Color(1, .8f, .5f), rng.Value * .5f); flakes.Emit(e, 1); break;
                }
            }
        }
    }
}
