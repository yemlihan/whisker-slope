using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using WhiskerSlope.Core;
using WhiskerSlope.Economy;
using WhiskerSlope.Track;

namespace WhiskerSlope.Gameplay
{
    /// Kinematic cat-on-tray controller. No Rigidbody, no physics: manual AABB queries against TrackGenerator.
    /// Ticked explicitly by GameFlow (does not run its own Update).
    public class PlayerController : MonoBehaviour
    {
        // ---- tuning ----
        public const float Gravity = 26f;
        public const float RampLaunchVy = 14f;
        public const float RampFlightSpeed = 26.5f;   // typical speed right after a ramp boost (used to place flight coins)
        public const float JumpVel = 9.5f;
        public const float RampVel = 12.5f;
        public const float SlideTime = 0.8f;
        public const float TurboTime = 2.5f;
        public const float TurboMult = 1.6f;
        public const float StandHeight = 1.3f;
        public const float SlideHeight = 0.5f;
        public const float HalfW = 0.5f;
        public const float HalfD = 0.6f;
        public const float AirChargePerSec = 0.12f;
        public const float CoinCharge = 0.05f;
        public const float SpeedRamp = 0.15f;      // +15% speed by the end of a level
        public const float MaxLateralSpeed = 11f;  // metres/second side to side
        public const float MaxLead = 1.4f;
        // momentum model: speed bleeds away, ramps give it back, running dry ends the run
        public const float Friction = 2.4f;        // m/s lost per second on the ground
        public const float SlopeGravity = 14f;     // m/s^2 gained per unit of downhill slope
        public const float AirFriction = 0.8f;     // much less while flying
        public const float RampBoost = 9f;         // m/s added by a ramp launch
        public const float MaxSpeed = 28f;
        public const float StopSpeed = 4f;         // below this (after the grace period) the cat stalls
        public const float StallGrace = 5f;
        public const float HitPenalty = 0.45f;     // fraction of speed lost when bumping into something
        public const float StartBoost = 1.3f;      // start speed = level base speed x this         // how far the finger target may lead the cat

        public event System.Action Crashed;
        public event System.Action Finished;

        public float X { get { return x; } }
        public float Y { get { return y; } }
        public float Z { get { return z; } }
        public float Speed { get { return speed; } }
        public bool TurboActive { get { return turboTimer > 0f; } }
        public float TurboCharge { get { return charge; } }
        public int RunCoins { get { return pickups * coinValue; } }
        public int RunPickups { get { return pickups; } }
        public float AirTime { get { return airTotal; } }
        public const float AirCoinsPerSec = 10f;
        float airTotal, airNow;
        public bool HasShield { get { return shield; } }
        public bool IsCrashed { get { return crashed; } }
        public bool Stalled { get { return stalled; } }
        public bool IsFinished { get { return finished; } }
        public bool IsRunning { get { return running; } }
        public CatVisual Visual { get { return vis; } }

        TrackGenerator track;
        LevelData lv;
        CatVisual vis;
        readonly List<Obstacle> hits = new List<Obstacle>(16);
        readonly List<Obstacle> nearHits = new List<Obstacle>(16);

        float x, y, z, vy, speed, targetX, xVel;
        float knockVx;
        string lastHitKey = "";
        bool grounded = true, running, crashed, finished, shield, queuedSlide, subscribed, stalled, dying;
        float runT, dieT, dieDecel, fricMul = 1f, powerMul = 1f;
        float stallWait, slideTimer, slideBlend, squash, invuln, turboTimer, charge, rampCd, jumpBuf, chainT;
        int rampChain;   // ramps launched in a row (each within ChainWindow s of the previous one)
        const float ChainWindow = 7f;
        float rollSm, yawSm, pitchSm, swipeIdle, crashT, crashSpin;
        int pickups, coinValue = 5;

        // input state
        bool havePointer, pointerBlocked;
        Vector2 lastPos;
        float anchorY, anchorX, anchorT;
        static readonly List<RaycastResult> uiHits = new List<RaycastResult>(8);

