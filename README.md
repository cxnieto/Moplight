# Moplight

You're Crumbs, a bun with a mop. You get 60 seconds to leave a place spotless before the shift ends.

[**Download for Windows**](https://github.com/cxnieto/Moplight/releases/latest): unzip it and open the game, there is nothing to install.

![The diner](Docs/diner.jpg)

Before clocking in you share ten points between tonight's five jobs. Put them where you're slow. There are twelve jobs in total, from tying bags and flipping pancakes to rewiring fuse boxes and chasing mice, and every night brings a different five.

You start in a diner and go through a park, a cinema, a cruise ship and a space station. The dumpster is always on the other side of something that will run you over. On the last night of each place Mr. Dill comes with his clipboard.

It started as a remake of *No Time To Do*, a game I made with two teammates for the Latin American Game Jam 2026. The 60 seconds and the skill points come from there. The code, the places and the art are new.

- 5 places, 30 nights
- An endless night shift and a shift of the day
- Two players on one keyboard
- 6 characters, a locker of gear you buy with tips, 32 trophies
- English and Spanish

| | |
|---|---|
| ![Night Park](Docs/park.jpg) | ![The Old Cinema](Docs/cinema.jpg) |
| ![The Lucky Tuna](Docs/cruise.jpg) | ![Station 9](Docs/station.jpg) |

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Move | WASD / arrows | Left stick |
| Work | E or Space | A |
| Scrub plates | Mouse, hold left click | Left stick and A |
| Leave the sink or griddle | Q | B |
| Pause | Esc | Start |

With two players, the first one has WASD and E, and the second the arrows and Enter, or a gamepad.

## Run it

Unity 6000.3.15f1, URP. Open `Assets/Moplight/Scenes/Game.unity`, or any of the places, and press Play.

Each place is its own scene. The nights, characters and gear are in `Assets/Moplight/Data`, and the rules are in `Scripts/Core`, with tests.
