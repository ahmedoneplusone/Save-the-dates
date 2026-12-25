# 1.7.2: fixes and quality-of-life pass (patch only)

`qol-1.7.2.patch` goes on top of the 1.7.1 project on the PC, from the project root:

    git apply --check --ignore-whitespace qol-1.7.2.patch
    git apply --ignore-whitespace qol-1.7.2.patch

It replaces the `claude/fix-legs-1.7.2` branch (the leg fix is included). It is a patch and not whole scripts because
Cards.cs and ShopScreen.cs were edited on the PC after the copies it was made from: never copy those over the PC's.

**Not compiled in Unity and not played.** Only checked with the C# compiler for errors in the changed lines, without the
Core scripts. After applying: compile, run the EditMode tests, play both kids.

## Fixes
- حمودي stands on both feet everywhere except during the football kick (Kid, KidPortrait).
- A quick double tap on a card's button ran it twice: العب could use two boosts, التالي opened two level cards (UiRoot.Pop).
- Kicking while the slipper or watermelon is still flying used it up for nothing: kicks and items wait for it (PlaySession).
- Pausing mid-aim left the aim line stuck, and the tap on «كمّل» could aim or use an item (PlaySession.Paused).
- The reminders question could come up under the loading curtain or over the flying stars (App).
- Winning again before going back to the map lost the kid's hop to the next level and the region sign (App).
- The notifications switch stayed on after the phone refused permission (Cards).
- Trying a shop piece before level 4 opened the unlock page (App.TryInLevel).
- The «عجبتك؟» trial card could drop into the next level (App).
- A failed share picture left the share button dead (App).
- Android back ran a plain close instead of the card's own X, and worked during page changes (App).
- The region welcome sign was off centre on wide screens (MapScreen).

## Quality of life
- Losing: a tap skips the rest of the goat's chewing.
- A boost bought from the level card is picked for that level.
- العدّة keeps its place after a buy instead of jumping to the top.
- Not enough dates: the message says how many are missing.
- Android: back twice on the title to leave.
- Map left open overnight: the new day's missions, gift and challenge show on return.

## To look at in the Core
- Does a loss, a paid save, then a win or second loss pay the same caught dates twice (Progress.RecordLoss, then
  RecordWin/RecordLoss with the whole loop.Dates), and count them twice in the missions?
