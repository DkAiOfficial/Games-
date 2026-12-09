# Mafia Superhero: Open-World Action Game (Unity / C#)

Ek 3D open-world third-person action game jo GTA aur Prototype se inspired hai. Player ek rogue Mafia anti-hero hai jiske paas superpowers hain. Woh modern city me chaos karta hai, aur uske peeche police, SWAT, drones aur helicopters badhte hue chase me aate hain.

> **Status:** Phase 1 + Phase 2 complete (Controller, HUD, Robot form, Energy Blast, Freeze, Time Stop). Phase 3 ke liye confirmation ka intezaar hai.

---

## Build Roadmap

| Phase | Scope | Status |
|-------|-------|--------|
| 1 | Folder structure, `PlayerController` (Ground + Swim + Supersonic Flight + Up/Down), Mobile Joystick + HUD | Done |
| 2 | Transformation (Superhero <-> Robot), Energy Blast/Burn, Freeze, 10s Global Time Stop | Done |
| 3 | City generator, pedestrians, traffic waypoint system | Pending |
| 4 | `WantedManager`, Police/SWAT AI, drones, helicopters, Busted/Wasted | Pending |

---

## Architecture

```
                 +-------------------+
 Touch HUD ----> |  PlayerInputHub   | <---- Keyboard / Mouse (testing)
 (Joystick,      |  (single source   |
  LookArea,      |   of all input)   |
  Buttons)       +---------+---------+
                           | Move / Look / FlyUp / FlyDown / Boost / Jump
                           | events: FlightToggle, Blast, Freeze, TimeStop, Transform
       +-------------------+--------------------+----------------------+
       v                   v                    v                      v
 PlayerController    FormController       PowerBase (x3)        ThirdPersonCamera
 Ground/Swim/Flight  Hero <-> Robot       EnergyBlast/Freeze/   orbit, collision,
 (form multipliers)  FormStats profile    TimeStop + cooldown   FOV, form framing
                                                |
                     +--------------------------+--------------------+
                     v                          v                    v
              EnergyProjectile             Freezable (per NPC)   TimeManager (singleton)
              damage/burn/knockback  <---- OnTimeStop(bool) ---- static event, no timeScale
                     |
                     v
               Health (+ BurnEffect)  ----> HUDManager (health, form, cooldowns,
                                             time-stop tint + countdown, toasts)
```

Design rules:
- Gameplay scripts input sirf `PlayerInputHub` se padhte hain, `Input` class se kabhi direct nahi. Isse touch aur keyboard dono ek jaisa chalte hain.
- Saare visuals swappable slots me hain (`VisualRoot` ke andar `PlayerHumanPrefab_Placeholder`). Real 3D model ko us capsule ki jagah daal do, koi script nahi tootegi.
- Phase 2/4 ke hooks pehle se ready hain: `SpeedMultiplier`, `CanFly`, `InputLocked`, `Teleport()`, `Health.damageResistance`, `HUDManager.SetWanted()`, `HUDManager.SetForm()`.
- Time Stop `Time.timeScale` ko kabhi nahi chhoota. `TimeManager.OnTimeStop(bool)` broadcast hota hai, aur har NPC/vehicle par laga `Freezable` khud ko pause karta hai. Player, camera aur HUD normal chalte rehte hain.
- Aage ke har AI/vehicle script (Phase 3/4) me `Time.deltaTime` ki jagah `TimeManager.WorldDeltaTime` use hoga, ya script ko `Freezable > Behaviours To Disable` list me daal diya jaayega.

---

## Folder Structure

```
Assets/_Project/
  Scripts/
    Core/          Health.cs, TimeManager.cs, Freezable.cs, ICooldownSource.cs, PhysicsCompat.cs
    Controls/      PlayerInputHub.cs
    Player/        PlayerController.cs, FormController.cs
    Powers/        PowerBase.cs, EnergyBlastPower.cs, FreezePower.cs, TimeStopPower.cs
    Combat/        EnergyProjectile.cs, BurnEffect.cs, ImpactForce.cs, Targeting.cs
    FX/            FxFactory.cs  (code-only placeholder VFX: fire, ice, explosions, beams, shockwave)
    CameraSystem/  ThirdPersonCamera.cs, MinimapCamera.cs
    World/         WaterZone.cs, DestructibleProp.cs
    UI/            HUDManager.cs, VirtualJoystick.cs, TouchLookArea.cs, HoldButton.cs,
                   MinimapIcon.cs, SafeArea.cs, PowerButtonUI.cs
    Testing/       TestDummyAI.cs, TestPatrolMover.cs, TestDroneHover.cs, TestRespawner.cs
    Editor/        TestSceneBuilder.cs   (menu: MafiaHero > Build Test Scene (Phase 1 + 2))
  Prefabs/         Player/ Police/ Vehicles/ NPC/ Aerial/   (future prefab slots)
  Materials/       (builder yahan placeholder materials banata hai)
  Scenes/          Phase1_Test.unity (builder banata hai)
  Art/             Models/ Textures/ VFX/  + MinimapRT.renderTexture
  Audio/
```

