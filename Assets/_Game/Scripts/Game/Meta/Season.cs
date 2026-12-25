using System;
using Alhaq.Core;
using System.Globalization;

namespace Alhaq.Game.Meta
{
    public enum Season { None, Ramadan, Eid, NationalDay, FoundingDay }

    /// <summary>
    /// Seasonal decorations for limited dates: رمضان (lanterns everywhere, a crescent), the two Eids (balloons), اليوم الوطني
    /// (23 September) and يوم التأسيس (22 February) with green-and-white bunting and green dates. The Hijri dates come
    /// from the Umm al-Qura calendar, the one Saudi Arabia uses, so Ramadan and the Eids land on the right days every year.
    /// </summary>
    public static class Seasons
    {
        /// <summary>For testing: forces a season (null = follow the date).</summary>
        public static Season? Override;

        static readonly UmAlQuraCalendar Hijri = new UmAlQuraCalendar();

        public static Season Now => Of(DateTime.Now);

        public static Season Of(DateTime local)
        {
            if (Override.HasValue) return Override.Value;
            var d = local.Date;
            if (d.Month == 9 && d.Day >= 19 && d.Day <= 27) return Season.NationalDay;
            if (d.Month == 2 && d.Day >= 19 && d.Day <= 25) return Season.FoundingDay;
            try
            {
                if (d < Hijri.MinSupportedDateTime || d > Hijri.MaxSupportedDateTime) return Season.None;
                int month = Hijri.GetMonth(d), day = Hijri.GetDayOfMonth(d);
                if (month == 9) return Season.Ramadan;
                if (month == 10 && day <= 4) return Season.Eid;                 // عيد الفطر
                if (month == 12 && day >= 9 && day <= 13) return Season.Eid;   // عيد الأضحى, from يوم عرفة
            }
            catch (Exception) { }
            return Season.None;
        }

        /// <summary>The greeting on the map's ribbon.</summary>
        public static string Greeting(Season s, DateTime local)
        {
            switch (s)
            {
                case Season.Ramadan: return Loc.T("رمضان كريم");
                case Season.Eid: return Loc.T("عيدكم مبارك");
                case Season.NationalDay: return Loc.T("اليوم الوطني ") + UI.Ar.Digits(local.Year - 1930);
                case Season.FoundingDay: return Loc.T("يوم التأسيس، يوم بدينا");
                default: return "";
            }
        }

        public static bool Green(Season s) => s == Season.NationalDay || s == Season.FoundingDay;
    }
}