        public void Init(TrackGenerator t)
        {
            track = t;
            if (vis == null) vis = new CatVisual(transform);
            RefreshLook();
        }

        void OnDestroy()
        {
            if (subscribed && ServicesExt.Inventory != null) ServicesExt.Inventory.OnChanged -= RefreshLook;
        }

        void EnsureSubscribed()
        {
            if (!subscribed && ServicesExt.Inventory != null)
            {
                subscribed = true;
                ServicesExt.Inventory.OnChanged += RefreshLook;
                RefreshLook();
            }
        }

        public void RefreshLook()
        {
            if (vis == null) return;
            IInventory inv = ServicesExt.Inventory;
            vis.SetTray(inv != null ? inv.EquippedTray : "tray_silver");
            vis.SetCostume(inv != null ? inv.EquippedCostume : "");
        }

        // ---------- lifecycle ----------
        public void SetLevel(LevelData level) { lv = level; }

        public void ShowIdle()
        {
            running = false; crashed = false; finished = false;
            x = 0f; z = 0f; y = lv != null ? lv.SurfaceAt(0f) : 0f; vy = 0f; speed = 0f; targetX = 0f; xVel = 0f;
            grounded = true; shield = false; invuln = 0f; turboTimer = 0f; charge = 0f; stallWait = 0f;
            slideTimer = 0f; slideBlend = 0f; squash = 0f; swipeIdle = 0f;
            transform.position = new Vector3(0f, y, 0f);
            if (vis != null) { vis.ResetPose(); vis.SetShield(false); }
            EnsureSubscribed();
        }

        public void BeginRun(LevelData level, bool withShield)
        {
            lv = level;
            ShowIdle();
            running = true;
            shield = withShield;
            pickups = 0; airTotal = 0f; airNow = 0f; rampChain = 0; chainT = 0f;
            int cpp = Services.Config != null ? Services.Config.CoinsPerPickup : 5;
            coinValue = Mathf.Max(1, Mathf.RoundToInt((cpp > 0 ? cpp : 1) * WhiskerSlope.Economy.HomeUpgrades.IncomeMul));
            speed = level.baseSpeed * StartBoost + WhiskerSlope.Economy.HomeUpgrades.RocketSpeed;
            stalled = false; dying = false; knockVx = 0f; runT = 0f;
            ReadTray();
            havePointer = false;
            GameEvents.RaiseTurboCharge(0f);
            GameEvents.RaiseTurboActive(false);
            GameEvents.RaiseCoinCollected(0);
            ApplyTransform(0f);
        }

        /// Move back to newZ and become invulnerable for 2 s (continue after rewarded ad).
        public void Revive(float newZ)
        {
            crashed = false; finished = false; running = true;
            z = lv != null ? lv.SafeZ(newZ, 0f) : Mathf.Max(0f, newZ);
            y = lv != null ? lv.SurfaceAt(z) : 0f; vy = 0f; grounded = true; slideTimer = 0f; queuedSlide = false;
            speed = (lv != null ? lv.baseSpeed : 14f) * StartBoost;
            stalled = false; dying = false; knockVx = 0f; runT = 0f;
            invuln = 2f;
            crashSpin = 0f;
            if (vis != null) { vis.SetDizzy(false, 0f); vis.Root.localRotation = Quaternion.identity; }
            ApplyTransform(0f);
        }

        public void ActivateTurbo()
        {
            if (!running || crashed || finished || dying || turboTimer > 0f || charge < 0.999f) return;
            turboTimer = TurboTime;
            speed = Mathf.Max(speed + 8f, 16f);          // instant kick on top of the current speed
            SetCharge(0f);
            GameEvents.RaiseTurboActive(true);
        }

        void SetCharge(float v)
        {
            v = Mathf.Clamp01(v);
            if (Mathf.Abs(v - charge) < 0.0005f && v != 0f && v != 1f) return;
            if (v == charge) return;
            charge = v;
            GameEvents.RaiseTurboCharge(charge);
        }