---

## Setup (Unity 2022.3 LTS ya Unity 6)

1. **Unity Hub > New Project > 3D (URP)** ya **3D (Built-in)** template choose karo. Dono kaam karte hain.
2. Project folder me ye repo laao:
   ```bash
   cd <YourUnityProject>
   git init
   git remote add origin https://github.com/DkAiOfficial/Games-.git
   git pull origin main
   ```
   Ya simple tarike se: is repo ka `Assets/_Project` folder copy karke apne project ke `Assets/` me paste kar do.
3. **Input setting:** `Edit > Project Settings > Player > Other Settings > Active Input Handling` ko **Both** par set karo (recommended). Code Old aur New Input System dono support karta hai.
4. Unity ke compile hone ka wait karo. Console me koi error nahi aana chahiye.
5. Top menu: **MafiaHero > Build Test Scene (Phase 1 + 2)**. Ye `Assets/_Project/Scenes/Phase2_Test.unity` bana dega, jisme poori wiring ho chuki hogi.
6. **Play** dabao. Mobile layout dekhne ke liye Game view ko **1920x1080 Landscape** par set karo.

### Builder kya banata hai
- City ground + roads + 48 skyscraper placeholder blocks
- Ek river (x = -10..10) jisme `WaterZone` trigger hai (surface y = -0.3), ek ramp (bahar nikalne ke liye) aur ek bridge
- `Player` (CharacterController + `PlayerController` + `Health` + minimap arrow), jiske andar `VisualRoot/PlayerHumanPrefab_Placeholder`
- `Main Camera` (`ThirdPersonCamera`) aur `MinimapCamera` (orthographic, RenderTexture)
- Phase 2 test targets (sab minimap par red dots): 3 patrol karte dummies, 1 chalti test car, 1 udta drone (ghoomte rotors) aur 6 todne laayak crates
- Player par `FormController`, `EnergyBlastPower`, `FreezePower`, `TimeStopPower`, aur `VisualRoot` ke andar `PlayerHumanPrefab` + `PlayerRobotPrefab` (inactive)
- `GameSystems` par `TimeManager`, HUD me crosshair, cooldown overlays, Time Stop tint + countdown
- Poora `HUD_Canvas` (SafeArea, joystick, look area, health, form, minimap, objective, wanted stars, siren, action cluster) aur `EventSystem`

### Manual Inspector setup (agar builder use nahi karna)
| GameObject | Components | Important fields |
|-----------|-----------|------------------|
| `GameSystems` | `PlayerInputHub`, `TimeManager` | `moveJoystick`, `lookArea` |
| `Player` (pivot pairon par) | `CharacterController` (height 2, radius 0.4, center 0,1,0), `PlayerController`, `Health`, `MinimapIcon` (Arrow) | `cameraTransform`, `input`, `visualRoot` |
| `Player` (Phase 2) | `FormController`, `EnergyBlastPower`, `FreezePower`, `TimeStopPower` | `humanVisual`, `robotVisual`; Blast ka `hitMask` (Minimap layer hata do) |
| `Player/VisualRoot` (local y = 1) | (empty) | Andar `PlayerHumanPrefab` aur `PlayerRobotPrefab` (inactive) rakho |
| Har NPC / police / car / drone / heli | `Health`, `Freezable` (+ Rigidbody ya NavMeshAgent) | `behavioursToDisable` me us object ke AI scripts |
| Action buttons | `PowerButtonUI` | `cooldownSource` (power component), `cooldownOverlay` (Filled Radial image), `cooldownText` |
| `Main Camera` | `Camera`, `ThirdPersonCamera` | `target`, `player`, `input`, `collisionMask` (Minimap layer exclude karo) |
| `MinimapCamera` | `Camera` (Orthographic, Target Texture = RT), `MinimapCamera` | `target`, `rotationReference` = Main Camera |
| Water volume | `BoxCollider` (Is Trigger), `WaterZone` | Collider ka top = water surface |
| `HUD_Canvas` | Canvas (Scale With Screen Size 1920x1080, Match = 1), `HUDManager` | Saare text/button references |
| Joystick bg | `Image`, `VirtualJoystick` | `background`, `handle` (child, center anchored) |
| Look area | Transparent `Image` (Raycast Target ON), `TouchLookArea` | Buttons ke peeche (pehla child) rakho |
| Fly Up / Fly Down | `Image`, `HoldButton` | Sirf Swim/Flight me dikhte hain |

