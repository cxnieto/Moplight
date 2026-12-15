# Moplight

Top-down cleaning game in Unity. It's closing time at a neon diner and the boss shows up in 90 seconds. Wipe the tables, mop the spills, carry the dishes to the sink, take the trash out and put the chairs up before the clock runs out.

Every night the diner is messier. Clear the whole closing list to unlock the next one, ten nights in total. Leftover seconds add to your score, and each night gets up to three stars.

## Controls

- WASD, arrows or left stick: move
- E, Space or gamepad A: clean, pick up, drop off (hold it for wiping and mopping)
- Esc or Start: pause

Dishes go to the sink and trash bags go in the green bin by the back door. You can only carry one thing at a time.

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Moplight/Scenes/Diner.unity` and press Play.
`Moplight > Build Scene` rebuilds the diner and `Moplight > Build Windows` makes a build. The tests cover how much work each night has, stars and scoring.
