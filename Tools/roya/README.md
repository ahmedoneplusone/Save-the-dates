# رؤيا (update 1.7)

Her dress-up layers, loader faces, shop pictures, tools and sounds.

- `roya_parts.py`: the wardrobe (6 جلابيات, 6 haircuts, 7 head pieces, outfits), drawn on حمودي's canvas; `concepts.py` and `concepts3.py` hold the shared drawing helpers.
- `roya_export.py <out> <folder with his kick_leg, face_focus, face_focus2, loader arm_upper_white and arm_fore_white>`: writes Resources/Art/shop/parts/roya_*, loader/roya_*, shop/icon_r*, shop/look_r_* and manifest_roya.json.
- `roya_faces.py`: her seven loader faces from her face (a copy of Tools/kid/faces.py).
- `weapons.py <out>`: المهفّة (play piece and shop picture), التيلة's shop picture, her marble and her صرّة.
- `sfx.py <out>`: fan_whoosh.wav and marble_flick.wav, synthesised.
Needs Pillow, numpy and rsvg-convert.
