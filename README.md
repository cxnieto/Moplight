# Moplight

You're Crumbs, the bun who mops a night diner. You get 60 seconds to take out the trash, clear the tables, scrub the plates and flip the last pancakes before the shift ends.

![The diner](Docs/diner.jpg)

Before clocking in you punch ten points on your time card. Put them where you're slow: tying bags, dumping them, clearing tables, dishes or cooking. The dumpster is across the street, a bag cuts your speed in half, and there are cars. Ten nights, more work and more traffic each time.

It's a remake of *No Time To Do*, a game I made with two teammates for the Latin American Game Jam 2026. The 60 seconds and the skill points come from there. The code, the diner and the art are new.

| | |
|---|---|
| ![The time card](Docs/time-card.jpg) | ![During the shift](Docs/shift.jpg) |
| ![The dumpster across the street](Docs/street.jpg) | ![The shift starts](Docs/clean-up.jpg) |

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Move | WASD / arrows | Left stick |
| Use (hold for bags and tables) | E or Space | A |
| Scrub plates | Mouse, hold left click | Left stick |
| Leave the sink or griddle | Q | B |
| Pause | Esc | Start |

## Run it

Unity 6000.3.15f1, URP. Open `Assets/Moplight/Scenes/Diner.unity` and press Play.

`Moplight > Build Scene` puts the diner together again from code and `Moplight > Build Windows` makes the build. Job counts, skill points and scoring live in `Scripts/Core` and have tests.