        // ---------- idle (menu) ----------
        public void IdleTick(float dt)
        {
            EnsureSubscribed();
            swipeIdle += dt;
            if (vis == null) return;
            float bob = Mathf.Sin(swipeIdle * 2.2f);
            vis.Root.localScale = new Vector3(1f - bob * 0.015f, 1f + bob * 0.03f, 1f - bob * 0.015f);
            vis.Root.localRotation = Quaternion.Euler(0f, Mathf.Sin(swipeIdle * 0.6f) * 8f, 0f);
        }

        // ---------- main tick ----------
        public void Tick(float dt)
        {
            if (!running || lv == null) return;
            EnsureSubscribed();
            if (crashed) { CrashTick(dt); return; }
            if (finished) { FinishTick(dt); return; }

            ReadInput(dt);

            // speed
            runT += dt;
            // early levels are much more forgiving (friction eases in over the first 10 levels), later ones ramp up to the global-average runner difficulty
            float ease = lv.index < 10 ? Mathf.Lerp(0.5f, 1f, lv.index / 9f) : 1f + 0.015f * (lv.index - 10);
            float fr = (grounded ? Friction : AirFriction) * (1f + 0.08f * lv.difficulty) * fricMul * ease;
            if (dying)
            {
                // after a crash the cat can't recover: speed drains to zero in about 2.6 s, then the run ends
                dieT += dt;
                fr = Mathf.Max(fr, dieDecel * Mathf.Lerp(1.45f, 0.65f, Mathf.Clamp01(dieT / 2.6f)));   // brakes hard, then eases to a stop
            }
            if (turboTimer > 0f)
            {
                turboTimer -= dt;
                speed = Mathf.Max(speed + 26f * dt, 15f);   // turbo pushes hard and never lets speed drop below 15
                if (turboTimer <= 0f) { turboTimer = 0f; GameEvents.RaiseTurboActive(false); }
            }
            float slopeNow = lv.SlopeAt(z);
            float slopeAcc = grounded ? -slopeNow * SlopeGravity : 0f;      // downhill pulls, uphill drags
            // turbo stacks on top of the current speed (cap raised while it runs); afterwards the extra speed bleeds off smoothly
            float cap = turboTimer > 0f ? MaxSpeed * TurboMult : Mathf.Max(MaxSpeed, speed - 6f * dt);
            speed = Mathf.Clamp(speed + (slopeAcc - fr) * dt, 0f, cap);
            z += speed * dt;

            // lateral
            float half = lv.roadWidth * 0.5f - 0.5f;
            targetX = Mathf.Clamp(targetX, -half, half);
            targetX = Mathf.Clamp(targetX, x - MaxLead, x + MaxLead);   // target never runs far ahead of the cat
            if (Mathf.Abs(knockVx) > 0.05f) { targetX = x + knockVx * 0.14f; knockVx *= Mathf.Exp(-2.2f * dt); } else knockVx = 0f;
            float prevX = x;
            x = Mathf.SmoothDamp(x, targetX, ref xVel, 0.11f, MaxLateralSpeed, dt);
            x = Mathf.Clamp(x, -half, half);

            // vertical: the ground is the course profile, gaps are holes
            if (jumpBuf > 0f) jumpBuf -= dt;
            if (rampCd > 0f) rampCd -= dt;
            if (chainT > 0f) { chainT -= dt; if (chainT <= 0f) rampChain = 0; }
            float gnd = lv.GroundAt(z);
            bool inVoid = gnd <= LevelData.Void + 1f;
            if (grounded && inVoid) { grounded = false; vy = Mathf.Min(0f, speed * slopeNow); }   // rolled off the edge
            if (!grounded)
            {
                vy -= Gravity * dt;
                y += vy * dt;
                if (running && !dying) { airNow += dt; airTotal += dt; if (airNow > 0.35f) GameEvents.RaiseAirTime(airNow); }
                SetCharge(charge + AirChargePerSec * dt);
                if (inVoid)
                {
                    if (y < lv.FallY(z)) { stalled = true; Sfx.Play("fall"); DoCrash(true); return; }      // fell into the gap
                }
                else if (y <= gnd)
                {
                    float pen = gnd - y;
                    y = gnd; vy = 0f; grounded = true; squash = 1f;
                    Sfx.Play("land");
                    if (airNow > 1.0f) Sfx.Play("yay");
                    if (airNow > 0f) { airNow = 0f; GameEvents.RaiseAirTime(-1f); }
                    if (pen > 1.2f && !dying && invuln <= 0f)
                    {
                        // slammed into the far wall of a gap
                        dying = true; dieT = 0f; dieDecel = Mathf.Max(speed, 6f) / 2.6f;
                        if (vis != null) vis.SetAnim("Hit");
                    }
                }
            }
            if (slideTimer > 0f) slideTimer -= dt;
            bool sliding = slideTimer > 0f && grounded;

            // collisions
            float h = sliding ? SlideHeight : StandHeight;
            float rampY = 0f;
            bool onRamp = false;
            track.Query(x + (lv != null ? lv.CenterAt(z) : 0f), y + 0.12f, z, HalfW, HalfD, h - 0.12f, hits);
            bool hitSolid = false;
            float hitCx = 0f;
            for (int i = 0; i < hits.Count; i++)
            {
                Obstacle o = hits[i];
                switch (o.kind)
                {
                    case ObstacleKind.Coin:
                        o.Collect();
                        pickups++;
                        SetCharge(charge + CoinCharge);
                        GameEvents.RaiseCoinCollected(pickups * coinValue);
                        squash = Mathf.Max(squash, 0.25f);
                        break;
                    case ObstacleKind.Ramp:
                        if (grounded && rampCd <= 0f && !dying)
                        {
                            float t = Mathf.Clamp01((z - o.min.z) / Mathf.Max(0.01f, o.max.z - o.min.z));
                            onRamp = true;
                            if (speed < 6f) speed = 6f;            // never die on the ramp itself: always crawl up to the launch edge
                            rampY = Mathf.Max(rampY, t * 0.8f);
                            if (t >= 0.85f)
                            {
                                speed = Mathf.Min(MaxSpeed, speed + RampBoost * powerMul);
                                Sfx.Play("whoosh"); Sfx.Play("jump");
                                Launch(RampLaunchVy);                  // fixed kick: the flight arc is the same every time, so the coins can sit on it
                                rampCd = 0.4f; rampY = 0f;
                                rampChain++; chainT = ChainWindow;
                                if (rampChain >= 2)   // chain bonus: extra coins and a little more speed per link
                                {
                                    pickups += rampChain; GameEvents.RaiseCoinCollected(pickups * coinValue);
                                    speed = Mathf.Min(MaxSpeed, speed + 0.6f * Mathf.Min(rampChain, 5));
                                }
                                squash = -1f;
                            }
                        }
                        break;
                    case ObstacleKind.Boost:
                        if (grounded && rampCd <= 0f && !dying)
                        {
                            Sfx.Play("pad");
                            speed = Mathf.Min(MaxSpeed, speed + 7f * powerMul);
                            rampCd = 0.5f; squash = -0.6f;
                        }
                        break;
                    case ObstacleKind.Solid:
                    case ObstacleKind.Low:
                    case ObstacleKind.High:
                        hitSolid = true; lastHitKey = o.key;
                        hitCx = (o.min.x + o.max.x) * 0.5f - (lv != null ? lv.CenterAt(z) : 0f);
                        break;
                }
            }
            if (grounded && !inVoid)
            {
                float want = gnd + rampY;
                if (want > y) y = want;
                else y = Mathf.MoveTowards(y, want, dt * 10f + Mathf.Abs(slopeNow) * speed * dt);
            }

            if (invuln > 0f) invuln -= dt;
            if (hitSolid && invuln <= 0f && !dying)
            {
                if (shield) { shield = false; invuln = 1.2f; squash = 1f; }
                else
                {
                    // crash: speed bleeds out fast, the run ends when it reaches zero
                    dying = true; dieT = 0f;
                    dieDecel = Mathf.Max(speed, 6f) / 2.6f;
                    squash = 1f;
                    // knocked sideways away from what it hit, with a little hop
                    float dxk = x - hitCx;
                    knockVx = (Mathf.Abs(dxk) < 0.25f ? (x >= 0f ? 1f : -1f) : Mathf.Sign(dxk)) * Mathf.Clamp(speed * 0.45f, 6f, 11f);
                    if (grounded) Launch(3.5f);
                    if (vis != null) vis.SetAnim("Hit");
                    GameEvents.RaiseTurboActive(false); turboTimer = 0f;
                }
            }

            if (dying) { if (grounded && (speed < 1.2f || dieT > 3f)) { stalled = true; DoCrash(true); return; } }
            else if (runT > StallGrace && grounded && speed < StopSpeed && !onRamp && !NearRamp() && turboTimer <= 0f && rampCd <= 0f)
            {
                // must stay stuck for a moment before the run ends; a full turbo can still save it
                stallWait += dt;
                float lim = charge >= 0.999f ? 1.6f : 0.9f;
                if (stallWait > lim) { stalled = true; DoCrash(true); return; }
            }
            else stallWait = 0f;

            if (z >= lv.FinishZ)
            {
                finished = true;
                if (turboTimer > 0f) { turboTimer = 0f; GameEvents.RaiseTurboActive(false); }
                if (Finished != null) Finished();
            }

            float lat = dt > 0.0001f ? (x - prevX) / dt : 0f;
            ApplyTransform(dt, lat, sliding);
        }

