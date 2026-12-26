# Replacing generated art and audio with real assets

The game ships **no art or audio files**. Music, sound effects, character voice effects, characters and the city are generated in code so the project stays tiny and free of paid assets. Real assets can replace any of them **without code changes** by placing files under `unity/Assets/Resources/`:

| What | Put it here | Notes |
|---|---|---|
| Music | `Resources/Audio/music_menu`, `music_investigation`, `music_tension` | Any Unity audio clip. Used instead of the generated loop. Set "Load Type: Streaming" for long tracks. |
| Sound effects | `Resources/Audio/sfx_click`, `sfx_ok`, `sfx_error`, `sfx_achievement`, `sfx_door`, `sfx_hum`, `sfx_ghostglitch` | |
| Voice acting | `Resources/Voice/<npcId>/<dialogueNodeId>` e.g. `Voice/maya/start` | `npcId` is `maya`, `elias`, `shaw`, `daniel` or `ghost`. Node ids are in `DialogueLibrary.cs`. A recorded clip is played instead of the generated speech blips. The subtitle text stays on screen. |
| Character models | `Resources/Models/<npcId>` (a prefab) | Replaces the procedural body. Name child objects `Torso`, `Head`, `ArmL`, `ArmR` to keep the idle animation; anything else simply stands there. |

## What is NOT real, so nobody is misled
- The music is original, procedurally composed synth music, not a recorded score.
- The "voices" are short pitched blips per character that play as each line appears. They are **not** human speech and not text-to-speech. Real voice acting has to be recorded by actors and added as above.
- Characters are low-poly figures assembled from simple shapes with distinct designs (clothes, hair, glasses, headset, hood). They are not sculpted, scanned or skeletally rigged models. A 3D artist's models drop in through `Resources/Models`.
- The city is generated buildings with lit-window textures drawn in code, not hand-modelled architecture.
