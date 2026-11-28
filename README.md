# Dear Anna

A first-person narrative game set in a single rented room in St. Petersburg, 1909. Stanislav Alexandrovich, a revolutionary writer back from three years of hard labour in Siberia, answers his wife Anna's letters, writes his own story down a little book at a time, and dreams the thing he has made himself forget.

DMET 909 Video Game Design, Assignment 3: Storyline, Narrative Level Design and UI.

## Requirements

Unity **6000.6.2f1** (Universal Render Pipeline).

## Running the game

1. Clone the repository and open the folder in Unity 6000.6.2f1.
2. Open `Assets/Scenes/MainMenu.unity` and press Play, or play any chapter scene directly: it fills in the earlier chapters' story state on its own.

## Structure

| Scene | Chapter |
|---|---|
| `MainMenu` | Title screen: Begin, Continue, Chapters, Quit |
| `Chapter1_MyDarling` | Anna's letter, two letters out, the book, the first nightmare, the days between |
| `Chapter2_TheDreamPalace` | The memory palace, the father's safe, the walls that say ПРОСЫПАЙСЯ, the run back to the door |
| `Chapter3_Nikolai` | The safe opens; Nikolai's room; then one of three endings: home, the fight, or the room he keeps clean |

The three chapter scenes are generated from `_Source_RoomAndDreamPalace.unity` (the hand-built room and dream palace) by **Dear Anna > Build Scenes** (`Assets/Editor/ChapterSceneBuilder.cs`), so they always share one set of geometry and differ only in their story wiring.

All story text lives in ScriptableObjects under `Assets/Resources/Story` (dialogue, letters, replies, books, items, objectives).

## Controls

WASD walk, mouse look, **E** interact or look closer, **click** use (typewriter, writing book, book stand, gramophone), **I** kept things, **J** journal, **L** letters, **Esc** close or pause, **Shift** run (only when the dream gives you reason to), **hold E** scrub (only in one ending).

## Credits

- Music: Frédéric Chopin (public domain recordings).
- Sound effects: Kenney (kenney.nl), CC0; plus original synthesised effects.
- Furniture in Nikolai's room: Poly Haven (polyhaven.com), CC0. Nikolai's body: "09_FallenVictim" via BlenderKit (royalty-free licence).
- Paintings and photographs in the dream palace: Ilya Repin, Wojciech Kossak, George Kennan's Siberian exile photographs and the Library of Congress, all public domain via Wikimedia Commons.
- Typeface: Old Standard TT by Alexey Kryukov (SIL Open Font License).
- First-dream cutscene: rendered by the author in Blender.