        /// Ground height for the crash / finish animations (the gap floor if over a void).
        float FloorAt(float zz)
        {
            float g = lv.GroundAt(zz);
            return g <= LevelData.Void + 1f ? lv.FallY(zz) : g;
        }

        Vector3 WorldPos() { return new Vector3(x + (lv != null ? lv.CenterAt(z) : 0f), y, z); }

        void ReadTray()
        {
            IInventory inv = ServicesExt.Inventory;
            string id = inv != null ? inv.EquippedTray : null;
            fricMul = 1f - TrayStats.FrictionReduction(id) - WhiskerSlope.Economy.HomeUpgrades.GlideBonus;
            powerMul = 1f + TrayStats.RampPower(id) + WhiskerSlope.Economy.HomeUpgrades.PowerBonus;
        }

        void Launch(float v)
        {
            grounded = false;
            vy = v;
            slideTimer = 0f;
            queuedSlide = false;
            squash = -1f;
        }

        void Jump()
        {
            if (grounded) Launch(JumpVel);
            else jumpBuf = 0.12f;
        }

        void Slide()
        {
            if (grounded)
            {
                if (slideTimer <= 0f) slideTimer = SlideTime;
            }
            else
            {
                if (vy > -16f) vy = -16f;
                queuedSlide = true;
            }
        }

