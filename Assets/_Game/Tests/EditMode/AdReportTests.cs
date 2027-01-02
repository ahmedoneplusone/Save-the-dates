using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>A player's report about an ad: the codes the phone keeps, and the mail they go into.</summary>
    public class AdReportTests
    {
        static readonly DateTime At = new DateTime(2027, 3, 10, 18, 5, 0, DateTimeKind.Utc);

        [Test]
        public void TheLastThreeAdsAreKeptNewestFirst()
        {
            string list = null;
            for (int i = 1; i <= 5; i++) list = AdReport.Seen(list, At.AddMinutes(i), "code" + i);
            Assert.AreEqual("2027-03-10 18:10|code5\n2027-03-10 18:09|code4\n2027-03-10 18:08|code3", list);
        }

        [Test]
        public void AnAdThatNeverOpenedIsTakenOffAgain()
        {
            string list = AdReport.Seen(AdReport.Seen("", At, "first"), At, "second");
            Assert.AreEqual("2027-03-10 18:05|first", AdReport.NotSeen(list));
            Assert.AreEqual("", AdReport.NotSeen(""));
            Assert.AreEqual("", AdReport.NotSeen(null));
        }

        [Test]
        public void ACodeCannotBreakTheList()
        {
            string list = AdReport.Seen(AdReport.Seen("", At, "good"), At, "a\n|b\r");
            Assert.AreEqual("2027-03-10 18:05|ab\n2027-03-10 18:05|good", list);
            Assert.AreEqual("2027-03-10 18:05|", AdReport.Seen("", At, null), "an ad without a code still counts");
        }

        [Test]
        public void TheReportHasTheQuestionTheGameThePhoneAndEveryCode()
        {
            string list = AdReport.Seen(AdReport.Seen("", At, null), At.AddHours(1), "CLXyz-12_ab");
            string body = AdReport.Body("السؤال؟", "خلّها", "الحق التمر 1.7.6", "iPhone17,1, iOS 26.2", list);
            StringAssert.StartsWith("السؤال؟\n\n", body);
            StringAssert.Contains("\nGame: الحق التمر 1.7.6\nPhone: iPhone17,1, iOS 26.2\n", body);
            StringAssert.Contains("\n2027-03-10 19:05 UTC, ad response ID:\nCLXyz-12_ab\n", body);
            StringAssert.Contains("\n2027-03-10 18:05 UTC, ad response ID:\n(Google gave none)\n", body);
            StringAssert.Contains("No ad has been shown", AdReport.Body("", "", "", "", ""));
        }

        [Test]
        public void TheMailLinkOpensWithTheSameWords()
        {
            string subject = "Ad report: الحق التمر", body = AdReport.Body("وش؟ & كيف", "خلّها", "g", "p", AdReport.Seen("", At, "x+y/z="));
            string link = AdReport.Link("reports@example.com", subject, body);
            StringAssert.StartsWith("mailto:reports@example.com?subject=", link);
            int at = link.IndexOf("&body=", StringComparison.Ordinal);
            Assert.AreEqual(subject, Uri.UnescapeDataString(link.Substring(link.IndexOf('=') + 1, at - link.IndexOf('=') - 1)));
            Assert.AreEqual(body, Uri.UnescapeDataString(link.Substring(at + 6)).Replace("\r\n", "\n"));
            foreach (char c in link) Assert.Less((int)c, 128, "iPhones refuse an address with letters that are not escaped");
            Assert.Less(link.Length, 2000);
        }
    }
}
