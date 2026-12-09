# Mafia Hero: Open-World Superhero Action (Godot 4)

GTA aur Prototype se inspired 3D open-world, third-person action game, jo mobile (Android) ke liye bana hai.
Engine: **Godot 4.7** (free, open-source, koi license nahi). Language: **GDScript**. Renderer: **GL Compatibility**, jo zyada se zyada Android phones par chalta hai.

> **Status:** Phase 1 + Phase 2 complete (Controller, HUD, Robot form, Energy Blast, Freeze, Time Stop). Phase 3 ka kaam baaki hai.
> Purana Unity/C# version branch [`unity-version`](https://github.com/DkAiOfficial/Games-/tree/unity-version) me safe hai.

## APK download

[Releases](https://github.com/DkAiOfficial/Games-/releases) page se latest `MafiaHero-*.apk` download karo. Phir phone par "Install unknown apps" allow karke install karo.
Android 7.0+ chahiye. 64-bit (arm64) aur 32-bit (armv7) dono phones support hain, aur game landscape mode me chalta hai.

## Roadmap

| Phase | Kaam | Status |
|-------|------|--------|
| 1 | Folder structure, PlayerController (Ground/Swim/Flight + Supersonic), Mobile HUD | Done |
| 2 | Superhero <-> Robot transform, Energy Blast/Burn, Freeze, 10s Global Time Stop | Done |
| 3 | Procedural city, pedestrians (flee), traffic waypoints | Pending |
| 4 | WantedManager (1-5 stars: police, SWAT, drones, helis), BUSTED / WASTED + respawn | Pending |

## Project structure

```
project.godot            Godot project (autoloads, display, renderer)
export_presets.cfg       Android export preset (com.dkaiofficial.mafiahero)
scenes/main.tscn         Main scene (sirf Main node; world code se banta hai)
scripts/
  core/     game_events.gd (autoload GameEvents), time_manager.gd (autoload TimeManager),
            input_hub.gd (autoload InputHub), health.gd, freezable.gd
  player/   player_controller.gd, form_controller.gd
  camera/   third_person_camera.gd
  powers/   power_base.gd, energy_blast_power.gd, freeze_power.gd, time_stop_power.gd
  combat/   energy_projectile.gd, burn_effect.gd, impact.gd, targeting.gd
  fx/       fx.gd  (code-only placeholder VFX: fire, ice, explosions, beams, shockwave)
  ui/       hud.gd (multi-touch router), hud_button.gd, touch_joystick.gd, look_area.gd, minimap_icon.gd
  world/    main.gd (test city builder + prefab slots), water_zone.gd, destructible_prop.gd
  testing/  test_dummy.gd, test_vehicle.gd
tests/smoke_test.gd      Automated test (24 checks)
.github/workflows/android-apk.yml   APK build + GitHub Release
```

## Architecture

```
                 InputHub (autoload)  <-- HUD touch router (joystick, buttons, look area) + keyboard
                     | move / look / holds / action_pressed(action)
     +---------------+---------------+------------------+
     v               v               v                  v
 PlayerController  FormController  PowerBase x3       ThirdPersonCamera
 GROUND/SWIM/      Hero <-> Robot  Blast / Freeze /   SpringArm orbit, FOV,
 FLIGHT            stats profile   TimeStop+cooldown  shoulder offset
                                        |
            +---------------------------+--------------------+
            v                           v                    v
     EnergyProjectile             Freezable (per NPC)   TimeManager (autoload)
     damage/burn/knockback  <---- time_stop_changed(bool) ---- no Engine.time_scale
            |
            v
     Health (+BurnEffect)  --> GameEvents.any_damaged / prop_destroyed (Phase 4 wanted level)
```

## Prefab slots (apne models lagane ke liye)

`scenes/main.tscn` kholo, `Main` node select karo, aur Inspector me **Prefab Slots** dekho:

- `player_human_scene`, `player_robot_scene`: inme apna `.tscn` / `.glb` model daalo. Model ke paon origin (0,0,0) par hone chahiye aur face `-Z` ki taraf.
- Future slots: `pedestrian_scene`, `traffic_car_scene`, `police_car_scene`, `police_officer_scene`, `swat_van_scene`, `drone_scene`, `heli_scene` (Phase 3/4 me use honge).

Slot khaali ho to rangeen primitive placeholder ban jaata hai.

## Controls

| Action | Mobile | Keyboard (PC test) |
|--------|--------|--------------------|
| Move | Left joystick (floating) | WASD |
| Camera | Screen ke right side par drag | Arrow keys |
| Jump / Fly Up / Swim Up | JUMP (hold) | Space |
| Fly Down / Dive | DOWN (flight/swim me dikhta hai) | C / Ctrl |
| Sprint / Supersonic | BOOST (hold + aage) | Shift |
| Flight on/off | FLY / LAND | F |
| Energy Blast | BLAST | Q |
| Freeze | FREEZE | E |
| Time Stop (10 s) | TIME STOP | T |
| Robot Transform | ROBOT / HERO | R |

Multi-touch support hai: joystick, camera drag aur buttons ek saath chal sakte hain.

## Phase 1: Movement

- **Ground:** camera-relative movement, BOOST se sprint, aur jump buffer.
- **Flight:** jahan camera dekhe wahan udo. UP/DOWN se upar-neeche jaao. BOOST + aage dabane par supersonic (120 m/s ≈ 430 km/h) hota hai, jisme sonic shockwave, FOV 100 aur camera shake aata hai.
- **Swim:** `WaterZone` me chest doobte hi swim mode on hota hai. Player surface par float karta hai, DOWN se dive karta hai, aur JUMP se paani se bahar kood jaata hai.
- **HUD:** health bar, form + state + speed, circular minimap (camera ke saath ghoomta hai), wanted stars (Phase 4 ke liye), crosshair aur safe-area margins.

## Phase 2: Forms & Powers

### Transformation
| Stat | Mafia Hero | Heavy Robot |
|------|-----------|-------------|
| Height / radius | 2.0 m / 0.4 m | 3.2 m / 0.75 m |
| Speed | 100% | 75% |
| Gravity / jump | 1x / 100% | 1.6x / 55% |
| Flight | Supersonic | Heavy flight (60%), no supersonic |
| Swim | Haan | Nahi (doob kar nadi ke tal par chalta hai) |
| Armor | 0% | 70% |
| Push | 2 | 12 (crates udaa deta hai) |
| Blast | Neela, 1x | Orange fire, 1.6x damage, 2x force |

Transform ke waqt shrink, particle burst + shockwave, model swap aur elastic grow hota hai (0.6 s). Agar upar jagah kam ho to robot nahi banega. Saari values `form_controller.gd > STATS` me hain.

### Energy Blast / Burn
- Aim assist (20° cone, 60 m, line-of-sight) target chunta hai. Koi target na mile to crosshair raycast use hota hai.
- Projectile har frame sphere-cast karta hai: damage 25, burn 8 DPS x 4 s, knockback 10, splash 2.5 m.
- Paani me aag bujh jaati hai, aur Time Stop me projectile hawa me ruk jaata hai.

### Freeze (12 s, 10-15 configurable)
- Ice beam best `Freezable` target par lagta hai, aur 3 m ke andar wale bhi freeze hote hain.
- Target ka `process_mode` DISABLED ho jaata hai, jisse saare AI scripts, animation aur particles ruk jaate hain. RigidBody freeze hoti hai aur velocity save rehti hai. Upar se ice overlay material lagta hai.

### Global Time Stop (10 s, cooldown 20 s)
- `TimeManager.start_time_stop(10)` `time_stop_changed(true)` broadcast karta hai. `Engine.time_scale` ko kabhi nahi chhuaa jaata.
- Har `Freezable` ruk jaata hai, lekin player, camera aur HUD normal chalte hain. Screen par purple tint aur "TIME STOP 7.3s" countdown dikhta hai, jo aakhri 2 s me flash karta hai.

### Naye NPC / vehicle ko freeze-able banana (Phase 3/4)
1. Body par child `Health` (`health.gd`) aur child `Freezable` (`freezable.gd`) lagao.
2. Body ko group `targetable` me daalo. Optional: meta `aim_offset`.
3. Bas. AI scripts body ke neeche hon to Freeze aur Time Stop dono apne aap kaam karenge. Agar koi world script Freezable ke bahar ho, to usme `delta` ki jagah `TimeManager.world_delta(delta)` use karo.

## Test scene

Spawn plaza me ye cheezein hain:
- 3 patrol karte dummies
- 1 chalti car
- 1 udta drone
- 6 crates, ek ramp aur ek platform

Right side (x 40-60) par nadi hai aur us par 3 bridges hain. Aas-paas lagbhag 130 buildings ki test city hai. Test targets marne ke baad respawn hote hain.

## Developer guide

```bash
# Godot 4.7 editor me project kholo (project.godot)
# Automated test (24 checks):
godot --headless --path . -- --smoke
# Screenshots ke saath (display chahiye):
godot --path . -- --smoke --shots=/tmp/shots
# APK export (Android SDK + JDK 17 + export templates set hone chahiye):
godot --headless --path . --export-release "Android" build/MafiaHero.apk
```

**CI:** `Actions > Build Android APK (Godot) > Run workflow`, ya `v*` tag push karo. Workflow smoke test chalata hai, APK banata hai aur use Releases me daal deta hai. Signing key `ANDROID_KEYSTORE_B64` secret me hai, isliye nayi APK purane app ke upar seedhe update ho jaati hai.
