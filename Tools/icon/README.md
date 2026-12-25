# The app icon

`make_icon.py` draws the icon from the game's own pictures: حمودي's head, hair and face (the dress-up parts in
`Resources/Art/shop/parts`), the title screen's sky (`Resources/Art/title/background.png`), and dates drawn in the
script in the style of the game's red date.

It draws three ideas into `Tools/icon/options`:

- `catch`: he looks up, mouth wide open, as a big date drops toward him (the game in one picture). (The icon of build 7.)
- `crown`: a date has landed on his curls and he is looking up at it.
- `yum`: eyes shut, a date in his mouth.

`python Tools/icon/make_icon.py catch` (or `crown`, `yum`) also writes the game's four icon files into
`Assets/_Game/Art/Icon`: `app_icon.png` (the square one, also the iPhone's), `app_icon_round.png`, and Android's two
layers, `icon_bg.png` (the sky) and `icon_fg.png` (his head and the dates, kept inside the middle of the picture, which
is all a round or squircle mask is sure to show). `PrototypeSetup` gives them to the builds.

The icon before this one (his face on a plain sky with one date) is in `Tools/_archive/icon_1.2`.

## The icon in use (after build 7)

`dates.py cluster` draws it: the kid and the goat cheek to cheek, both looking up at three cartoon dates on a strand (golden, red, brown). `ideas.py` holds the five ideas it was picked from and the helpers (his face looking any way, head wear, the goat's heads); `dates.py` holds the flat cartoon date in four looks. The goat's heads come from `Resources/Art/goat`. The icon before it is in `Tools/_archive/icon_1.2b`.
