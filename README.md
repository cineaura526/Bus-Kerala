# Kerala Bus Simulator: Stage 1 (driving prototype)

## Folder structure
    Assets/KeralaBus/
      Scripts/BusController.cs   physics, gearbox, clutch, air brake, fuel (on Bus)
      Scripts/TouchControl.cs    pedals and steering wheel (on HUD controls)
      Scripts/DrivingHUD.cs      input, readout, cameras (on HUD)
      Scripts/BusAudio.cs        synthesised engine, horn, air, gear sounds (on Bus)
      Editor/PrototypeBuilder.cs builds the scene

## Setup
1. Unity Hub: install Unity 2022.3 LTS or Unity 6 with Android Build Support. Create a 3D project.
2. Copy the Assets/KeralaBus folder into your project's Assets folder.
3. Edit > Project Settings > Player > Active Input Handling: **Both**. Restart Unity.
4. Menu: Kerala Bus > Build Prototype Scene. Press Play.
5. Android: add Prototype to the build scene list, switch platform to Android,
   set orientation to Landscape Left, scripting backend IL2CPP, ARM64. Build And Run.

## Components and Inspector values (set by the builder)
- Bus: Rigidbody mass 11000, Interpolate. BoxCollider 2.5 x 2.6 x 11.
- Four WheelColliders: radius 0.52, mass 150, suspension 0.25, spring 220000, damper 22000.
- BusController: torque 700, brake 9000, max steer 40, limit 80 km/h, fuel 200.

## How to drive
Hold CLUTCH (Shift), tap GEAR + (E), tap PARK (P) to release, press GAS (W), release the clutch.
On a phone, hold clutch with one finger while tapping the gear button.

## Tests
- Parked: the bus settles without bouncing.
- Gear change without clutch: grinding sound, gear stays.
- Gas in neutral: revs rise, bus stays still.
- Brake from 60 km/h: stops in a straight line.
- VIEW switches cameras; fuel falls while driving.

## Stage 1b: GameSystems.cs (Scripts folder, starts by itself)
Stops, passengers, fares, saved money and trip count, career/free drive, town speed fine,
oncoming traffic, refuel at Depot, day/night, rain, fog. Restart route needs the scene in the build list.

## Stage 3: World.cs (Scripts folder)
Kochi city, Alappuzha backwaters, winding Munnar climb, two traffic lights, walking people, four liveries.
Test: drive Depot to Munnar, run a red light once, cycle Livery, use Restart route.

## Stage 4
TrafficCar.cs, LayoutHandle.cs, Upgrades.cs (all in Scripts, start automatically).
- Interior seats, rails, dials, turning steering wheel. Three bus types (change while stopped).
- Two junctions with cross traffic. Cars keep distance and stop at red lights.
- Edit layout: drag controls, tap one then Smaller/Bigger, then Save layout.
- Quality Low/High: shadows, anti-aliasing, 30/60 fps.

## Your recordings
Put files you recorded or licensed in Assets/Resources/Audio/, named diesel, horn, air, shift, grind
(wav or ogg; diesel should loop cleanly). Without them the synthesised sounds play.

## Test
Drag and save a button, restart, check it stays. Wait at a junction and watch cars brake.
On the phone, check frame rate with both quality settings (Unity Profiler).

## Limits
Buses and interiors are simple shapes and share one base body. Side roads are straight and have no turning traffic.
Realistic models and PBR textures need artist assets. No reflections or rain/ambient sound yet.

## Imported bus models (new)
Files: Scripts/BusDefinition.cs, Scripts/BusRig.cs, Editor/BusPrefabBuilder.cs.
1. Import your FBX (metres, facing +Z, on the ground at the origin). Parts needed:
   Wheel_FL, Wheel_FR, Wheel_RL, Wheel_RR, SteeringWheel, Door_01, Cam_Driver (Door_02 optional).
2. Project window: Create > Kerala Bus > Bus Definition, and assign the model.
3. Select it, then Kerala Bus > Build Bus Prefab.
4. Drag the prefab onto a ground with a collider. Keys: WASD, Shift, E, Q, P, O (doors), C (camera).
Keyboard test only; not yet connected to touch controls, sounds, routes or traffic. No model is included.
