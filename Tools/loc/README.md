# Arabic and English

The game is written in Arabic and Arabic is the default. English is a choice in the settings (اللغة: العربية / English),
saved as `english` in the profile.

- `Assets/_Game/Scripts/Core/Loc.cs`: `Loc.T("…")` gives an Arabic phrase back as it is, or its English from the table
  when English is on (any Arabic digits left in it become Western ones). `Loc.Pick(ar, en)` is for the few places where
  English needs its own wording (a shorter label). `Loc.En` tells which language is on.
- `Assets/_Game/Scripts/Core/LocTable.cs`: the English for every phrase. Pieces of sentences that are joined with
  numbers or names have rows of their own, with the spaces they are joined by (`"أفضل نتيجة: "` → `"Best score: "`).
- Labels, buttons, card titles and toasts (`El.Text`, `El.Button`, `El.Card`, `UiRoot.Toast`, `Art.Label`) all pass
  their text through `Loc.T`, so a plain phrase needs only a row in the table. Names kept in tables (looks, items,
  trophies, the kid's lines) stay Arabic in the code and are translated where they are shown.
- `Ar.Num`, `Ar.Digits` and the sentences in `Ar.cs` give Western digits and English words when English is on.
- Changing the language builds every screen again (`App.SetLanguage`). Text runs right to left in Arabic and left to
  right in English; the screens keep their places.

**Adding a phrase:** write it in Arabic in the code, wrap it in `Loc.T(...)` if it is joined with something or set on a
label directly, and add a row to `LocTable.cs`. `python Tools/loc/check.py` lists phrases with no English yet; in the
Editor the game logs "No English yet for: …" the first time it shows one.

The kid's name is حمودي in Arabic and Hamodi in English.
