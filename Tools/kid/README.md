# The little kid (حمودي)

After build 6 the little kid of 1.1 came back in place of update 1.2's teen. His dress-up pictures are the 1.1 ones
(`Tools/_archive/kid_1.1`, put back by `Tools/teen/restore_kid11.py`; the teen's are in `Tools/_archive/teen_1.2`).
Two things were drawn new for him, each by one script here (Pillow and numpy):

- `faces.py`: the eating close-up on the way to the map (`KidBust`). Seven faces made from his own face picture, and
  the teen's hands and forearms in his skin. Writes `Resources/Art/loader/face_*.png`, `hand_*.png`, `arm_fore_*.png`.
- `flash_kick.py`: the Flash kick (`KidView` in `Kid.cs`). His kicking leg from the knee down, the smeared arc it
  leaves, and a bolt of lightning. Writes `Resources/Art/shop/parts/kick_leg.png`, `kick_smear.png`, `kick_bolt.png`.

Sizes and pivots are in `Resources/Art/manifest.json`. After running a script, re-import the pictures in Unity.
