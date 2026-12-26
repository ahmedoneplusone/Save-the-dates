using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>One reminder to put on the phone: when, and what it says.</summary>
    public struct Reminder
    {
        public DateTime at;          // local time
        public string title, text;
        public Reminder(DateTime at, string title, string text) { this.at = at; this.title = title; this.text = text; }
    }

    /// <summary>
    /// The phone's reminders (update 1.7, the developer's go-ahead of 15 November 2026), worked out whenever the game goes to
    /// the background and cleared when it comes back. Kept gentle for a game kids play: none before the first levels are
    /// behind the player (Missions.OpenAfter), none at night (afternoon or early evening only, local time), never more than
    /// one a day, and only three ahead: the next daily gift with the new missions, then a nudge after three days away and
    /// another after a week. They are scheduled on the phone itself; nothing goes through a server.
    /// </summary>
    public static class Reminders
    {
        public const int GiftHour = 17, GiftMinute = 30, AwayHour = 18;

        public static bool Open(Profile p) => p.notify && p.notifyAsked && Progress.HighestBeaten(p) >= Missions.OpenAfter;

        public static List<Reminder> For(Profile p, DateTime now)
        {
            var l = new List<Reminder>();
            if (!Open(p)) return l;
            string today = Progress.DayKey(now);
            DateTime giftToday = now.Date.AddHours(GiftHour).AddMinutes(GiftMinute);
            // the daily gift: today if it is still waiting and the evening has not come yet, otherwise tomorrow
            DateTime gift = p.giftDay != today && now < giftToday.AddMinutes(-30) ? giftToday : giftToday.AddDays(1);
            l.Add(new Reminder(gift, "هديتك اليومية جاهزة", "ومهمات اليوم الجديدة تنتظرك. تعال الحق التمر!"));
            // away for a while: three days, then a week (each on its own day, after the gift's)
            DateTime away3 = now.Date.AddDays(3).AddHours(AwayHour), away7 = now.Date.AddDays(7).AddHours(AwayHour);
            l.Add(new Reminder(away3, "العنز قاعدة تاكل التمر!", "تعال الحقه قبل لا تخلّصه"));
            l.Add(new Reminder(away7, "حمودي ورؤيا يسألون عنك", "التمر استوى والنخل ينتظرك"));
            return l;
        }
    }
}