        // true when a ramp / boost pad is just ahead (or just behind): a slow cat there is never counted as stalled
        bool NearRamp()
        {
            nearHits.Clear();
            track.Query(x + (lv != null ? lv.CenterAt(z) : 0f), y + 0.12f, z + 6f, 3.5f, 11f, 2f, nearHits);   // sees a ramp up to ~17 m ahead
            for (int i = 0; i < nearHits.Count; i++)
            {
                ObstacleKind k = nearHits[i].kind;
                if (k == ObstacleKind.Ramp || k == ObstacleKind.Boost)
                {
                    if (grounded && speed < 6f) speed = Mathf.MoveTowards(speed, 6f, 10f * Time.deltaTime);   // gentle pull toward the ramp
                    return true;
                }
            }
            return false;
        }

        void DoCrash(bool stall)
        {
            string crashMsg = "[Crash] stall=" + stall + " dying=" + dying + " z=" + z.ToString("F1") + " x=" + x.ToString("F1") + " y=" + y.ToString("F2") + " ground=" + (lv != null ? lv.GroundAt(z) : 0f).ToString("F2") + " speed=" + speed.ToString("F1") + " grounded=" + grounded + " lastHit=" + lastHitKey + " onRampNear=" + NearRamp();
            Debug.Log(crashMsg);
#if UNITY_EDITOR
            try { System.IO.File.AppendAllText(Application.dataPath + "/../Library/ws_crash.log", System.DateTime.Now.ToString("HH:mm:ss") + " L" + (lv != null ? lv.index : -1) + " " + crashMsg + "\n"); } catch { }
#endif
            crashed = true;
            crashT = 0f;
            crashSpin = stall ? 0f : 900f;
            slideTimer = 0f;
            if (turboTimer > 0f) { turboTimer = 0f; GameEvents.RaiseTurboActive(false); }
            if (vis != null) { if (!stall) vis.SetDizzy(true, 0f); vis.SetAnim(stall ? "Hit" : "Death_1"); }
            if (Crashed != null) Crashed();
        }