Layer: **Minimap** naam ka layer banao. Main Camera ke Culling Mask se use hata do.

---

## Controls

| Action | Mobile HUD | Keyboard (testing) |
|--------|-----------|--------------------|
| Move (Ground / Swim / Flight) | Bottom-left joystick | WASD / Arrows |
| Camera look | Screen ke right side par drag | Right Mouse + drag |
| Jump / jump out of water | JUMP | Space |
| Supersonic Flight on/off | FLIGHT / LAND | F |
| Fly Up / Swim Up | FLY UP (hold) | Space (hold) |
| Fly Down / Dive | FLY DOWN / DIVE (hold) | Ctrl or C (hold) |
| Sprint / Supersonic boost | Flight me joystick full push rakho | Left Shift |
| Energy Blast / Burn | BLAST | Q |
| Freeze | FREEZE | E |
| Time Stop (10 s) | TIME STOP | T |
| Robot Transform | ROBOT / HERO | R |

### Movement states
- **Ground:** camera-relative running, sprint, jump, gravity, walls par slide.
- **Swim:** jab pairon ke paas paani ki depth 1.3 m se zyada ho, swimming apne aap shuru. Surface par float, DIVE se neeche jao, SWIM UP se upar, aur surface par JUMP karke kinare par chadh jao. Shallow paani (< 0.8 m) me aate hi walking wapas aa jaati hai.
- **Flight:** FLIGHT dabate hi player hawa me launch hota hai. Koi input na ho to hover karta hai. Joystick full push rakhne par speed 25 m/s se 120 m/s (432 km/h, SUPERSONIC) tak badhti hai, saath me camera pull-back aur FOV boost hota hai. Ceiling 3000 m hai. Zameen par FLY DOWN hold karo to land, paani ke upar karo to seedha dive. LAND dabane par player gir jaata hai.

## Phase 2: Forms & Powers

### Transformation (Superhero <-> Heavy Robot)
| Stat | Mafia Hero | Heavy Robot |
|------|-----------|-------------|
| Height / radius | 2.0 m / 0.4 m | 3.2 m / 0.75 m |
| Ground speed | 100% | 75% |
| Gravity / jump | 1x / 100% | 1.6x / 55% |
| Flight | Supersonic (120 m/s) | Sirf vertical/heavy flight (60% speed, no supersonic) |
| Swimming | Haan | Nahi, robot doob kar nadi ke tal par chalta hai |
| Armor | 0% | 70% damage resistance |
| Push power | 2 | 12 (crates aur props ko dhakel deta hai) |
| Energy Blast | Neela energy, 1x | Fire cannon, 1.6x damage, 2x force, badi splash |
| Camera | Normal | 1.5x door, pivot upar |

Transform par: shrink, particle burst, model swap, grow (lagbhag 0.6 s, tab tak input lock). Agar upar jagah kam ho (chhat ya tunnel), to robot nahi banega aur toast dikhega. Cooldown 1.5 s hai. Saari values `FormController > Superhero / Robot` me Inspector se badal sakte ho.

### Energy Blast / Burn
- Raycast + projectile hybrid: aim assist (20° cone, 60 m) best target chunta hai, nahi to crosshair raycast point.
- Projectile har frame sphere-cast karta hai, isliye tez speed par bhi target ke aar-paar nahi nikalta. Direct damage 25, burn 8 DPS x 4 s, knockback, aur 2.5 m splash.
- Burn me aag ke particles hote hain. Paani me jaane par aag bujh jaati hai, aur Time Stop me burn bhi ruk jaata hai.
- Time Stop ke dauraan chalaaye gaye projectiles hawa me ruk jaate hain, aur time chalu hote hi aage badhte hain.
- `projectilePrefab` slot khaali ho to built-in glowing placeholder use hota hai.

