using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI.Screens
{
    /// <summary>
    /// Every pop-up card: the level card (goal, best, ball slot, three boosts, العب), pause, settings, the win and
    /// lose cards with the one save, the star chest, the daily gift, buying an item, and "something new" cards.
    /// </summary>
    public static class Cards
    {
        static readonly Color Ink = new Color(0.24f, 0.24f, 0.33f);

        // ------------------------------------------------------------------ level card

        static int _lastSky;            // a replay's time of day stays picked for the next replay

        /// <summary>The sky choices for replays: the level's own, then each time of day (Theme + 1).</summary>
        static readonly string[] SkyNames = { "وقت المستوى", "الضحى", "العصر", "الليل", "الشتاء", "الصيف" };
        static readonly Color[] SkyDots =
        {
            new Color(0.75f, 0.75f, 0.8f), new Color(0.27f, 0.64f, 0.9f), new Color(0.98f, 0.6f, 0.3f),
            new Color(0.12f, 0.16f, 0.4f), new Color(0.6f, 0.68f, 0.76f), new Color(0.05f, 0.45f, 0.84f),
        };

        public static void Level(App app, LevelData L, bool daily)
        {
            var ui = app.Ui;
            var p = app.Profile;
            var now = DateTime.Now;
            VisualElement card = null;
            bool weekly = LevelLibrary.IsWeekly(L);
            bool special = daily || weekly;
            bool hasBest = !special && p.stars[L.id] > 0;
            bool replay = hasBest;
            if (weekly) Progress.RollWeek(p, now);
            int boardRows = weekly ? Mathf.Max(1, p.weekScores.Count) : 0;
            bool pickWeapon = GearRules.ForLevel(L.id) != Gear.Pebbles && p.footballScene;     // the نبّاطة or the football, from level 4
            float h = 420 + (hasBest ? 32 : 0) + 60 + (replay ? 112 : 0) + (pickWeapon ? 50 : 0)
                      + (weekly ? 44 + 25 * boardRows + (p.lastWeekBest > 0 ? 20 : 0) : 0);
            card = El.Card(ui, weekly ? Loc.T("تحدي الأسبوع") : daily ? Loc.T("تحدي اليوم") : Ar.Level(L.id), 340, h, () => ui.Pop(card));
            int daysLeft = Progress.WeekDaysLeft(now);
            string sub = weekly ? Loc.T("مستوى طويل يتجدد كل أسبوع، ") + (daysLeft <= 1 ? Loc.T("اليوم آخر يوم") : Loc.T("باقي ") + DaysLeft(daysLeft))
                       : daily ? Loc.T("مستوى أطول، والجائزة سلة")
                       : Ar.World(L.world) + (L.boss ? Loc.T("، يوم الصرام") : "");
            El.Text(sub, "muted", card, 14);

            var goal = El.Box(null, card);
            goal.style.flexDirection = FlexDirection.RowReverse;
            goal.style.alignItems = Align.Center;
            goal.style.marginTop = 14;
            goal.style.paddingLeft = 14; goal.style.paddingRight = 14;
            goal.style.height = 52;
            goal.style.backgroundColor = Color.white;
            Round(goal, 16);
            El.Img(L.goal == GoalType.CollectGold ? "blocks/full/gold_circle" : L.goal == GoalType.SurviveTurns ? "goat/calm" : "blocks/full/ruby_square", goal, 36, 36);
            var gt = El.Text(Ar.Goal(L), "h3", goal, 17);
            gt.style.marginRight = 10;
            gt.style.flexGrow = 1;
            gt.style.unityTextAlign = TextAnchor.MiddleRight;

            if (hasBest)
            {
                var best = El.Box(null, card);
                best.style.flexDirection = FlexDirection.RowReverse;
                best.style.alignItems = Align.Center;
                best.style.marginTop = 8;
                El.Text(Loc.T("أفضل نتيجة: ") + Ar.Num(p.best[L.id]), "muted", best, 14);
                var stars = El.Stars(p.stars[L.id], 20, best);
                stars.style.marginRight = 8;
            }
            StarScores(card, L);
            if (weekly) WeeklyBoard(card, p);

            var opts = new PlayOptions(Progress.GearFor(p, L.id));
            if (!pickWeapon && Progress.IsSpecial(opts.gear)) opts.gear = Gear.Football;      // a special shot is picked on this card only
            Weapon Wpn() => GearRules.WeaponFor(opts.gear, p.weapon);
            var boostSlots = new VisualElement[3];
            // the boosts follow the weapon and the kid: المطّاط/الوتر الذهبي and كيس الحصى/جعبة السهام for him; المهفّة/الخيط الذهبي and كيس الحصى/الخذاريف for her
            void ShowBoosts()
            {
                for (int i = 0; i < 3; i++)
                {
                    if (boostSlots[i] == null) continue;
                    El.SetImg(boostSlots[i].Q("icon"), El.BoostSprite((Boost)i, Wpn(), p.hero), 40, 40);
                    boostSlots[i].Q<Label>().text = Loc.T(Progress.BoostName((Boost)i, Wpn(), p.hero));
                }
            }
            // from level 4: the weapon (one button: نبّاطة, bow, football) and beside it the special shot; every hit takes 1
            if (pickWeapon) ShotRow(app, card, opts, ShowBoosts);

            // the three boost slots
            var slots = El.Box(null, card);
            slots.style.flexDirection = FlexDirection.RowReverse;
            slots.style.justifyContent = Justify.Center;
            slots.style.marginTop = pickWeapon ? 10 : 16;
            bool[] chosen = new bool[3];
            for (int i = 0; i < 3; i++)
            {
                var boost = (Boost)i;
                bool open = Progress.BoostOpen(p, boost);
                var slot = Slot(slots, El.BoostSprite(boost, Wpn(), p.hero), Progress.BoostName(boost, Wpn(), p.hero), open ? Ar.Digits(p.boosts[i]) : null);
                boostSlots[i] = slot;
                if (!open) { slot.style.opacity = 0.45f; }
                int k = i;
                El.Tap(slot, () =>
                {
                    if (!Progress.BoostOpen(p, boost)) { ui.Toast(Loc.T(Progress.BoostName(boost, Wpn(), p.hero)) + Loc.T(" يفتح في ") + Ar.Level(Progress.IntroLevel(boost))); return; }
                    if (!chosen[k] && p.boosts[k] <= 0) { OfferBoost(app, boost, () => { chosen[k] = p.boosts[k] > 0; Refresh(slot, p, k, chosen[k]); }, Wpn()); return; }      // bought from here: it is for this level
                    chosen[k] = !chosen[k];
                    Refresh(slot, p, k, chosen[k]);
                    if (chosen[k]) ui.Toast(Progress.BoostHelp(boost, Wpn(), p.hero), 1.4f);
                });
            }
            ShowBoosts();

            // replays: a practice switch (no score bar, no stars) and the time of day (once the world is finished)
            bool practice = false;
            int sky = replay ? _lastSky : 0;
            if (replay)
            {
                var prow = OptionRow(card, Loc.T("تمرين"), Loc.T("بدون نتيجة ولا نجوم، بس للمتعة"));
                prow.style.marginTop = 12;
                El.Switch(false, on => practice = on, prow);
                bool skyOpen = p.stars[Chapters.Last(Mathf.Clamp(L.world, 1, Chapters.Count))] > 0;
                if (!skyOpen) sky = 0;
                // the list goes on its own line, so it never wraps with one word left alone; no colon before the break,
                // because Unity's text engine puts punctuation that ends a line on the wrong side
                var srow = OptionRow(card, Loc.T("وقت اللعب"), skyOpen ? Loc.T("اضغط وغيّر\nضحى، عصر، ليل، شتاء، صيف") : Loc.T("يفتح لما تخلّص ") + Loc.T(Generator.WorldNames[L.world - 1]));
                srow.style.marginTop = 10;
                var chip = El.Box(null, srow);
                chip.style.flexDirection = FlexDirection.RowReverse;
                chip.style.alignItems = Align.Center;
                chip.style.height = 32;
                chip.style.paddingLeft = 10; chip.style.paddingRight = 10;
                chip.style.backgroundColor = Color.white;
                chip.style.borderBottomWidth = 3;
                chip.style.borderBottomColor = new Color(0.92f, 0.86f, 0.78f);
                Round(chip, 16);
                var dot = El.Box(null, chip);
                dot.style.width = 14; dot.style.height = 14;
                Round(dot, 7);
                dot.style.marginLeft = 6;
                var skyLabel = El.Text("", "h3", chip, 14);
                void ShowSky()
                {
                    skyLabel.text = Loc.T(SkyNames[sky]);
                    dot.style.backgroundColor = SkyDots[sky];
                }
                ShowSky();
                if (!skyOpen)
                {
                    chip.style.opacity = 0.5f;
                    var lk = new Glyph(Glyph.Kind.Lock, Ink);
                    lk.style.width = 14; lk.style.height = 14; lk.style.marginRight = 6;
                    chip.Add(lk);
                }
                El.Tap(chip, () =>
                {
                    if (!skyOpen) { ui.Toast(Loc.T("خلّص ") + Ar.World(L.world) + Loc.T(" عشان تختار وقت اللعب")); Anim.Shake(chip, 4f); return; }
                    sky = (sky + 1) % SkyNames.Length;
                    _lastSky = sky;
                    ShowSky();
                });
            }

            var play = El.Button(weekly && p.weekScores.Count > 0 ? Loc.T("حسّن نتيجتك") : Loc.T("العب"), () =>
            {
                for (int i = 0; i < 3; i++) if (chosen[i] && !Progress.UseBoost(p, (Boost)i)) chosen[i] = false;
                opts.boosts = new BoostSet(chosen[0], chosen[1], chosen[2]);
                // a special shot is used up by the level (a retry of it keeps the shot); none left: the plain shot
                if (Progress.IsSpecial(opts.gear) && !Progress.UseSpecial(p, opts.gear))
                {
                    ui.Toast(Loc.T("خلصت ") + Loc.T(Progress.GearName(opts.gear, Wpn(), p.hero)) + Loc.T("، تلعب بالعادي"), 2f);
                    opts.gear = Gear.Football;
                }
                opts.practice = practice;
                opts.sky = sky;
                app.Save();
                ui.Pop(card);
                app.Play(L, opts);
            }, "", card);
            play.style.marginTop = replay ? 14 : 22;
            play.style.width = 220;
            play.style.height = 62;
            ui.Push(card);
        }

        static string DaysLeft(int days) => days <= 1 ? Loc.T("آخر يوم") : days == 2 ? Loc.T("يومين") : Ar.Digits(days) + Loc.T(" أيام");

        /// <summary>The score each star needs: one for winning, two and three at the level's lines.</summary>
        static void StarScores(VisualElement card, LevelData L)
        {
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.justifyContent = Justify.SpaceAround;
            row.style.alignItems = Align.Center;
            row.style.marginTop = 10;
            row.style.width = 300;
            row.style.height = 50;
            row.style.backgroundColor = new Color(1f, 0.98f, 0.93f);
            row.style.borderBottomWidth = 3;
            row.style.borderBottomColor = new Color(0.94f, 0.89f, 0.8f);
            Round(row, 14);
            for (int s = 1; s <= 3; s++)
            {
                var col = El.Box(null, row);
                col.style.alignItems = Align.Center;
                var stars = El.Box(null, col);
                stars.style.flexDirection = FlexDirection.RowReverse;
                for (int i = 0; i < s; i++) El.Img("play/star_on", stars, 14);
                var label = El.Text(s == 1 ? Loc.T("بالفوز") : Ar.Num(s == 2 ? L.twoStars : L.threeStars), s == 1 ? "muted" : "num", col, s == 1 ? 13 : 15);
                label.style.marginTop = 2;
            }
        }

        /// <summary>تحدي الأسبوع: this week's best five scores, gold, silver and bronze on top.</summary>
        static void WeeklyBoard(VisualElement card, Profile p)
        {
            var box = El.Box(null, card);
            box.style.width = 300;
            box.style.marginTop = 10;
            box.style.paddingTop = 6; box.style.paddingBottom = 6;
            box.style.paddingLeft = 14; box.style.paddingRight = 14;
            box.style.backgroundColor = Color.white;
            Round(box, 14);
            var head = El.Text(Loc.T("أفضل نتائجك هالأسبوع"), "h3", box, 15);
            head.style.unityTextAlign = TextAnchor.MiddleRight;
            Color[] medal = { new Color(1f, 0.79f, 0.24f), new Color(0.75f, 0.78f, 0.84f), new Color(0.86f, 0.55f, 0.3f) };
            if (p.weekScores.Count == 0)
            {
                var none = El.Text(Loc.T("ما لعبته للحين: فز وسجّل أول نتيجة"), "muted", box, 13);
                none.style.height = 25;
                none.style.unityTextAlign = TextAnchor.MiddleRight;
            }
            for (int i = 0; i < p.weekScores.Count; i++)
            {
                var line = El.Box(null, box);
                line.style.flexDirection = FlexDirection.RowReverse;
                line.style.alignItems = Align.Center;
                line.style.height = 25;
                var badge = El.Box(null, line);
                badge.style.width = 20; badge.style.height = 20;
                Round(badge, 10);
                badge.style.backgroundColor = i < 3 ? medal[i] : new Color(0.93f, 0.9f, 0.85f);
                badge.style.justifyContent = Justify.Center;
                var r = El.Text(Ar.Digits(i + 1), "white", badge, 12);
                r.style.unityTextAlign = TextAnchor.MiddleCenter;
                if (i >= 3) r.style.color = Ink;
                var score = El.Text(Ar.Num(p.weekScores[i]), "num", line, 16);
                score.style.marginRight = 10;
            }
            if (p.lastWeekBest > 0)
            {
                var last = El.Text(Loc.T("أفضل نتيجة الأسبوع اللي فات: ") + Ar.Num(p.lastWeekBest), "muted", card, 12);
                last.style.marginTop = 4;
            }
        }

        /// <summary>A setting line on a card: title and hint on the right, the control (added after) on the left.</summary>
        static VisualElement OptionRow(VisualElement card, string title, string hint)
        {
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.alignItems = Align.Center;
            row.style.width = 300;
            row.style.minHeight = 42;            // grows when the hint takes two lines, instead of spilling into the next row
            var words = El.Box(null, row);
            words.style.alignItems = Align.FlexEnd;
            El.Text(title, "h3", words, 16).style.color = Ink;
            if (!string.IsNullOrEmpty(hint)) El.Text(hint, "muted", words, 11).style.unityTextAlign = TextAnchor.UpperRight;  // under the title
            return row;
        }

        /// <summary>
        /// From level 4, two buttons side by side. The weapon: each tap goes round the نبّاطة, the bow (once one is bought
        /// from السلاح) and the football; looks and feel only, kept in the profile. Beside it, the special shot for this
        /// level: off, or the twin, ember or rocket shot (each opens after a boss and is a stock: a level played with one
        /// uses one). Each tap goes round off and the open ones, and offers more of one that has run out.
        /// </summary>
        static void ShotRow(App app, VisualElement card, PlayOptions opts, Action changed)
        {
            var ui = app.Ui;
            var p = app.Profile;
            bool roya = p.IsRoya;
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.justifyContent = Justify.Center;
            row.style.alignItems = Align.Center;
            row.style.marginTop = 12;
            row.style.height = 40;

            var weapon = Chip(row, out var weaponIcon, out var weaponName);
            // a dot for each weapon of the round (the نبّاطة, the bow once he has one, the football), his own filled in
            Weapon[] round = { Weapon.Sling, Weapon.Bow, Weapon.Ball };
            var dotRow = El.Box(null, weapon);
            dotRow.style.flexDirection = FlexDirection.RowReverse;
            dotRow.style.marginRight = 7;
            var dots = new VisualElement[round.Length];
            for (int i = 0; i < round.Length; i++)
            {
                var d = El.Box(null, dotRow);
                d.style.width = 6; d.style.height = 6;
                d.style.marginLeft = 1.5f; d.style.marginRight = 1.5f;
                Round(d, 3);
                dots[i] = d;
            }

            var shot = Chip(row, out var shotIcon, out var shotName);
            shotName.style.fontSize = 14;
            var locked = new Glyph(Glyph.Kind.Lock, Ink);
            locked.style.width = 14; locked.style.height = 14;
            locked.style.marginRight = 6;
            shot.Add(locked);
            var count = El.Badge(shot, "", -6, -6);

            var open = Progress.OpenSpecials(p);
            Weapon Wpn() => GearRules.WeaponFor(opts.gear, p.weapon);
            void Show()
            {
                var w = Wpn();
                El.SetImg(weaponIcon, w == Weapon.Ball ? "gear/football" : Looks.WeaponIcon(p.WeaponLook(w)), 26, 26);
                // رؤيا's weapon reads by its own name (المهفّة/الخذروف); his نبّاطة, قوس or كورة by the weapon's name
                var tool = roya && w != Weapon.Ball ? Looks.Find(p.WeaponLook(w)) : null;
                weaponName.text = tool != null ? Loc.T(tool.name) : Loc.T(Progress.WeaponName(w));
                ChipStyle(weapon, true);
                for (int i = 0; i < round.Length; i++)
                {
                    dots[i].style.display = round[i] == Weapon.Bow && !p.HasBow ? DisplayStyle.None : DisplayStyle.Flex;
                    dots[i].style.backgroundColor = round[i] == w ? new Color(0.94f, 0.62f, 0.12f) : new Color(0.88f, 0.78f, 0.6f);
                }
                // the special shot picked, or (none picked) the first that is open, dimmed; before the first boss, locked
                bool on = Progress.IsSpecial(opts.gear);
                var g = on ? opts.gear : open.Count > 0 ? open[0] : Progress.SpecialsFor(p.hero)[0];
                El.SetImg(shotIcon, El.ShotSprite(g, w, p), 26, 26);
                shotName.text = Loc.T(Progress.GearName(g, w, p.hero));
                ChipStyle(shot, on);
                shot.style.opacity = open.Count == 0 ? 0.45f : on ? 1f : 0.85f;
                locked.style.display = open.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                count.style.display = open.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
                count.text = Ar.Digits(Progress.SpecialsLeft(p, g));
            }
            El.Tap(weapon, () =>
            {
                // مهفّة (نبّاطة) → خذروف (قوس) once bought → كورة, the same cycle for both kids
                p.weapon = GearRules.NextWeapon(p.weapon, p.HasBow);
                app.Save();
                Show();
                changed?.Invoke();
            });
            El.Tap(shot, () =>
            {
                if (open.Count == 0)
                {
                    ui.Toast(Loc.T("الذخيرة الخاصة تفتح في ") + Ar.Level(GearRules.UnlockLevel(Progress.Specials[0])));
                    Anim.Shake(shot, 4f);
                    return;
                }
                var all = new List<Gear> { Gear.Football };
                all.AddRange(open);
                var next = all[(all.IndexOf(opts.gear) + 1) % all.Count];
                opts.gear = next;
                p.gear = next;
                app.Save();
                Show();
                changed?.Invoke();
                if (!Progress.IsSpecial(next)) return;
                // none left of this one: offer more (or tap on to the next)
                if (Progress.SpecialsLeft(p, next) <= 0) { OfferSpecial(app, next, Wpn(), Show); return; }
                ui.Toast(Progress.GearHelp(next), 1.6f);
            });
            Show();
        }

        /// <summary>A round button of the shot row: an icon, then its name to the left of it.</summary>
        static VisualElement Chip(VisualElement row, out VisualElement icon, out Label name)
        {
            var c = El.Box(null, row);
            c.style.flexDirection = FlexDirection.RowReverse;
            c.style.alignItems = Align.Center;
            c.style.height = 38;
            c.style.paddingLeft = 12; c.style.paddingRight = 8;
            c.style.marginLeft = 4; c.style.marginRight = 4;
            Round(c, 19);
            icon = El.Img("gear/football", c, 26, 26);
            name = El.Text("", "h3", c, 15);
            name.style.marginRight = 6;
            return c;
        }

        static void ChipStyle(VisualElement c, bool on)
        {
            c.style.backgroundColor = on ? new Color(1f, 0.93f, 0.7f) : Color.white;
            c.style.borderTopWidth = c.style.borderLeftWidth = c.style.borderRightWidth = on ? 2 : 0;
            c.style.borderBottomWidth = on ? 4 : 3;
            var col = on ? new Color(0.94f, 0.62f, 0.12f) : new Color(0.92f, 0.86f, 0.78f);
            c.style.borderTopColor = c.style.borderLeftColor = c.style.borderRightColor = c.style.borderBottomColor = col;
        }

        static VisualElement Slot(VisualElement parent, string icon, string name, string count)
        {
            var s = El.Box(null, parent);
            s.style.width = 70; s.style.height = 96;
            s.style.marginLeft = 3; s.style.marginRight = 3;
            s.style.alignItems = Align.Center;
            s.style.backgroundColor = Color.white;
            s.style.borderBottomWidth = 4;
            s.style.borderBottomColor = new Color(0.92f, 0.86f, 0.78f);
            Round(s, 16);
            var i = El.Img(icon, s, 40, 40);
            i.name = "icon";
            i.style.marginTop = 10;
            var l = El.Text(name, "muted", s, 11);
            l.style.marginTop = 4;
            l.style.height = 30;
            if (count != null)
            {
                var b = El.Badge(s, count, -6, -6);
                b.name = "count";
            }
            return s;
        }

        static void Refresh(VisualElement slot, Profile p, int k, bool chosen)
        {
            slot.style.borderTopWidth = slot.style.borderLeftWidth = slot.style.borderRightWidth = chosen ? 3 : 0;
            slot.style.borderBottomWidth = chosen ? 5 : 4;
            var c = chosen ? new Color(0.24f, 0.77f, 0.44f) : new Color(0.92f, 0.86f, 0.78f);
            slot.style.borderTopColor = slot.style.borderLeftColor = slot.style.borderRightColor = slot.style.borderBottomColor = c;
            var b = slot.Q<Label>("count");
            if (b != null) b.text = Ar.Digits(p.boosts[k]);
        }

        static void Round(VisualElement v, float r) => v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;

        // ------------------------------------------------------------------ pause and settings

        public static void Pause(App app)
        {
            var ui = app.Ui;
            VisualElement card = null;
            void Resume() { ui.Pop(card); app.Resume(); }
            card = El.Card(ui, Loc.T("استراحة"), 300, 420, Resume);
            El.Button(Loc.T("كمّل"), Resume, "", card).style.width = 220;
            El.Button(Loc.T("أعد المستوى"), () => { ui.Pop(card); app.Retry(true); }, "btn-orange", card).style.width = 220;
            El.Button(Loc.T("الخريطة"), () => { ui.Pop(card); app.ShowMap(); }, "btn-white", card).style.width = 220;
            SoundRows(app, card);
            ui.Push(card);
        }

        public static void Settings(App app)
        {
            var ui = app.Ui;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("الإعدادات"), 320, 612, () => ui.Pop(card));
            SoundRows(app, card);
            var p = app.Profile;
            Row(card, Loc.T("الهزّة"), Glyph.Kind.Vibrate, p.haptics, on => { p.haptics = on; app.ApplySettings(); });
            // for players the shaking screen bothers: no shake and no freeze frame, everything else stays
            Row(card, Loc.T("حركة أقل"), Glyph.Kind.Fast, p.lessMotion, on => { p.lessMotion = on; app.ApplySettings(); });
            LanguageRow(app, card);
            // the reminders (Core/Reminders): turning them on asks the phone's permission first
            Row(card, Loc.T("التنبيهات"), Glyph.Kind.Calendar, p.notify && p.notifyAsked, on =>
            {
                p.notifyAsked = true;
                // the phone said no: the switch must not stay on
                app.SetReminders(on, ok => { if (on && !ok && ui.TopPopup == card) { ui.Pop(card); Settings(app); } });
            });
            // no « » here: Unity's text engine moves a quote mark that starts a line to the far end and points it the
            // wrong way, so the game's name stands on its own
            var unlock = El.Button(Loc.T("افتح كل المراحل"), () => UnlockAll(app), "btn-white", card);
            unlock.style.marginTop = 12;
            // the tips (Tips) and the first aim's drag hint show again, from the next level played
            var tips = El.Button(Loc.T("التلميحات من جديد"), () =>
            {
                p.tips.Clear();
                p.tutorialDone = false;
                app.Save();
                ui.Toast(Loc.T("بتطلع لك التلميحات من جديد"));
            }, "btn-white", card);
            tips.style.marginTop = 8;
            var privacy = El.Button(Loc.T("الخصوصية والتواصل"), () => Privacy(app), "btn-white", card);
            privacy.style.marginTop = 8;
            var about = El.Text(Loc.T("الحق التمر قبل ما تاكله العنز!"), "muted", card, 12);
            about.style.marginTop = 14;
            var cloud = El.Text(app.CloudStatus, "muted", card, 12);
            cloud.style.marginTop = 2;
            var version = El.Text(Loc.T("الإصدار") + " " + Application.version, "muted", card, 11);
            version.style.marginTop = 2;
            ui.Push(card);
        }

        /// <summary>
        /// After a level played with a piece on trial (Progress.StartTrial): his own piece is back on; the card offers the one
        /// he tried.
        /// </summary>
        public static void TrialOffer(App app, Look look)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("عجبتك؟"), 300, 360, () => ui.Pop(card));
            string icon = look.shelf == Shelf.Weapon || look.shelf == Shelf.Bow ? Looks.WeaponIcon(look.id)
                        : look.shelf == Shelf.Ammo ? Play.WeaponLooks.GetAmmo(look.id).rock
                        : look.shelf == Shelf.Ball ? BallsView.SkinSprite(look.id) : null;
            if (icon != null)
            {
                var img = El.Img(icon, card, 90, 90);
                img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                img.style.marginTop = 6;
            }
            else
            {
                var kid = new KidPortrait(70f);
                var trying = Looks.Find(look.id);
                var w = p.Wearing();
                string thobe = w.thobe, head = w.head, glasses = w.glasses, hair = w.hair;
                if (trying.shelf == Shelf.Thobe) thobe = trying.id; else if (trying.shelf == Shelf.Head) head = trying.id;
                else if (trying.shelf == Shelf.Glasses) glasses = trying.id; else hair = trying.id;
                kid.Dress(thobe, head, glasses, hair);
                kid.style.marginTop = 4;
                card.Add(kid);
            }
            El.Text(Loc.T(look.name), "h3", card, 18).style.marginTop = 6;
            var buy = El.Button(Loc.T("اشترها") + "  " + Ar.Num(look.price), () =>
            {
                if (!Progress.Buy(p, look)) { ui.Toast(Loc.T("ما عندك تمر كافي")); return; }
                p.Equip(look);
                app.Save();
                app.Session.Dress(p);
                Sound.I?.Play("coins_burst");
                ui.Pop(card);
            }, "btn-gold", card);
            buy.style.marginTop = 10;
            if (look.price > p.coins) buy.EnableInClassList("btn-disabled", true);
            El.Button(Loc.T("لا، رجّعني"), () => ui.Pop(card), "btn-white", card).style.marginTop = 6;
            ui.Push(card);
        }

        /// <summary>The privacy policy (GitHub Pages, the same site as the other game's) and where to write to us.</summary>
        public const string PrivacyUrl = "https://ahmedoneplusone.github.io/ma2edat-privacy/save-the-dates/";
        public const string ContactUrl = "https://github.com/ahmedoneplusone/ma2edat-privacy/issues";

        /// <summary>الخصوصية والتواصل: what the game keeps, in two lines, and the links to the full policy and to us.</summary>
        public static void Privacy(App app)
        {
            var ui = app.Ui;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("الخصوصية والتواصل"), 320, 380, () => ui.Pop(card));
            var t = El.Text(Loc.T("اللعبة ما تطلب حساب ولا تجمع اسمك أو إيميلك. تقدمك ينحفظ على جوالك، ونسخة منه في حسابك على iCloud أو Google Play Games."), "body", card, 14);
            t.style.whiteSpace = WhiteSpace.Normal;
            t.style.width = 270;
            t.style.marginTop = 10;
            t.style.unityTextAlign = TextAnchor.MiddleCenter;
            El.Button(Loc.T("سياسة الخصوصية"), () => Application.OpenURL(PrivacyUrl), "", card).style.marginTop = 16;
            El.Button(Loc.T("تواصل معنا"), () => Application.OpenURL(ContactUrl), "btn-white", card).style.marginTop = 8;
            ui.Push(card);
        }

        /// <summary>
        /// Asked once, on the map after the first levels (App.MaybeAskReminders): reminders for the daily gift? Yes asks the
        /// phone's permission; no leaves them off (the settings can turn them on later).
        /// </summary>
        public static void AskReminders(App app)
        {
            var ui = app.Ui;
            VisualElement card = null;
            void No() { ui.Pop(card); app.SetReminders(false); }
            card = El.Card(ui, Loc.T("تبي نذكّرك بالهدية اليومية؟"), 320, 330, No);
            El.Img("map/date_basket", card, 70, 62).style.marginTop = 6;
            var t = El.Text(Loc.T("مرة باليوم بالكثير، العصر أو المغرب، وتقدر توقفها من الإعدادات"), "muted", card, 13);
            t.style.whiteSpace = WhiteSpace.Normal;
            t.style.width = 260;
            t.style.unityTextAlign = TextAnchor.MiddleCenter;
            El.Button(Loc.T("إيه، ذكّرني"), () => { ui.Pop(card); app.SetReminders(true); }, "btn-gold", card).style.marginTop = 12;
            El.Button(Loc.T("لا، شكراً"), No, "btn-white", card).style.marginTop = 6;
            ui.Push(card);
        }

        static void SoundRows(App app, VisualElement card)
        {
            var p = app.Profile;
            Row(card, Loc.T("الموسيقى"), Glyph.Kind.Music, p.music, on => { p.music = on; app.ApplySettings(); });
            Row(card, Loc.T("الأصوات"), Glyph.Kind.Sound, p.sfx, on => { p.sfx = on; app.ApplySettings(); });
        }

        /// <summary>The language: Arabic (the game's own, and the default) or English. Picking the other one builds every screen again.</summary>
        static void LanguageRow(App app, VisualElement parent)
        {
            var r = El.Box("row", parent);
            var left = El.Box(null, r);
            left.style.flexDirection = FlexDirection.RowReverse;
            left.style.alignItems = Align.Center;
            // the universal language mark (文), where the other rows have their icon
            var g = new Glyph(Glyph.Kind.Language, Ink);
            g.style.width = 22; g.style.height = 22; g.style.marginLeft = 10; g.style.marginRight = 0;
            left.Add(g);
            El.Text(Loc.T("اللغة"), "h3", left, 18);
            var both = El.Box(null, r);
            both.style.flexDirection = FlexDirection.Row;
            both.style.alignItems = Align.Center;
            Choice(both, "English", app.Profile.english, () => app.SetLanguage(true));
            Choice(both, "العربية", !app.Profile.english, () => app.SetLanguage(false));
        }

        static void Choice(VisualElement parent, string label, bool chosen, Action pick)
        {
            var c = El.Box(null, parent);
            c.style.marginLeft = 6;
            c.style.paddingLeft = 11; c.style.paddingRight = 11;
            c.style.height = 34;
            c.style.justifyContent = Justify.Center;
            c.style.backgroundColor = chosen ? new Color(0.24f, 0.77f, 0.44f) : new Color(0.95f, 0.91f, 0.85f);
            Round(c, 17);
            var l = El.Text(label, "h3", c, 15);
            l.style.color = chosen ? Color.white : Ink;
            l.style.marginLeft = 0; l.style.marginRight = 0; l.style.marginTop = 0; l.style.marginBottom = 0;
            if (!chosen) El.Tap(c, pick);
        }

        static void Row(VisualElement parent, string label, Glyph.Kind icon, bool on, Action<bool> changed)
        {
            var r = El.Box("row", parent);
            var left = El.Box(null, r);
            left.style.flexDirection = FlexDirection.RowReverse;
            left.style.alignItems = Align.Center;
            var g = new Glyph(icon, Ink);
            g.style.width = 22; g.style.height = 22; g.style.marginLeft = 10;
            left.Add(g);
            El.Text(label, "h3", left, 18);
            El.Switch(on, changed, r);
        }

        // ------------------------------------------------------------------ results

        public static void Win(App app, LevelData L, TurnLoop loop, WinResult r, List<Reward> extra, Gear? newGear, bool daily,
                               Progress.WeeklyResult? week, int coinsBefore, int coinsAfter)
        {
            var ui = app.Ui;
            VisualElement card = null;
            bool weekly = week.HasValue;
            // the praise names whoever is being played, in her words when it is رؤيا (update 1.7)
            bool roya = app.Profile.IsRoya;
            string praise = loop.ClearedBoard ? Loc.T(roya ? "رؤيا بطلة الحارة!" : "حمودي بطل الحارة!")
                          : loop.Stars == 3 ? Loc.T(roya ? "رؤيا أسطورة!" : "حمودي أسطورة!")
                          : Loc.T(roya ? "ممتازة يا رؤيا!" : "ممتاز يا حمودي!");
            bool last0 = !daily && L.id >= Profile.MaxLevel;
            float h = 440 + (r.newBest && !daily ? 22 : 0) + (r.levelCoins > 0 ? 28 : 0) + (r.starCoins > 0 ? 28 : 0) + (r.dayCoins > 0 ? 28 : 0)
                      + (r.hasBonus || (extra != null && extra.Count > 0) ? 78 : 0) - (daily || last0 ? 26 : 0) + (weekly ? 22 : 0);
            card = El.Card(ui, praise, 340, h, null);
            // with his name in it the praise is longer: it stays on one line, a little smaller
            var praiseLabel = card.Q<Label>(className: "card-title");
            if (praiseLabel != null) { praiseLabel.style.fontSize = Loc.En ? 23 : 26; praiseLabel.style.whiteSpace = WhiteSpace.NoWrap; }
            El.Text(weekly ? Loc.T("تحدي الأسبوع") : daily ? Loc.T("تحدي اليوم") : Ar.Level(L.id), "muted", card, 15);
            var stars = El.Box(null, card);
            stars.style.flexDirection = FlexDirection.RowReverse;
            stars.style.marginTop = 8;
            for (int i = 0; i < 3; i++)
            {
                var s = El.Img("play/star_off", stars, i == 1 ? 64 : 52);
                s.style.marginLeft = 4; s.style.marginRight = 4;
                if (i != 1) s.style.marginTop = 12;
                if (i < loop.Stars)
                {
                    var on = El.Img("play/star_on", s, i == 1 ? 64 : 52);
                    on.style.position = Position.Absolute;
                    Anim.Stamp(on, 0.35f + 0.25f * i);
                    int k = i;
                    Anim.Run(0.01f, _ => { }, () => Sound.I?.Play("star_" + (k + 1)), 0.35f + 0.25f * i);
                }
            }
            var score = El.Text("", "h1", card, 34);
            score.style.marginTop = 6;
            Anim.Count(score, 0, loop.FinalScore, 0.9f, 0.2f);
            if (r.newBest && !daily) { var nb = El.Text(Loc.T("أفضل نتيجة جديدة!"), "muted", card, 13); nb.style.color = new Color(0.94f, 0.48f, 0.12f); }
            if (weekly)
            {
                var w = week.Value;
                string line = w.rank == 1 && w.newBest ? Loc.T("أفضل نتيجة لك هالأسبوع!") : w.rank > 0 ? Loc.T("المركز ") + Ar.Digits(w.rank) + Loc.T(" في نتائجك هالأسبوع") : Loc.T("ما دخلت أفضل خمس نتائج، حاول مرة ثانية");
                var wl = El.Text(line, "muted", card, 13);
                wl.style.color = w.rank > 0 ? new Color(0.94f, 0.48f, 0.12f) : new Color(0.45f, 0.45f, 0.52f);
                if (w.rank == 1) Anim.Stamp(wl, 1.1f);
            }

            var coins = El.Box(null, card);
            coins.style.marginTop = 12;
            coins.style.width = 290;
            coins.style.backgroundColor = Color.white;
            coins.style.paddingTop = 8; coins.style.paddingBottom = 8;
            Round(coins, 16);
            CoinLine(coins, Loc.T("تمر لقطته"), r.dateCoins);
            if (r.levelCoins > 0) CoinLine(coins, Loc.T("جائزة المستوى"), r.levelCoins);
            if (r.starCoins > 0) CoinLine(coins, Loc.T("نجوم جديدة"), r.starCoins);
            if (r.dayCoins > 0) CoinLine(coins, Loc.T("أول فوز اليوم"), r.dayCoins);
            if (app.Session.CatchRoundCaught > 0) CoinLine(coins, Loc.T("جولة اللقط"), app.Session.CatchRoundCaught);
            // a win adds points to دوري الحواري (update 1.7)
            if (app.LeaguePoints > 0) EventLine(coins, Loc.T("نقاط الحارة"), "map/league_button", app.LeaguePoints);
            if (r.hasBonus || (extra != null && extra.Count > 0))
            {
                var rewards = El.Box(null, card);
                rewards.style.flexDirection = FlexDirection.RowReverse;
                rewards.style.justifyContent = Justify.Center;
                rewards.style.marginTop = 8;
                if (r.hasBonus) El.RewardTile(r.bonus, rewards, 40);
                if (extra != null) foreach (var e in extra) El.RewardTile(e, rewards, 40);
            }
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.marginTop = 14;
            bool last = !daily && L.id >= Profile.MaxLevel;
            El.Button(daily || last ? Loc.T("الخريطة") : Loc.T("التالي"), () => { ui.Pop(card); if (daily || last) app.ShowMap(); else app.NextLevel(); }, "", row).style.width = 150;
            El.Button(Loc.T("أعد"), () => { ui.Pop(card); app.Retry(false); }, "btn-white", row).style.width = 110;
            // «شارك»: a brag image for Snapchat, WhatsApp and the rest (update 1.7)
            var share = El.Text(Loc.T("شارك النتيجة"), "muted", card, 15);
            share.style.marginTop = 8;
            share.style.color = new Color(0.2f, 0.55f, 0.85f);
            El.Tap(share, () => app.ShareResult(loop, L));
            if (!daily && !last)
            {
                var map = El.Text(Loc.T("الخريطة"), "muted", card, 15);
                map.style.marginTop = 6;
                El.Tap(map, () => { ui.Pop(card); app.ShowMap(); });
            }
            ui.Push(card);
            // the coins pour from the coin box into the counter once the lines have counted up
            Juice.FlyCoins(ui, coins, coinsBefore, coinsAfter, 1.25f);
            if (newGear != null) app.ShowNewGear(newGear.Value);
        }

        /// <summary>A practice replay won: no stars and no score, just the dates he caught and a smile.</summary>
        public static void PracticeWin(App app, LevelData L, TurnLoop loop, int coinsBefore, int coinsAfter)
        {
            var ui = app.Ui;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("خلّصتها!"), 320, 430, null);
            El.Text(Ar.Level(L.id) + Loc.T("، تمرين"), "muted", card, 15);
            var kid = new KidPortrait(92);
            kid.Dress(app.Profile);
            kid.style.marginTop = 6;
            card.Add(kid);
            Anim.Bob(kid, 3f, 0.9f);
            var coins = El.Box(null, card);
            coins.style.marginTop = 10;
            coins.style.width = 270;
            coins.style.backgroundColor = Color.white;
            coins.style.paddingTop = 8; coins.style.paddingBottom = 8;
            Round(coins, 16);
            CoinLine(coins, Loc.T("تمر لقطته"), coinsAfter - coinsBefore);
            El.Text(Loc.T("التمرين ما يغيّر نجومك ولا أفضل نتيجة"), "muted", card, 12).style.marginTop = 6;
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.marginTop = 12;
            El.Button(Loc.T("الخريطة"), () => { ui.Pop(card); app.ShowMap(); }, "", row).style.width = 140;
            El.Button(Loc.T("أعد"), () => { ui.Pop(card); app.Retry(false); }, "btn-white", row).style.width = 110;
            ui.Push(card);
            Juice.FlyCoins(ui, coins, coinsBefore, coinsAfter, 1.1f);
        }

        // ------------------------------------------------------------------ الإنجازات

        public static void Achievements(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("الإنجازات"), 340, 600, () => ui.Pop(card));
            El.Text(Ar.Digits(Alhaq.Core.Achievements.DoneCount(p)) + Loc.T(" من ") + Ar.Digits(Alhaq.Core.Achievements.All.Length) + Loc.T("، وكل إنجاز له جائزة"), "muted", card, 13);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.width = 310;
            scroll.style.height = 480;
            scroll.style.marginTop = 8;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            card.Add(scroll);
            // finished ones last, the closest to done first
            var list = new List<Achievement>(Alhaq.Core.Achievements.All);
            list.Sort((a, b) =>
            {
                bool da = Alhaq.Core.Achievements.Done(p, a), db = Alhaq.Core.Achievements.Done(p, b);
                if (da != db) return da ? 1 : -1;
                float fa = Alhaq.Core.Achievements.Count(p, a) / (float)a.target, fb = Alhaq.Core.Achievements.Count(p, b) / (float)b.target;
                return fb.CompareTo(fa);
            });
            foreach (var a in list)
            {
                bool done = Alhaq.Core.Achievements.Done(p, a);
                int have = Alhaq.Core.Achievements.Count(p, a);
                var row = El.Box(null, scroll);
                row.style.flexDirection = FlexDirection.RowReverse;
                row.style.alignItems = Align.Center;
                row.style.height = 70;
                row.style.marginBottom = 6;
                row.style.paddingLeft = 10; row.style.paddingRight = 10;
                row.style.backgroundColor = done ? new Color(1f, 0.96f, 0.84f) : Color.white;
                Round(row, 16);
                var cup = El.Img("map/nav_icon_trophy", row, 40);
                cup.style.marginLeft = 8;
                if (!done) { cup.style.unityBackgroundImageTintColor = new Color(0.62f, 0.6f, 0.58f); cup.style.opacity = 0.6f; }
                var words = El.Box(null, row);
                words.style.flexGrow = 1;
                words.style.alignItems = Align.FlexEnd;
                El.Text(a.title, "h3", words, 16).style.color = Ink;
                El.Text(a.help, "muted", words, 11);
                if (!done)
                {
                    var track = El.Box(null, words);
                    track.style.width = 150; track.style.height = 8;
                    track.style.marginTop = 4;
                    track.style.backgroundColor = new Color(0.92f, 0.9f, 0.86f);
                    Round(track, 4);
                    var fill = El.Box(null, track);
                    fill.style.position = Position.Absolute;
                    fill.style.right = 0; fill.style.top = 0; fill.style.bottom = 0;
                    fill.style.width = 150f * have / a.target;
                    fill.style.backgroundColor = new Color(1f, 0.72f, 0.2f);
                    Round(fill, 4);
                }
                var side = El.Box(null, row);
                side.style.alignItems = Align.Center;
                side.style.width = 56;
                if (done)
                {
                    var check = new Glyph(Glyph.Kind.Check, new Color(0.24f, 0.7f, 0.44f));
                    check.style.width = 26; check.style.height = 26;
                    side.Add(check);
                }
                else
                {
                    El.Text(Ar.Digits(have) + "/" + Ar.Digits(a.target), "muted", side, 11);
                    var prize = El.Box(null, side);
                    prize.style.flexDirection = FlexDirection.Row;
                    prize.style.alignItems = Align.Center;
                    El.Img("play/coin", prize, 9, 13);
                    El.Text(Ar.Num(a.coins), "num", prize, 13).style.marginLeft = 3;
                }
            }
            ui.Push(card);
        }

        /// <summary>Like CoinLine, but with an event's own icon instead of the coin (firewood, alley points).</summary>
        static void EventLine(VisualElement parent, string label, string icon, int amount)
        {
            var line = El.Box(null, parent);
            line.style.flexDirection = FlexDirection.RowReverse;
            line.style.justifyContent = Justify.SpaceBetween;
            line.style.alignItems = Align.Center;
            line.style.height = 28;
            line.style.paddingLeft = 16; line.style.paddingRight = 16;
            El.Text(label, "body", line, 15);
            var right = El.Box(null, line);
            right.style.flexDirection = FlexDirection.Row;
            right.style.alignItems = Align.Center;
            El.Img(icon, right, 18, 16);
            var n = El.Text("", "num", right, 17);
            n.style.marginLeft = 6;
            Anim.Count(n, 0, amount, 0.7f, 0.5f);
        }

        static void CoinLine(VisualElement parent, string label, int amount)
        {
            var line = El.Box(null, parent);
            line.style.flexDirection = FlexDirection.RowReverse;
            line.style.justifyContent = Justify.SpaceBetween;
            line.style.alignItems = Align.Center;
            line.style.height = 28;
            line.style.paddingLeft = 16; line.style.paddingRight = 16;
            El.Text(label, "body", line, 15);
            var right = El.Box(null, line);
            right.style.flexDirection = FlexDirection.Row;
            right.style.alignItems = Align.Center;
            El.Img("play/coin", right, 12, 17);
            var n = El.Text("", "num", right, 17);
            n.style.marginLeft = 6;
            Anim.Count(n, 0, amount, 0.7f, 0.5f);
        }

        public static void Lose(App app, LevelData L, TurnLoop loop, int dateCoins, bool daily)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("العنز أكلت التمر!"), 330, (loop.CanRevive ? 470 : 400) + 24, null);
            var goat = El.Img("goat/chew", card, 120);
            goat.style.marginTop = 4;
            Anim.Bob(goat, 3f, 0.5f);
            var (done, needed) = loop.GoalProgress;
            El.Text(Ar.GoalShort(L, done, needed), "muted", card, 15);
            // a close loss says so: it is the best reason to try again
            int left = needed - done;
            if (L.goal != GoalType.SurviveTurns && left > 0 && left <= 5)
                El.Text(Loc.T("كانت باقي ") + Ar.Num(left) + Loc.T(" بس!"), "h3", card, 17).style.color = new Color(0.94f, 0.24f, 0.33f);
            if (dateCoins > 0)
            {
                var c = El.Box(null, card);
                c.style.flexDirection = FlexDirection.RowReverse;
                c.style.alignItems = Align.Center;
                c.style.marginTop = 6;
                El.Text(Loc.T("تمر لقطته: "), "body", c, 14);
                El.Img("play/coin", c, 11, 16).style.marginRight = 4;
                El.Text(Ar.Num(dateCoins), "num", c, 16);
            }
            if (loop.CanRevive)
            {
                bool afford = p.coins >= Progress.ReviveCost;
                var save = El.Button("", () =>
                {
                    if (!Progress.Spend(p, Progress.ReviveCost)) { app.OpenShop(1); return; }
                    app.Save();
                    ui.Pop(card);
                    app.Revive();
                }, afford ? "btn-gold" : "btn-disabled", card);
                save.Clear();
                save.style.width = 250;
                save.style.height = 60;
                El.Text(Loc.T("رجّع التمر صفّين"), "btn-label", save, 19);
                var price = El.Box(null, save);
                price.style.flexDirection = FlexDirection.Row;
                price.style.alignItems = Align.Center;
                price.style.marginRight = 10;
                El.Img("play/coin", price, 11, 16);
                var pl = El.Text(Ar.Num(Progress.ReviveCost), "btn-label", price, 17);
                pl.style.marginLeft = 4;
                save.style.marginTop = 12;
                if (!afford) El.Text(Loc.T("تحتاج ") + Ar.Num(Progress.ReviveCost - p.coins) + Loc.T(" زيادة"), "muted", card, 12);
            }
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.marginTop = 10;
            El.Button(Loc.T("أعد المحاولة"), () => { ui.Pop(card); app.Retry(true); }, "", row).style.width = 170;
            El.Button(Loc.T("الخريطة"), () => { ui.Pop(card); app.ShowMap(); }, "btn-white", row).style.width = 110;
            El.FitHeight(card, ui);
            ui.Push(card);
        }

        /// <summary>«بلا نهاية» is over: how many turns it lasted, the best, the dates caught, one save, again or the map.</summary>
        public static void EndlessOver(App app, TurnLoop loop, int turns, bool best, int dateCoins)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("العنز أكلت التمر!"), 330, (loop.CanRevive ? 480 : 410) + 24, null);
            var goat = El.Img("goat/chew", card, 110);
            goat.style.marginTop = 4;
            Anim.Bob(goat, 3f, 0.5f);
            var big = El.Text(Loc.T("صمدت ") + Ar.Digits(turns) + Loc.T(" دور"), "h2", card, 24);
            big.style.marginTop = 4;
            if (best && turns > 0)
            {
                var nb = El.Text(Loc.T("رقم جديد!"), "h3", card, 18);
                nb.style.color = new Color(0.94f, 0.55f, 0.14f);
                Anim.Pulse(nb, 0.08f, 0.7f);
            }
            else El.Text(Loc.T("أفضل رقم: ") + Ar.Digits(p.endlessBest) + Loc.T(" دور"), "muted", card, 15);
            if (dateCoins > 0)
            {
                var c = El.Box(null, card);
                c.style.flexDirection = FlexDirection.RowReverse;
                c.style.alignItems = Align.Center;
                c.style.marginTop = 6;
                El.Text(Loc.T("تمر لقطته: "), "body", c, 14);
                El.Img("play/coin", c, 11, 16).style.marginRight = 4;
                El.Text(Ar.Num(dateCoins), "num", c, 16);
            }
            if (loop.CanRevive)
            {
                bool afford = p.coins >= Progress.ReviveCost;
                var save = El.Button("", () =>
                {
                    if (!Progress.Spend(p, Progress.ReviveCost)) { app.OpenShop(1); return; }
                    // the run goes on: take back the turns just recorded, they are recorded again at the real end
                    p.endlessRuns = System.Math.Max(0, p.endlessRuns - 1);
                    app.Save();
                    ui.Pop(card);
                    app.Revive();
                }, afford ? "btn-gold" : "btn-disabled", card);
                save.Clear();
                save.style.width = 250;
                save.style.height = 60;
                El.Text(Loc.T("رجّع التمر صفّين"), "btn-label", save, 19);
                var price = El.Box(null, save);
                price.style.flexDirection = FlexDirection.Row;
                price.style.alignItems = Align.Center;
                price.style.marginRight = 10;
                El.Img("play/coin", price, 11, 16);
                El.Text(Ar.Num(Progress.ReviveCost), "btn-label", price, 17).style.marginLeft = 4;
                save.style.marginTop = 12;
            }
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.marginTop = 10;
            El.Button(Loc.T("مرة ثانية"), () => { ui.Pop(card); app.Retry(true); }, "", row).style.width = 170;
            El.Button(Loc.T("الخريطة"), () => { ui.Pop(card); app.ShowMap(); }, "btn-white", row).style.width = 110;
            var share = El.Text(Loc.T("شارك النتيجة"), "muted", card, 15);
            share.style.marginTop = 8;
            share.style.color = new Color(0.2f, 0.55f, 0.85f);
            El.Tap(share, () => app.ShareResult(loop, loop.Level));
            El.FitHeight(card, ui);
            ui.Push(card);
        }

        // ------------------------------------------------------------------ chest, gift, shop offers, new things

        public static void Chest(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("سلة النجوم"), 330, 470, () => ui.Pop(card));
            var basket = El.Img("map/date_basket", card, 110);
            basket.style.marginTop = 6;
            var (have, need) = Progress.ChestMeter(p);
            bool ready = Progress.ChestReady(p);
            El.Text(ready ? Loc.T("السلة مليانة! هذا اللي فيها:") : Loc.T("كل ") + Ar.Digits(Progress.ChestEvery) + Loc.T(" نجمة تفتح سلة، ومعك ") + Ar.Digits(have) + "/" + Ar.Digits(need), "body", card, 15).style.marginTop = 6;
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.justifyContent = Justify.Center;
            row.style.marginTop = 10;
            foreach (var r in Progress.ChestContents(p)) El.RewardTile(r, row, 52);
            if (ready)
            {
                Anim.Pulse(basket, 0.06f, 0.8f);
                El.Button(Loc.T("افتح السلة"), () =>
                {
                    var got = Progress.OpenChest(p);
                    app.Save();
                    Sound.I?.Play("chest_open");
                    ui.Pop(card);
                    Rewards(app, Loc.T("من السلة"), got);
                    app.CheckAchievements(1.2f);     // «سلال الخير»
                    app.RefreshMap();
                }, "btn-gold", card).style.marginTop = 16;
            }
            ui.Push(card);
        }

        /// <summary>
        /// مهمات اليوم: today's three missions, each with its progress and its dates to take once done, and the bonus for
        /// taking all three (Missions).
        /// </summary>
        public static void Missions(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            app.RollMissions();
            VisualElement card = null;
            card = El.Card(ui, Loc.T("مهمات اليوم"), 340, 486, () => ui.Pop(card));
            El.Text(Loc.T("مهمات جديدة كل يوم"), "muted", card, 13).style.marginTop = 2;
            var list = El.Box(null, card);
            list.style.marginTop = 10;
            var bonus = El.Box(null, card);
            void Draw()
            {
                list.Clear();
                var today = Alhaq.Core.Missions.Today(p);
                for (int i = 0; i < today.Count; i++) MissionRow(app, today[i], i, list, Draw);
                DrawBonus(app, bonus, Draw);
            }
            Draw();
            ui.Push(card);
        }

        /// <summary>«حارتي» (update 1.7): your own alley, built up with dates; the scene fills as you buy pieces.</summary>
        public static void Alley(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("حارتي"), 360, 600, () => ui.Pop(card));
            El.Text(Loc.T("ابنِ حارتك بالتمر"), "muted", card, 13).style.marginTop = 2;

            // the alley scene: a sky, a sand strip, and every bought piece at its spot
            var scene = El.Box(null, card);
            scene.style.width = 320; scene.style.height = 196;
            scene.style.marginTop = 8;
            scene.style.overflow = Overflow.Hidden;
            scene.style.backgroundColor = new Color(0.78f, 0.88f, 0.96f);
            Round(scene, 16);
            var sand = El.Box(null, scene);
            El.Rect(sand, 0, 150, 320, 46);
            sand.style.backgroundColor = new Color(0.93f, 0.86f, 0.68f);

            void DrawScene()
            {
                // keep the sky and sand (the first two children), clear the pieces
                while (scene.childCount > 1) scene.RemoveAt(scene.childCount - 1);
                foreach (var pc in Alhaq.Core.Alley.Pieces)
                {
                    if (!Alhaq.Core.Alley.Owns(p, pc)) continue;
                    var s = Sprites.Get(pc.sprite);
                    if (s == null) continue;
                    float w = pc.h * (s.rect.width / s.rect.height);
                    var img = El.Img(pc.sprite, scene, w, pc.h);
                    El.Rect(img, pc.x - w / 2f, pc.y - pc.h, w, pc.h);
                }
            }
            DrawScene();

            var count = El.Text("", "muted", card, 13);
            count.style.marginTop = 4;
            void SetCount() => count.text = Loc.T("بنيت ") + Ar.Digits(Alhaq.Core.Alley.Built(p)) + " / " + Ar.Digits(Alhaq.Core.Alley.Pieces.Count);
            SetCount();

            // the shelf of pieces to buy, scrolling
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.height = 240;
            scroll.style.width = 330;
            scroll.style.marginTop = 6;
            card.Add(scroll);
            var grid = El.Box(null, scroll);
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.justifyContent = Justify.Center;

            void DrawShelf()
            {
                grid.Clear();
                foreach (var pc in Alhaq.Core.Alley.Pieces)
                {
                    var piece = pc;
                    bool owns = Alhaq.Core.Alley.Owns(p, piece);
                    bool afford = p.coins >= piece.price;
                    var cell = El.Box(null, grid);
                    cell.style.width = 100; cell.style.height = 104;
                    cell.style.marginLeft = 3; cell.style.marginRight = 3; cell.style.marginBottom = 6;
                    cell.style.alignItems = Align.Center;
                    cell.style.backgroundColor = owns ? new Color(0.93f, 0.95f, 0.92f) : Color.white;
                    cell.style.borderBottomWidth = 3;
                    cell.style.borderBottomColor = owns ? new Color(0.5f, 0.78f, 0.56f) : new Color(0.9f, 0.86f, 0.78f);
                    Round(cell, 14);
                    var ic = El.Img(piece.sprite, cell, 48, 48);
                    ic.style.marginTop = 8;
                    El.Text(Loc.T(piece.name), "muted", cell, 12).style.height = 16;
                    if (owns)
                    {
                        var done = new Glyph(Glyph.Kind.Check, new Color(0.24f, 0.72f, 0.45f));
                        done.style.width = 20; done.style.height = 20;
                        cell.Add(done);
                    }
                    else
                    {
                        var buy = El.Box(null, cell);
                        buy.style.flexDirection = FlexDirection.Row;
                        buy.style.alignItems = Align.Center;
                        El.Img("play/coin", buy, 11, 15);
                        El.Text(Ar.Digits(piece.price), "num", buy, 14).style.marginLeft = 3;
                        buy.style.opacity = afford ? 1f : 0.5f;
                        El.Tap(cell, () =>
                        {
                            if (!Alhaq.Core.Alley.Buy(p, piece)) { if (!afford) ui.Toast(Loc.T("ما يكفي تمر")); return; }
                            app.Save();
                            Sound.I?.Play("buy");
                            DrawScene(); DrawShelf(); SetCount();
                            app.RefreshMap();
                        });
                    }
                }
            }
            DrawShelf();
            ui.Push(card);
        }

        /// <summary>«لقطة الأسبوع» (update 1.7): a moment from the حارة, a person and their line, and a few dates the first time.</summary>
        public static void Moment(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            var m = Alhaq.Core.Moments.ThisWeek(DateTime.Now);
            var folk = Alhaq.Core.Folk.Find(m.folk);
            bool gift = Alhaq.Core.Moments.GiftReady(p, DateTime.Now);
            VisualElement card = null;
            card = El.Card(ui, Loc.T(m.title), 330, gift ? 440 : 388, () => ui.Pop(card));

            var who = El.Img(folk.sprite, card, 120, 120);
            who.style.marginTop = 6;
            Anim.Bob(who, 3f, 0.6f);
            El.Text(Loc.T(folk.name) + " · " + Loc.T(folk.job), "muted", card, 13).style.marginTop = 2;

            // the line in a speech bubble
            var bubble = El.Box(null, card);
            bubble.style.width = 280;
            bubble.style.marginTop = 10;
            bubble.style.paddingLeft = 16; bubble.style.paddingRight = 16; bubble.style.paddingTop = 12; bubble.style.paddingBottom = 12;
            bubble.style.backgroundColor = new Color(1f, 0.97f, 0.9f);
            bubble.style.borderBottomWidth = 4;
            bubble.style.borderBottomColor = new Color(0.93f, 0.86f, 0.74f);
            Round(bubble, 16);
            var line = El.Text(Loc.T(m.line), "h3", bubble, 18);
            line.style.whiteSpace = WhiteSpace.Normal;
            line.style.unityTextAlign = TextAnchor.MiddleCenter;

            if (gift)
            {
                var b = El.Button("", () =>
                {
                    int got = Alhaq.Core.Moments.Claim(p, DateTime.Now);
                    if (got <= 0) return;
                    app.Save();
                    Sound.I?.Play("coins_burst");
                    ui.Toast("+" + Ar.Num(got));
                    app.RefreshMap();
                    ui.Pop(card);
                }, "btn-gold", card);
                b.Clear();
                b.style.width = 240; b.style.marginTop = 14;
                // right to left like the buy buttons: «خذ هديتك  ٥٠ 🪙» (a separate "+" label flipped to the far end)
                b.style.flexDirection = FlexDirection.RowReverse;
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                El.Text(Loc.T("خذ هديتك"), "btn-label", b, 18).style.marginLeft = 10;
                El.Text(Ar.Digits(Alhaq.Core.Moments.Dates), "btn-label", b, 18).style.marginLeft = 4;
                El.Img("play/coin", b, 12, 17);
            }
            El.FitHeight(card, ui);
            ui.Push(card);
        }

        // ------------------------------------------------------------------ the two events (update 1.7)

        /// <summary>«الكشتة»: the winter camp. The fire grows with the firewood wins bring back, and the ladder pays out.</summary>
        public static void Kashta(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            Alhaq.Core.Kashta.Roll(p, DateTime.Now);
            VisualElement card = null;
            card = El.Card(ui, Loc.T("الكشتة"), 340, 560, () => ui.Pop(card));
            El.Text(Loc.T("كل فوز يجيب حطب للنار"), "muted", card, 13).style.marginTop = 2;

            // the fire: a bar that fills, with the wood counted beside it
            var fire = El.Box(null, card);
            fire.style.flexDirection = FlexDirection.RowReverse;
            fire.style.alignItems = Align.Center;
            fire.style.marginTop = 8;
            El.Img("map/kashta_button", fire, 54, 48);
            var count = El.Text(Ar.Digits(p.kashtaWood) + " / " + Ar.Digits(Alhaq.Core.Kashta.Top), "num", fire, 22);
            count.style.marginRight = 8;
            var track = El.Box(null, card);
            El.Rect(track, 20, 0, 300, 16);
            track.style.position = Position.Relative;
            track.style.width = 300; track.style.height = 16;
            track.style.backgroundColor = new Color(0.92f, 0.86f, 0.78f);
            Round(track, 8);
            track.style.marginTop = 4;
            var fill = El.Box(null, track);
            El.Rect(fill, 0, 0, Mathf.Max(8f, 300f * Alhaq.Core.Kashta.Flame(p)), 16);
            fill.style.backgroundColor = new Color(0.95f, 0.58f, 0.16f);
            Round(fill, 8);

            var list = El.Box(null, card);
            list.style.marginTop = 10;
            void Draw()
            {
                list.Clear();
                var ladder = Alhaq.Core.Kashta.Ladder;
                for (int i = 0; i < ladder.Count; i++)
                {
                    int rung = i;
                    bool ready = Alhaq.Core.Kashta.Ready(p, rung), taken = Alhaq.Core.Kashta.Claimed(p, rung);
                    var row = El.Box(null, list);
                    row.style.width = 300; row.style.height = 56;
                    row.style.marginBottom = 6;
                    row.style.backgroundColor = ready ? new Color(1f, 0.95f, 0.8f) : taken ? new Color(0.93f, 0.95f, 0.92f) : Color.white;
                    row.style.borderBottomWidth = 4;
                    row.style.borderBottomColor = ready ? new Color(1f, 0.79f, 0.24f) : new Color(0.92f, 0.86f, 0.78f);
                    Round(row, 14);
                    var name = El.Text(Loc.T(ladder[rung].name), "h3", row, 16);
                    El.Rect(name, Loc.En ? 14 : 110, 0, 176, 52);
                    name.style.unityTextAlign = Loc.En ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                    var side = El.Box(null, row);
                    El.Rect(side, Loc.En ? 196 : 10, 4, 96, 46);
                    side.style.flexDirection = FlexDirection.Row;
                    side.style.alignItems = Align.Center;
                    side.style.justifyContent = Justify.Center;
                    if (taken)
                    {
                        var done = new Glyph(Glyph.Kind.Check, new Color(0.24f, 0.72f, 0.45f));
                        done.style.width = 24; done.style.height = 24;
                        side.Add(done);
                    }
                    else if (ready)
                    {
                        El.Button(Loc.T("خذها"), () =>
                        {
                            if (!Alhaq.Core.Kashta.Claim(p, rung, out var reward, out bool look)) return;
                            app.Save();
                            Sound.I?.Play("coins_burst");
                            if (look) ui.Toast(Loc.T("لوك الكشتة صار لك!"));
                            else if (reward.kind == RewardKind.Coins && reward.amount > 0) ui.Toast("+" + Ar.Num(reward.amount));
                            app.RefreshMap();
                            Draw();
                        }, "btn-gold btn-small", side);
                    }
                    else
                    {
                        El.Img("map/kashta_button", side, 24, 22).style.marginRight = 4;
                        El.Text(Ar.Digits(ladder[rung].wood), "num", side, 17);
                    }
                }
            }
            Draw();
            ui.Push(card);
        }

        /// <summary>«دوري الحواري»: this week's table, and last week's prize if it has not been taken.</summary>
        public static void League(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            Alhaq.Core.League.Roll(p, DateTime.Now);
            VisualElement card = null;
            bool prize = Alhaq.Core.League.PrizeReady(p);
            card = El.Card(ui, Loc.T("دوري الحواري"), 340, prize ? 560 : 500, () => ui.Pop(card));
            El.Text(Loc.T("كل مرحلة تكسبها تعطي حارتنا نقاط"), "muted", card, 13).style.marginTop = 2;
            var cap = El.Text(Loc.T("اليوم: ") + Ar.Digits(p.leagueToday) + " / " + Ar.Digits(Alhaq.Core.League.DayCap), "muted", card, 13);
            cap.style.marginTop = 2;

            var list = El.Box(null, card);
            list.style.marginTop = 8;
            var table = Alhaq.Core.League.Table(p, DateTime.Now);
            for (int i = 0; i < table.Count; i++)
            {
                var r = table[i];
                var row = El.Box(null, list);
                row.style.width = 300; row.style.height = 46;
                row.style.marginBottom = 5;
                row.style.backgroundColor = r.ours ? new Color(1f, 0.95f, 0.8f) : Color.white;
                row.style.borderBottomWidth = 3;
                row.style.borderBottomColor = r.ours ? new Color(1f, 0.79f, 0.24f) : new Color(0.92f, 0.86f, 0.78f);
                Round(row, 12);
                var place = El.Text(Ar.Digits(i + 1), "num", row, 17);
                El.Rect(place, Loc.En ? 10 : 262, 0, 30, 42);
                place.style.unityTextAlign = TextAnchor.MiddleCenter;
                place.style.color = i == 0 ? new Color(0.85f, 0.6f, 0.1f) : new Color(0.55f, 0.48f, 0.4f);
                var name = El.Text(Loc.T(r.name), "h3", row, 16);
                El.Rect(name, Loc.En ? 46 : 70, 0, 186, 42);
                name.style.unityTextAlign = Loc.En ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                var pts = El.Text(Ar.Digits(r.points), "num", row, 17);
                El.Rect(pts, Loc.En ? 240 : 12, 0, 50, 42);
                pts.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
            if (prize)
            {
                var b = El.Button(Loc.T("خذ جائزة الأسبوع الماضي"), () =>
                {
                    if (!Alhaq.Core.League.TakePrize(p, out int place, out int coins)) return;
                    app.Save();
                    Sound.I?.Play("coins_burst");
                    ui.Toast(Loc.T("المركز ") + Ar.Digits(place) + "  +" + Ar.Num(coins));
                    app.RefreshMap();
                    ui.Pop(card);
                }, "btn-gold", card);
                b.style.width = 280;
                b.style.marginTop = 8;
            }
            El.FitHeight(card, ui);
            ui.Push(card);
        }

        /// <summary>رقصة الفوز (update 1.7): pick what the kid does on a win; each dance opens at a number of stars.</summary>
        public static void Dances(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("رقصة الفوز"), 340, 520, () => ui.Pop(card));
            El.Text(Loc.T("تنفتح الرقصات مع النجوم"), "muted", card, 13).style.marginTop = 2;
            var list = El.Box(null, card);
            list.style.marginTop = 10;
            void Draw()
            {
                list.Clear();
                int have = Progress.TotalStars(p);
                foreach (var d in Alhaq.Core.Dances.All)
                {
                    bool open = have >= d.stars, on = Alhaq.Core.Dances.Current(p) == d.id;
                    var row = El.Box(null, list);
                    row.style.width = 300; row.style.height = 64;
                    row.style.marginBottom = 8;
                    row.style.backgroundColor = on ? new Color(1f, 0.95f, 0.8f) : open ? Color.white : new Color(0.95f, 0.93f, 0.9f);
                    row.style.borderBottomWidth = 4;
                    row.style.borderBottomColor = on ? new Color(1f, 0.79f, 0.24f) : new Color(0.92f, 0.86f, 0.78f);
                    Round(row, 16);
                    var name = El.Text(Loc.T(d.name), "h3", row, 18);
                    El.Rect(name, Loc.En ? 14 : 120, 0, 166, 60);
                    name.style.unityTextAlign = Loc.En ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                    if (!open) name.style.opacity = 0.55f;
                    var side = El.Box(null, row);
                    El.Rect(side, Loc.En ? 190 : 10, 6, 100, 48);
                    side.style.flexDirection = FlexDirection.Row;
                    side.style.alignItems = Align.Center;
                    side.style.justifyContent = Justify.Center;
                    if (on)
                    {
                        var done = new Glyph(Glyph.Kind.Check, new Color(0.24f, 0.72f, 0.45f));
                        done.style.width = 26; done.style.height = 26;
                        side.Add(done);
                    }
                    else if (open)
                    {
                        int id = d.id;
                        El.Button(Loc.T("اختر"), () =>
                        {
                            if (!Alhaq.Core.Dances.Pick(p, id)) return;
                            app.Save();
                            Sound.I?.Play("tap");
                            Draw();
                        }, "btn-small", side);
                    }
                    else
                    {
                        var lk = new Glyph(Glyph.Kind.Lock, new Color(0.6f, 0.52f, 0.42f));
                        lk.style.width = 16; lk.style.height = 18; lk.style.marginRight = 6;
                        side.Add(lk);
                        El.Img("map/star_icon", side, 19, 18);
                        El.Text(Ar.Digits(have) + "/" + Ar.Digits(d.stars), "num", side, 14).style.marginLeft = 4;
                    }
                }
            }
            Draw();
            El.FitHeight(card, ui);
            ui.Push(card);
        }

        static void MissionRow(App app, Mission m, int slot, VisualElement parent, Action redraw)
        {
            var row = El.Box(null, parent);
            row.style.width = 300; row.style.height = 92;
            row.style.marginBottom = 10;
            row.style.backgroundColor = m.claimed ? new Color(0.9f, 0.96f, 0.9f) : Color.white;
            row.style.borderBottomWidth = 4;
            row.style.borderBottomColor = new Color(0.92f, 0.86f, 0.78f);
            Round(row, 18);
            // the line, top right (the card reads right to left)
            var text = El.Text(Loc.T(m.Text).Replace("{0}", Ar.Digits(m.target)), "body", row, 15);
            El.Rect(text, 104, 10, 186, 26);
            text.style.unityTextAlign = Loc.En ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            if (Loc.En) El.Rect(text, 12, 10, 186, 26);
            // the progress bar under it, with the count
            float bx = Loc.En ? 12 : 104, bw = 186;
            var track = El.Box(null, row);
            El.Rect(track, bx, 46, bw, 14);
            track.style.backgroundColor = new Color(0.94f, 0.9f, 0.84f);
            Round(track, 7);
            var fill = El.Box(null, track);
            float k = Mathf.Clamp01(m.progress / (float)m.target);
            El.Rect(fill, Loc.En ? 0 : bw * (1 - k), 0, bw * k, 14);
            fill.style.backgroundColor = m.Done ? new Color(0.24f, 0.72f, 0.45f) : new Color(1f, 0.79f, 0.24f);
            Round(fill, 7);
            var count = El.Text(Ar.Digits(m.progress) + "/" + Ar.Digits(m.target), "muted", row, 12);
            El.Rect(count, bx, 62, bw, 20);
            // the prize and the button, on the left
            var side = El.Box(null, row);
            El.Rect(side, Loc.En ? 206 : 8, 8, 88, 76);
            side.style.alignItems = Align.Center;
            side.style.justifyContent = Justify.Center;
            var prize = El.Box(null, side);
            prize.style.flexDirection = FlexDirection.Row;
            prize.style.alignItems = Align.Center;
            El.Img("play/coin", prize, 13, 18);
            El.Text(Ar.Num(m.coins), "num", prize, 16).style.marginLeft = 4;
            if (m.claimed)
            {
                var done = new Glyph(Glyph.Kind.Check, new Color(0.24f, 0.72f, 0.45f));
                done.style.width = 26; done.style.height = 26; done.style.marginTop = 6;
                side.Add(done);
            }
            else if (m.Done)
            {
                var take = El.Button(Loc.T("خذها"), () =>
                {
                    if (!Alhaq.Core.Missions.Claim(app.Profile, slot, out _)) return;
                    app.Save();
                    Sound.I?.Play("coins_burst");
                    redraw();
                    app.RefreshMap();
                }, "btn-gold btn-small", side);
                take.style.marginTop = 6;
                Anim.Pulse(take, 0.06f, 0.8f);
            }
            else
            {
                var go = El.Text(Loc.T("ما خلصت"), "muted", side, 12);
                go.style.marginTop = 8;
            }
        }

        static void DrawBonus(App app, VisualElement box, Action redraw)
        {
            var p = app.Profile;
            box.Clear();
            box.style.alignItems = Align.Center;
            box.style.marginTop = 4;
            bool got = (p.missionClaimed & Alhaq.Core.Missions.BonusBit) != 0;
            var line = El.Box(null, box);
            line.style.flexDirection = FlexDirection.RowReverse;
            line.style.alignItems = Align.Center;
            El.Img("map/date_basket", line, 40, 36);
            var t = El.Text(got ? Loc.T("أخذت جائزة اليوم كلها! ارجع بكرة")
                                : Loc.T("خلّص الثلاث وخذ جائزة زيادة"), "body", line, 14);
            t.style.marginRight = 8;
            if (Alhaq.Core.Missions.BonusReady(p))
            {
                var b = El.Button(Loc.T("افتح الجائزة"), () =>
                {
                    if (!Alhaq.Core.Missions.ClaimBonus(p, out var rewards)) return;
                    app.Save();
                    Sound.I?.Play("chest_open");
                    redraw();
                    app.RefreshMap();
                    Rewards(app, Loc.T("جائزة المهمات"), rewards);
                }, "btn-gold", box);
                b.style.marginTop = 10;
                Anim.Pulse(b, 0.06f, 0.8f);
            }
        }

        /// <summary>Shows what was just received, then closes.</summary>
        public static void Rewards(App app, string title, List<Reward> got)
        {
            var ui = app.Ui;
            VisualElement card = null;
            card = El.Card(ui, title, 320, 300, () => ui.Pop(card));
            var row = El.Box(null, card);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.justifyContent = Justify.Center;
            row.style.marginTop = 18;
            int i = 0;
            foreach (var r in got) { var t = El.RewardTile(r, row, 58); Anim.Stamp(t, 0.1f + 0.15f * i++); }
            El.Button(Loc.T("حلو!"), () => ui.Pop(card), "", card).style.marginTop = 20;
            Sound.I?.Play("coins_burst");
            ui.Push(card);
        }

        /// <summary>
        /// The page that sells «every level open». The store is not connected yet (Purchases.Available is false), so the
        /// button reads «قريبًا»; once it is, the same button shows the store's price and a confirmed purchase sets
        /// Profile.allLevels, which Progress.IsOpen already obeys.
        /// </summary>
        public static void UnlockAll(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("افتح كل المراحل"), 320, 372, () => ui.Pop(card));
            var pic = El.Img("map/tray_current", card, 84);
            pic.style.marginTop = 6;
            bool chapterDone = Progress.HighestBeaten(p) >= Chapters.FirstLength;     // he beat the first boss: this is the gate
            var body = El.Text(p.allLevels ? Loc.T("كل المراحل مفتوحة لك. كمّل مرحلة ورا مرحلة واستمتع!")
                : chapterDone ? Loc.T("خلّصت الأحساء! كمّل باقي الشابترات مرحلة ورا مرحلة")
                : Loc.T("أول شابتر ببلاش. اشتري اللعبة وتكمّل بعده مرحلة ورا مرحلة"), "body", card, 15);
            body.style.whiteSpace = WhiteSpace.Normal;
            body.style.unityTextAlign = TextAnchor.MiddleCenter;
            body.style.marginTop = 10;
            if (!p.allLevels)
            {
                var next = El.Text(chapterDone ? "" : Loc.T("أو خلّص ") + Ar.Level(Progress.Current(p)) + Loc.T(" أول"), "muted", card, 13);
                next.style.marginTop = 6;
                void Opened()
                {
                    p.allLevels = true;
                    app.Save();
                    app.RefreshMap();
                    ui.Pop(card);
                    ui.Toast(Loc.T("كل المراحل مفتوحة لك. استمتع!"));
                }
                string price = Purchases.Available ? Purchases.Price(Purchases.UnlockAllId) : null;
                bool free = !Purchases.Available && Purchases.FreeUntilTheStoreOpens;
                var buy = El.Button(price ?? (free ? Loc.T("افتحها مجانًا") : Loc.T("قريبًا")), () =>
                {
                    if (free) { Opened(); return; }
                    if (!Purchases.Available) { ui.Toast(Loc.T("الشراء يجي في تحديث قادم")); return; }
                    Purchases.Buy(Purchases.UnlockAllId, ok => { if (ok) Opened(); });
                }, Purchases.Available || free ? "btn-gold" : "btn-disabled", card);
                buy.style.marginTop = 14;
                var restore = El.Text(Loc.T("استرجاع الشراء"), "muted", card, 13);
                restore.style.marginTop = 10;
                El.Tap(restore, () =>
                {
                    if (!Purchases.Available) { ui.Toast(Loc.T("الشراء يجي في تحديث قادم")); return; }
                    Purchases.Restore(ok => { if (ok) Opened(); });
                });
            }
            ui.Push(card);
        }

        public static void Gift(App app)
        {
            var ui = app.Ui;
            var p = app.Profile;
            var today = DateTime.Now;
            VisualElement card = null;
            card = El.Card(ui, Loc.T("الهدية"), 340, 484, () => ui.Pop(card));
            bool ready = Progress.GiftReady(p, Progress.DayKey(today));
            var hint = El.Text(ready ? Loc.T("اختر صندوق واحد") : Loc.T("ارجع بكرة لهدية جديدة"), "body", card, 16);
            var grid = El.Box(null, card);
            grid.style.flexDirection = FlexDirection.RowReverse;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.justifyContent = Justify.Center;
            grid.style.width = 300;
            grid.style.marginTop = 10;
            // seven days in a row: a dot per day, the seventh a date coin (it pays a bonus)
            El.Text(Loc.T("افتح الهدية سبعة أيام ورا بعض"), "muted", card, 12).style.marginTop = 8;
            var streak = El.Box(null, card);
            streak.style.flexDirection = FlexDirection.RowReverse;
            streak.style.alignItems = Align.Center;
            streak.style.marginTop = 4;
            var dots = new List<VisualElement>();
            for (int d = 0; d < 7; d++)
            {
                var dot = El.Box(null, streak);
                dot.style.width = dot.style.height = d == 6 ? 26 : 20;
                dot.style.marginLeft = dot.style.marginRight = 4;
                dot.style.alignItems = Align.Center;
                dot.style.justifyContent = Justify.Center;
                Round(dot, 13);
                if (d == 6) El.Img("play/coin", dot, 11, 16);
                else El.Text(Ar.Num(d + 1), "num", dot, 11).style.color = Color.white;
                dots.Add(dot);
            }
            void ShowStreak()
            {
                int have = Progress.GiftStreakDays(p, today);
                for (int d = 0; d < 7; d++)
                    dots[d].style.backgroundColor = d < have ? new Color(0.24f, 0.72f, 0.45f) : new Color(0.85f, 0.8f, 0.74f);
            }
            var boxes = Progress.GiftBoxes(Progress.DayNumber(today), p);
            var tiles = new List<VisualElement>();
            bool picked = !ready;
            for (int i = 0; i < 9; i++)
            {
                var t = El.Box(null, grid);
                t.style.width = 88; t.style.height = 88;
                t.style.marginLeft = t.style.marginRight = t.style.marginTop = t.style.marginBottom = 4;
                t.style.backgroundColor = Color.white;
                t.style.alignItems = Align.Center;
                t.style.justifyContent = Justify.Center;
                t.style.borderBottomWidth = 4;
                t.style.borderBottomColor = new Color(0.92f, 0.86f, 0.78f);
                Round(t, 18);
                // today's gift already taken: the boxes stay shut and dimmed, without the "waiting" dot
                El.Img(ready ? "map/nav_icon_gift" : "map/nav_icon_gift_plain", t, 46);
                if (!ready) t.style.opacity = 0.45f;
                tiles.Add(t);
                int k = i;
                if (ready) El.Tap(t, () =>
                {
                    if (picked) return;
                    picked = true;
                    var got = Progress.ClaimGift(p, today, k);
                    app.Save();
                    Sound.I?.Play("gift_open");
                    // reveal every box: the picked one big, the others faded (no second pick, no ad)
                    for (int j = 0; j < 9; j++)
                    {
                        tiles[j].Clear();
                        var tile = El.RewardTile(boxes[j], tiles[j], j == k ? 44 : 34);
                        tiles[j].style.opacity = j == k ? 1f : 0.45f;
                        if (j == k) { tiles[j].style.backgroundColor = new Color(1f, 0.93f, 0.7f); Anim.Stamp(tile, 0.05f); }
                    }
                    hint.text = Loc.T("مبروك!");
                    ShowStreak();
                    if (p.giftStreak == 7) ui.Toast(Loc.T("سبعة أيام ورا بعض! ") + Ar.Num(Progress.GiftStreakBonus) + "+");
                    app.RefreshMap();
                });
            }
            ShowStreak();
            ui.Push(card);
        }

        public static void OfferItem(App app, Item item)
        {
            var ui = app.Ui;
            var p = app.Profile;
            int price = Progress.Price(item);
            VisualElement card = null;
            card = El.Card(ui, Progress.ItemNames[(int)item], 300, 380, () => ui.Pop(card));
            El.Img(El.ItemSprite(item), card, 80).style.marginTop = 6;
            El.Text(Progress.ItemHelp(item), "body", card, 15).style.marginTop = 8;
            BuyButton(card, price, p.coins >= price, () =>
            {
                if (!Progress.Buy(p, item)) { ui.Toast(Loc.T("ما عندك تمر كافي")); return; }
                app.Save();
                Sound.I?.Play("coin");
                ui.Pop(card);
            });
            ui.Push(card);
        }

        public static void OfferBoost(App app, Boost boost, Action bought) => OfferBoost(app, boost, bought, app.Profile.weapon);

        public static void OfferBoost(App app, Boost boost, Action bought, Weapon w)
        {
            var ui = app.Ui;
            var p = app.Profile;
            int price = Progress.Price(boost);
            VisualElement card = null;
            card = El.Card(ui, Progress.BoostName(boost, w, p.hero), 300, 360, () => ui.Pop(card));
            El.Img(El.BoostSprite(boost, w, p.hero), card, 70).style.marginTop = 10;
            El.Text(Progress.BoostHelp(boost, w, p.hero), "body", card, 15).style.marginTop = 8;
            BuyButton(card, price, p.coins >= price, () =>
            {
                if (!Progress.Buy(p, boost)) { ui.Toast(Loc.T("ما عندك تمر كافي")); return; }
                app.Save();
                Sound.I?.Play("coin");
                ui.Pop(card);
                bought?.Invoke();
            });
            ui.Push(card);
        }

        /// <summary>None left of a special shot: what it does, and one for dates (one is used by each level played with it).</summary>
        public static void OfferSpecial(App app, Gear g, Weapon w, Action bought)
        {
            var ui = app.Ui;
            var p = app.Profile;
            int price = Progress.Price(g);
            VisualElement card = null;
            card = El.Card(ui, Progress.GearName(g, w, p.hero), 300, 390, () => ui.Pop(card));
            El.Img(El.ShotSprite(g, w, p), card, 70).style.marginTop = 10;
            El.Text(Progress.GearHelp(g), "body", card, 15).style.marginTop = 8;
            El.Text(Loc.T("خلصت. كل مستوى تلعبه فيها ياخذ وحدة"), "muted", card, 13).style.marginTop = 6;
            BuyButton(card, price, p.coins >= price, () =>
            {
                if (!Progress.Buy(p, g)) { ui.Toast(Loc.T("ما عندك تمر كافي")); return; }
                app.Save();
                Sound.I?.Play("coin");
                ui.Pop(card);
                bought?.Invoke();
            });
            ui.Push(card);
        }

        static void BuyButton(VisualElement card, int price, bool afford, Action onTap)
        {
            var b = El.Button("", onTap, afford ? "" : "btn-disabled", card);
            b.Clear();
            b.style.marginTop = 18;
            b.style.width = 200;
            El.Text(Loc.T("اشترِ"), "btn-label", b, 20);
            var pr = El.Box(null, b);
            pr.style.flexDirection = FlexDirection.Row;
            pr.style.alignItems = Align.Center;
            pr.style.marginRight = 10;
            El.Img("play/coin", pr, 11, 16);
            El.Text(Ar.Num(price), "btn-label", pr, 18).style.marginLeft = 4;
        }

        /// <summary>A new item or boost arrives with its starter supply.</summary>
        public static void NewThing(App app, Reward r, Action closed)
        {
            var ui = app.Ui;
            VisualElement card = null;
            bool item = r.kind == RewardKind.Item, special = r.kind == RewardKind.Special;
            var p = app.Profile;
            string name = item ? Progress.ItemNames[r.index] : special ? Progress.GearName((Gear)r.index, p.weapon, p.hero)
                        : Progress.BoostName((Boost)r.index, p);
            card = El.Card(ui, Loc.T("جديد!"), 300, 400, () => { ui.Pop(card); closed?.Invoke(); });
            var icon = El.Img(El.RewardIcon(r), card, 90);
            icon.style.marginTop = 6;
            Anim.Stamp(icon, 0.15f);
            El.Text(name, "h2", card, 24).style.marginTop = 4;
            El.Text(item ? Progress.ItemHelp((Item)r.index) : special ? Progress.GearHelp((Gear)r.index) : Progress.BoostHelp((Boost)r.index, p), "body", card, 15).style.marginTop = 6;
            El.Text(Loc.T("هدية: ") + Ar.Times(r.amount), "muted", card, 14).style.marginTop = 6;
            El.Button(Loc.T("يلا"), () => { ui.Pop(card); closed?.Invoke(); }, "", card).style.marginTop = 14;
            Sound.I?.Play("unlock");
            ui.Push(card);
        }

        public static void NewGear(App app, Gear g)
        {
            var ui = app.Ui;
            VisualElement card = null;
            var p = app.Profile;
            card = El.Card(ui, Loc.T("ذخيرة جديدة!"), 300, 400, () => ui.Pop(card));
            var icon = El.Img(El.ShotSprite(g, p.weapon, p), card, 100);
            icon.style.marginTop = 6;
            Anim.Stamp(icon, 0.2f);
            El.Text(Progress.GearName(g, p.weapon, p.hero), "h2", card, 24).style.marginTop = 4;
            El.Text(Progress.GearHelp(g), "body", card, 15).style.marginTop = 6;
            if (Progress.IsSpecial(g)) El.Text(Loc.T("هدية: ") + Ar.Times(Progress.StarterSupply), "h3", card, 15).style.marginTop = 6;
            El.Text(Loc.T(Progress.IsSpecial(g) ? "اختارها من بطاقة المستوى، كل مستوى ياخذ وحدة" : "اختارها من بطاقة المستوى"), "muted", card, 13).style.marginTop = 6;
            El.Button(Loc.T("يلا"), () => ui.Pop(card), "", card).style.marginTop = 14;
            Sound.I?.Play("unlock");
            ui.Push(card);
        }
    }
}