        void CrashTick(float dt)
        {
            crashT += dt;
            speed *= Mathf.Exp(-4f * dt);
            z += speed * dt;
            float gc = FloorAt(z);
            if (!grounded)
            {
                vy -= Gravity * dt; y += vy * dt;
                if (y <= gc) { y = gc; vy = 0f; grounded = true; }
            }
            else { y = gc; if (crashT < 0.1f) Launch(5f); }
            crashSpin = Mathf.MoveTowards(crashSpin, 120f, dt * 700f);
            if (vis != null)
            {
                vis.SetDizzy(true, crashT * 0.8f);
                Quaternion q = vis.Root.localRotation * Quaternion.Euler(0f, crashSpin * dt, 0f);
                vis.Root.localRotation = q;
                vis.Root.localScale = Vector3.one;
            }
            transform.position = WorldPos();
        }

        void FinishTick(float dt)
        {
            vis.SetAnim("Cat_Idle4");
            crashT += dt;
            speed = Mathf.MoveTowards(speed, 0f, dt * 16f);
            z = Mathf.Min(z + speed * dt, lv.FinishZ + 3f);
            float gf = FloorAt(Mathf.Min(z, lv.FinishZ - 0.5f));
            if (!grounded)
            {
                vy -= Gravity * dt; y += vy * dt;
                if (y <= gf) { y = gf; vy = 0f; grounded = true; }
            }
            else { y = gf; if (speed < 3f) Launch(6f); }
            if (vis != null)
            {
                float s = Mathf.Sin(crashT * 10f) * 0.15f;
                vis.Root.localScale = new Vector3(1f - s * 0.5f, 1f + s, 1f - s * 0.5f);
                vis.Root.localRotation = Quaternion.Euler(0f, Mathf.Sin(crashT * 4f) * 25f, 0f);
            }
            transform.position = WorldPos();
        }

        // ---------- visuals ----------
        void ApplyTransform(float dt) { ApplyTransform(dt, 0f, false); }