### Freeze
- Ice beam best `Freezable` target par (45 m, 25° cone) lagta hai, aur uske 3 m ke andar wale bhi freeze ho jaate hain.
- 12 s tak (`freezeDuration`, 1-30 configurable): Rigidbody kinematic (velocity save hoti hai), NavMeshAgent stop, Animator speed 0, AI scripts disable, aur ice tint + ice shell dikhta hai.
- Pighalne par sab restore hota hai, saved velocity ke saath, aur ice burst particles aate hain.

### Global Time Stop (10 s)
- `TimeManager.StartTimeStop(10)` se `OnTimeStop(true)` broadcast hota hai. Har `Freezable` pause ho jaata hai, aur Freezable ke bina wale loose Rigidbodies bhi freeze hote hain. Player ko skip kiya jaata hai.
- Player free ghoomta, udta, tairta hai aur powers chala sakta hai. Screen par purple tint aur `TIME STOP 7.3s` countdown dikhta hai, aur aakhri 2 s me tint flash karta hai.
- Cooldown 20 s hai, jo activation se shuru hota hai.

### Testing tips (Phase 2)
- Dummies par BLAST maaro: knockback, aag, aur health 0 hone par gir jaate hain. 6 s baad respawn hote hain.
- Car ya drone ko FREEZE karo: ice tint aur shell dikhega, car ruk jaayegi, drone ke rotors ruk jaayenge. 12 s baad sab wapas.
- TIME STOP dabao, phir 3-4 blasts maaro: projectiles hawa me ruk jaayenge aur 10 s baad ek saath lagenge.
- ROBOT bano aur crates me ghus jao: woh door udd jaayenge. Phir nadi me kood kar dekho, robot doob kar tal par chalega.

### Testing tips
- `Player > Health` par right-click: **Debug/Take 10 Damage** (health bar test).
- `HUD_Canvas > HUDManager` par right-click: **Debug/Wanted +1** (stars aur siren test).
- Saare speeds, gravity, depths aur flight values `PlayerController` Inspector me tune ho sakte hain.

### Real models lagana
1. Apne character model ko `Player/VisualRoot/PlayerHumanPrefab` ke andar drag karo (body center = VisualRoot ka origin). Robot model ke liye `PlayerRobotPrefab` use karo.
2. Placeholder children (`Body_Placeholder`, `Visor_FacingIndicator`, `MafiaSash`, ya robot ke box parts) delete kar do.
3. Model ka collider hata do (CharacterController hi collision handle karta hai).
4. `Player` ko `Assets/_Project/Prefabs/Player/PlayerHumanPrefab.prefab` ke naam se save karo.


## Android APK (GitHub Actions)

APK automatic banta hai GitHub Actions + [GameCI](https://game.ci/docs/github/activation) se. Workflow: `.github/workflows/android-apk.yml`.

### Ek baar ka setup (Unity Personal license, free)
1. PC par Unity Hub install karo aur apne Unity account se login karo.
2. `Preferences > Licenses > Add > Get a free personal license` dabao.
3. License file kholo:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
4. GitHub repo me `Settings > Secrets and variables > Actions > New repository secret` me jaakar ye 3 secrets banao:
   - `UNITY_LICENSE`: `.ulf` file ka poora content
   - `UNITY_EMAIL`: Unity account ka email
   - `UNITY_PASSWORD`: Unity account ka password
5. Unity Hub se sign out kar do, taaki license seat CI ke liye free rahe.

### Build chalana
- `Actions > Build Android APK > Run workflow`, ya ek `v*` tag push karo (e.g. `v0.2.0`).
- Lagbhag 30-60 min me (pehli baar IL2CPP build slow hota hai) APK **Releases** me aa jaayega, aur Actions artifact `MafiaHero-APK` me bhi milega.
- Phone par APK download karo aur "Install unknown apps" allow karke install karo.

Local build: Unity me Android module install karke **MafiaHero > Build Android APK** chalao. APK `Build/Android/MafiaHero.apk` me milega.

APK settings: package `com.dkaiofficial.mafiahero`, IL2CPP, ARM64 + ARMv7, Android 7.0+ (API 24), landscape, 60 FPS, debug-signed (sideload ke liye).
