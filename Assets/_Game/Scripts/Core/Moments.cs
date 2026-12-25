using System;

namespace Alhaq.Core
{
    /// <summary>
    /// «لقطة الأسبوع» (update 1.7): a small moment from the حارة each week — a person doing their thing and a line to
    /// go with it, like «حمودي، تعال العشا!». Opening it the first time each week gives a few dates. It rotates by the
    /// week's number, so it needs no server and is the same for everyone.
    /// </summary>
    public static class Moments
    {
        public sealed class Moment
        {
            public string folk;        // whose moment it is (Folk.id)
            public string title;       // Arabic; Loc.T gives the English
            public string line;        // what is said
        }

        public static readonly Moment[] All =
        {
            new Moment { folk = "umsaad", title = "العشا جاهز", line = "حمودي، رؤيا... تعالوا العشا!" },
            new Moment { folk = "coffee", title = "يوم القهوة", line = "اليوم القهوة على حساب الحارة، تفضلوا" },
            new Moment { folk = "grandpa", title = "سواليف جدّي", line = "تعالوا أحكي لكم عن صرام زماااان" },
            new Moment { folk = "goat", title = "العنز زعلانة", line = "مااااع! وين تمري؟" },
            new Moment { folk = "umsaad", title = "ريحة الهيل", line = "القهوة بالهيل، والتمر السكري... بسم الله" },
            new Moment { folk = "grandpa", title = "ليلة القمر", line = "الليلة القمر بدر، أحلى وقت للعب" },
        };

        public const int OpenAfter = 4;        // after a few levels, so new players meet the حارة first
        public const int Dates = 50;           // the little gift for looking in each week

        public static bool Open(Profile p) => Progress.HighestBeaten(p) >= OpenAfter;

        /// <summary>This week's moment, by the week number so it is steady all week and the same for everyone.</summary>
        public static Moment ThisWeek(DateTime local) => All[((Progress.WeekNumber(local) % All.Length) + All.Length) % All.Length];

        public static bool GiftReady(Profile p, DateTime local) => p.momentWeek != Progress.WeekKey(local);

        /// <summary>Takes this week's few dates, once. Returns what was given (0 if already taken).</summary>
        public static int Claim(Profile p, DateTime local)
        {
            if (!GiftReady(p, local)) return 0;
            p.momentWeek = Progress.WeekKey(local);
            p.coins += Dates;
            return Dates;
        }
    }
}