        void ApplyTransform(float dt, float lat, bool sliding)
        {
            transform.position = WorldPos() + Vector3.up * 0.1f;      // lifted a hair so the thin tray never sinks into the ground when it tilts
            transform.rotation = Quaternion.Euler(0f, lv != null ? lv.YawAt(z) : 0f, 0f);
            if (vis == null) return;
            float k = 1f - Mathf.Exp(-12f * dt);
            rollSm = Mathf.Lerp(rollSm, -Mathf.Clamp(lat * 3f, -26f, 26f), k);
            yawSm = Mathf.Lerp(yawSm, Mathf.Clamp(lat * 1.2f, -18f, 18f), k);
            float pitchT = grounded ? -Mathf.Atan(lv != null ? lv.SlopeAt(z) : 0f) * Mathf.Rad2Deg : -Mathf.Clamp(vy, -12f, 12f) * 1.3f;
            if (sliding) pitchT = 14f;
            pitchSm = Mathf.Lerp(pitchSm, pitchT, k);
            vis.Root.localRotation = Quaternion.Euler(pitchSm, yawSm, rollSm);

            slideBlend = Mathf.MoveTowards(slideBlend, sliding ? 1f : 0f, dt * 9f);
            vis.SetAnim(CatVisual.RidePose);          // the cat rides the tray sitting, no running
            squash = Mathf.MoveTowards(squash, 0f, dt * 5f);
            float sy = (1f - squash * 0.3f) * (1f - 0.45f * slideBlend);
            float sxz = 1f + squash * 0.25f + 0.1f * slideBlend;
            float sz = sxz * (turboTimer > 0f ? 1.12f : 1f);
            vis.Root.localScale = new Vector3(sxz, sy, sz);

            bool flash = (shield || invuln > 0f);
            vis.SetShield(flash);
            if (flash && invuln > 0f) vis.SetBodyVisible(((int)(Time.time * 14f) & 1) == 0);
            else vis.SetBodyVisible(true);
        }

        // ---------- input ----------
        static bool OverUiButton(Vector2 pos)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            var ped = new PointerEventData(es) { position = pos };
            uiHits.Clear();
            es.RaycastAll(ped, uiHits);
            for (int i = 0; i < uiHits.Count; i++)
            {
                GameObject g = uiHits[i].gameObject;
                if (g != null && g.GetComponentInParent<IPointerClickHandler>() != null) return true;
            }
            return false;
        }

        float swipeAcc, swipeIdle;
        void ReadInput(float dt)
        {
            float sens = 0.5f;
            ISaveService sv = Services.Save;
            if (sv != null && sv.Data != null) sens = sv.Data.controlSensitivity;
            float mult = 0.55f + sens * 0.7f;
            // a full-width drag moves the cat about 0.8 road widths at default sensitivity
            float mpp = (lv.roadWidth * 0.8f / Mathf.Max(1f, Screen.width)) * mult;

            Vector2 pos = Vector2.zero;
            bool began = false, held = false;
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                pos = t.position;
                began = t.phase == TouchPhase.Began;
                held = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
            }
            else if (Input.GetMouseButton(0) || Input.GetMouseButtonDown(0))
            {
                pos = Input.mousePosition;
                began = Input.GetMouseButtonDown(0);
                held = true;
            }

            if (!held) { havePointer = false; pointerBlocked = false; }
            else if (began || !havePointer)
            {
                havePointer = true;
                pointerBlocked = OverUiButton(pos);          // pressing TURBO / pause must not steer
                lastPos = pos; anchorY = pos.y; anchorX = pos.x; anchorT = 0f;
                swipeAcc = 0f; swipeIdle = 0f;
            }
            else if (!pointerBlocked)
            {
                float dxFrame = pos.x - lastPos.x;
                targetX += dxFrame * mpp;
                lastPos = pos;
                anchorT += dt;
                // a long swipe keeps the cat gliding that way while the finger stays down; lifting or swiping back stops it
                if (Mathf.Abs(dxFrame) > 1.5f)
                {
                    if (swipeAcc != 0f && Mathf.Sign(dxFrame) != Mathf.Sign(swipeAcc)) swipeAcc = 0f;
                    swipeAcc += dxFrame; swipeIdle = 0f;
                }
                else swipeIdle += dt;
                if (swipeIdle > 0.08f && Mathf.Abs(swipeAcc) > Screen.width * 0.12f) targetX += Mathf.Sign(swipeAcc) * 5f * mult * dt;

            }

            // keyboard fallback (editor / desktop)
            float kx = 0f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) kx -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) kx += 1f;
            targetX += kx * 7f * dt;
            if (Input.GetKeyDown(KeyCode.T)) ActivateTurbo();
        }
    }
}
