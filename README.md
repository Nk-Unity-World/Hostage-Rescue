# Hostage Rescue

A top-down 3D PC game built with Unity. Rescue hostages from four enemy zones, avoid enemy fire, and bring the hostages to the delivery area.

## Gameplay

- Move around the arena and enter enemy patrol zones to rescue hostages.
- Enemies patrol within their assigned areas and shoot at the player when nearby.
- Each bullet hit reduces player health by the configured damage amount.
- Rescued hostages follow the player in a queue.
- Bring the hostages to the Home Delivery Zone to save them.
- Rescue Score increases when a hostage is picked up.
- Save Score increases when a hostage is delivered.
- Save all hostages to win. Lose all health and the game ends.

## Controls

| Input | Action |
| --- | --- |
| `W`, `A`, `S`, `D` | Move |
| Arrow keys | Move |
| `Q` | Dodge and briefly defend against incoming damage |

## Features

- Top-down camera and arena
- Four patrolling enemy zones
- Randomly distributed hostages
- Pooled enemy projectiles
- Player health bar and elapsed-time display
- Separate rescue and save scores
- Main menu with Play button
- Game Over and You Win screens with Replay and Exit buttons

## Project Structure

Core gameplay scripts are in `Assets/Scripts`:

- `RescueGameBootstrap` validates scene references and initializes the scene.
- `RescueGameManager` tracks the timer, scores, and end-of-game state.
- `PlayerController` handles player movement and dodging.
- `PlayerHealth` tracks health and damage.
- `EnemyAgent` controls enemy patrol and firing behavior.
- `ProjectilePool` manages reusable enemy bullets.
- `Hostage` handles hostage pickup.
- `HostageCarrier` manages carried and delivered hostages.
- `DeliveryZone` detects when the player delivers hostages.
- `GameHud` updates the UI and handles menu and end-screen buttons.
- `GameConfig` is a ScriptableObject containing gameplay settings.

Gameplay systems communicate through `GameEvents`. Enemy bullets are reused through an object pool, and scene objects are assigned through serialized references.

## Open the Project

1. Open the project in Unity.
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press Play and click the in-game **Play** button.

## Configuration

Gameplay values are stored in the `GameConfig` ScriptableObject. Use it to configure values such as player health, bullet damage, hostage count, movement, and projectile-pool size.

## Requirements

- Unity 6
- PC platform
