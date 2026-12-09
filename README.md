# Mafia Superhero: Open-World Action Game (Unity / C#)

Ek 3D open-world third-person action game jo GTA aur Prototype se inspired hai. Player ek rogue Mafia anti-hero hai jiske paas superpowers hain. Woh modern city me chaos karta hai, aur uske peeche police, SWAT, drones aur helicopters badhte hue chase me aate hain.

> **Status:** Phase 1 complete (PlayerController + Mobile HUD). Phase 2 ke liye confirmation ka intezaar hai.

---

## Build Roadmap

| Phase | Scope | Status |
|-------|-------|--------|
| 1 | Folder structure, `PlayerController` (Ground + Swim + Supersonic Flight + Up/Down), Mobile Joystick + HUD | Done |
| 2 | Transformation (Superhero <-> Robot), Energy Blast/Burn, Freeze, 10s Global Time Stop | Pending |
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
            +--------------+---------------+
            v                              v
  +--------------------+         +--------------------+
  |  PlayerController  |         | ThirdPersonCamera  |
  |  State Machine:    |         | orbit, collision,  |
  |  Ground/Swim/Flight|         | supersonic FOV     |
  +---------+----------+         +--------------------+
            | StateChanged, Velocity, Health
            v
  +--------------------+     +------------------+
  |     HUDManager     | <-- | WantedManager    |  (Phase 4)
  | health/form/map/   |     | PowerSystems     |  (Phase 2)
  | wanted/buttons     |     +------------------+
  +--------------------+
```

Design rules:
- Gameplay scripts input sirf `PlayerInputHub` se padhte hain, `Input` class se kabhi direct nahi. Isse touch aur keyboard dono ek jaisa chalte hain.
- Saare visuals swappable slots me hain (`VisualRoot` ke andar `PlayerHumanPrefab_Placeholder`). Real 3D model ko us capsule ki jagah daal do, koi script nahi tootegi.
- Phase 2/4 ke hooks pehle se ready hain: `SpeedMultiplier`, `CanFly`, `InputLocked`, `Teleport()`, `Health.damageResistance`, `HUDManager.SetWanted()`, `HUDManager.SetForm()`.
- Time Stop (Phase 2) `Time.timeScale` use nahi karega, isliye PlayerController normal `Time.deltaTime` par chalta hai.

---

## Folder Structure

```
Assets/_Project/
  Scripts/
    Core/          Health.cs
    Controls/      PlayerInputHub.cs
    Player/        PlayerController.cs
    CameraSystem/  ThirdPersonCamera.cs, MinimapCamera.cs
    World/         WaterZone.cs
    UI/            HUDManager.cs, VirtualJoystick.cs, TouchLookArea.cs,
                   HoldButton.cs, MinimapIcon.cs, SafeArea.cs
    Editor/        Phase1SceneBuilder.cs   (menu: MafiaHero > Build Phase 1 Test Scene)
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
5. Top menu: **MafiaHero > Build Phase 1 Test Scene**. Ye `Assets/_Project/Scenes/Phase1_Test.unity` bana dega, jisme poori wiring ho chuki hogi.
6. **Play** dabao. Mobile layout dekhne ke liye Game view ko **1920x1080 Landscape** par set karo.

### Builder kya banata hai
- City ground + roads + 48 skyscraper placeholder blocks
- Ek river (x = -10..10) jisme `WaterZone` trigger hai (surface y = -0.3), ek ramp (bahar nikalne ke liye) aur ek bridge
- `Player` (CharacterController + `PlayerController` + `Health` + minimap arrow), jiske andar `VisualRoot/PlayerHumanPrefab_Placeholder`
- `Main Camera` (`ThirdPersonCamera`) aur `MinimapCamera` (orthographic, RenderTexture)
- 2 test markers jo minimap par red dots dikhate hain
- Poora `HUD_Canvas` (SafeArea, joystick, look area, health, form, minimap, objective, wanted stars, siren, action cluster) aur `EventSystem`

### Manual Inspector setup (agar builder use nahi karna)
| GameObject | Components | Important fields |
|-----------|-----------|------------------|
| `GameSystems` | `PlayerInputHub` | `moveJoystick`, `lookArea` |
| `Player` (pivot pairon par) | `CharacterController` (height 2, radius 0.4, center 0,1,0), `PlayerController`, `Health`, `MinimapIcon` (Arrow) | `cameraTransform`, `input`, `visualRoot` |
| `Player/VisualRoot` (local y = 1) | (empty) | Iske andar apna character model rakho |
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
| Energy Blast, Freeze, Time Stop, Robot | Buttons (Phase 2) | Q, E, T, R |

### Movement states
- **Ground:** camera-relative running, sprint, jump, gravity, walls par slide.
- **Swim:** jab pairon ke paas paani ki depth 1.3 m se zyada ho, swimming apne aap shuru. Surface par float, DIVE se neeche jao, SWIM UP se upar, aur surface par JUMP karke kinare par chadh jao. Shallow paani (< 0.8 m) me aate hi walking wapas aa jaati hai.
- **Flight:** FLIGHT dabate hi player hawa me launch hota hai. Koi input na ho to hover karta hai. Joystick full push rakhne par speed 25 m/s se 120 m/s (432 km/h, SUPERSONIC) tak badhti hai, saath me camera pull-back aur FOV boost hota hai. Ceiling 3000 m hai. Zameen par FLY DOWN hold karo to land, paani ke upar karo to seedha dive. LAND dabane par player gir jaata hai.

### Testing tips
- `Player > Health` par right-click: **Debug/Take 10 Damage** (health bar test).
- `HUD_Canvas > HUDManager` par right-click: **Debug/Wanted +1** (stars aur siren test).
- Saare speeds, gravity, depths aur flight values `PlayerController` Inspector me tune ho sakte hain.

### Real models lagana
1. Apne character model ko `Player/VisualRoot` ke andar drag karo (body center = VisualRoot ka origin).
2. `PlayerHumanPrefab_Placeholder`, `Visor_FacingIndicator` aur `MafiaSash` delete kar do.
3. Model ka collider hata do (CharacterController hi collision handle karta hai).
4. `Player` ko `Assets/_Project/Prefabs/Player/PlayerHumanPrefab.prefab` ke naam se save karo.
