# The music

Four voice-only loops, made from Suno songs the developer generated on 13 November 2026 (recorded from the Suno page,
`source/rec1.mp3` to `rec4.mp3`, about a minute each) with the prompts asking for light-hearted Gulf a cappella: humming,
«لا لا», a hummed bass, mouth percussion and hand claps, no instruments.

| In the game | Source | Tempo | Loop |
| --- | --- | --- | --- |
| `music_play_a` | rec1 | 108 BPM | 56 beats, 31.0 s (15.5 s to 46.5 s of the recording) |
| `music_play_b` | rec2 | 110 BPM | 60 beats, 32.7 s (21.6 s to 54.3 s) |
| `music_map_a` | rec3 | 89 BPM | 56 beats, 37.6 s (14.7 s to 52.3 s) |
| `music_map_b` | rec4 | 90 BPM | 76 beats, 50.7 s (6.6 s to 57.3 s) |

The title borrows the map tracks and the boss levels the play tracks (`Sound.Borrow`), so there are no `music_title_*` or
`music_boss_*` files. The old tracks are in `Tools/_archive/music_1.2`.

How the loops were made (Python with librosa, numpy and soundfile; ffmpeg):

1. `loopfind.py`, `loopfind2.py`: track the beat, fit one steady tempo, and for every loop length in whole bars find the
   start whose surroundings (harmony, timbre, loudness, 4 beats either side) best match the surroundings of the end. The
   quiet intro and any fade at the end are left out.
2. `render.py`: cut at the beats, nudge the end by up to 8 ms to line the waves up, and blend the last quarter beat into
   the audio just before the start, so the end runs straight into the start.
3. `level.py`: every loop at -14.5 LUFS (what the old music came to in the game) with peaks under -1 dBFS (a limiter that
   treats the loop as a circle, so the seam is untouched), then Vorbis quality 7. Their `.meta` files have Normalize off,
   because the level is set here; Unity's normalize would set it by each track's loudest clap instead.

`loops.json` and `levels.json` hold the cut points and levels used.
