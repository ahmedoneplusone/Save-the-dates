# The teen kid (update 1.2)

From 1.2 the kid is a street teen of about 13 to 15: curly hair with faded sides, a plaster on his cheek, a شماغ thrown
over one shoulder, sleeves rolled up, white sports socks and red trainers. He replaces the little kid everywhere: in play,
on the map, in the loading circle, on the cards, in the shop mirror and on the shop's icons, on the title screen and on
level 4's football card. The 1.1 kid's pictures are kept in `Tools/_archive/kid_1.1`.

All of his art comes from one script, `kit.py` (Python 3, standard library only), so he can be changed and redrawn in a
few minutes and every picture stays consistent.

## Redraw him

From this folder:

```
python kit.py out            # writes 72 SVGs and out/specs.json (size and pivot of each picture)
python render_edge.py out    # renders each SVG to a PNG with Microsoft Edge (headless, transparent); needs Pillow
python install_teen.py       # copies the PNGs into Resources/Art and sets each size and pivot in manifest.json
```

Then, with the Editor open, re-import so the sprites pick up their sizes and pivots:

```
unity command script eval --file Tools/teen/reimport.cs --project-path "C:\Games\Unity\Save the dates"
```

`out/` is not kept in git.

## What the script draws

| Pictures | Where they show |
| --- | --- |
| `shop/parts/*` (42 layers on the shared 768 x 1280 canvas, feet at 384, 76 from the bottom) | `KidView` in play and `KidPortrait` in the UI stack them: shadow, body (legs, thobe, his right arm), scarf, back of the head wear, head, hair, face, plaster, front of the head wear or cap, عقال, glasses, front arm |
| `arm_front_*` and `arm_hem_*` | his left arm: thumb up, or down holding the thobe's hem while he catches dates (the game swaps them) |
| `thobe_pouch` | the hem lifted as a pouch, drawn white so the game can tint it the thobe's colour |
| `shop/icon_*` | the shop's thobe, head wear, glasses and haircut icons |
| `shop/look_*` | the six ready looks (Eid and National Day cheer with both fists up) |
| `title/kid`, `kid/pose_ball_arrives` | the title screen (a kick) and level 4's «الكورة وصلت!» card |

## The eating close-up (`bust.py`)

On the way to the map the loading circle shows him from the chest up taking a date from a خوص basket and eating it
(`KidBust`, in the player's look). `bust.py` draws what that close-up adds to the dress-up layers, with the same palette:

```
python bust.py out_bust              # 24 SVGs and out_bust/specs.json
python render_edge.py out_bust
python install_teen.py out_bust bust # copies them into Resources/Art/loader
```

| Pictures | What they are |
| --- | --- |
| `loader/face_*` | his eating faces around the point between his eyes: `smirk` (his everyday face), `look` (eyeing the basket), `eager` (tongue out), `aah`, `chew1` and `chew2` (one cheek puffed, then the other), `yum` |
| `loader/arm_upper_*`, `loader/arm_fore_*` | the front arm as two bones per thobe colour, each drawn pointing down from its joint (upper arm 96 units, forearm 86) |
| `loader/hand_open`, `loader/hand_pinch` | the hand, pointing down from the wrist; the pinch holds `loader/date` (its own picture, 44 units along the hand) |
| `loader/basket_back`, `loader/basket_front` | the basket in two layers, so the hand dips in behind the front wall and the front row of dates |

`KidBust` places everything in concept units (the shot is a circle of radius 200 around 220, 250), turns the head on
the neck (220, 268), and poses the arm from the shoulder (290, 318) by keys solved with two-bone IK. If the kit's
proportions change, those points (and `Mouth`, `BasketAt` in `KidBust`) must follow. The sounds that go with it come
from `Tools/sfx/eat_sfx.py`.

## Numbers the game uses

The script draws on a 440 x 800 concept canvas with his feet at (220, 758) and maps it onto the dress-up canvas at
scale 0.42. If his proportions change, these code constants must follow:

| Constant | Value | What it is |
| --- | --- | --- |
| `KidView.NeckY` | 2.058 | where his head turns (the top of his neck), canvas units above the feet |
| `KidView.ShoulderX`, `ShoulderY` | 0.294, 1.848 | where his front arm turns |
| `KidView.PouchRim` | 1.0836 | the middle of the pouch's rim, where his hands hold the hem |
| `KidView.KidScale` | 0.44 | his size in play (the 1.1 kid was 0.4); he stands about a quarter taller |
| `KidView.FootDX` | 21 | the ball waits just right of his right trainer |
| `Fx.PouchY`, `KidView.PouchY` | 670, 672 | the height where dates drop into the pouch (board units) |
| `KidBust.Shoulder`, `Neck`, `HeadAt`, `Mouth` | (290, 318), (220, 268), (220, 186), (220, 248) | the close-up's joints and his open mouth, in concept units |

One canvas unit is 400 px of the sprite; the concept canvas maps 1 unit to 0.42 x 4 = 1.68 px.
