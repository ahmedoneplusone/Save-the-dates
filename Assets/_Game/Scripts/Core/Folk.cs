using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// The حارة's people (update 1.7): the regulars already on the map get a name, a job and things to say. The weekly
    /// moment (Moments) features one of them. Lines only, drawn with the town art the game already ships.
    /// </summary>
    public static class Folk
    {
        public sealed class Person
        {
            public string id;         // the sprite under Art/town or Art/goat, and the key
            public string sprite;
            public string name;        // Arabic; Loc.T gives the English
            public string job;
            public string[] tips;      // things they say / bits of advice, one shown at a time
        }

        public static readonly IReadOnlyList<Person> People = new[]
        {
            new Person { id = "grandpa", sprite = "town/grandpa", name = "جدّي", job = "حكواتي الحارة",
                tips = new[] { "خلّك هادي وصوّب زين، التمر ما يروح", "أيام زمان كنا نلعب بالحصى من بعد المغرب", "العنز ذيك أذكى مما تظن، لا تغفل عنها" } },
            new Person { id = "umsaad", sprite = "town/umsaad", name = "أم سعد", job = "أم الحارة",
                tips = new[] { "كُل تمرك قبل لا يوصل العنز!", "تعال خذ لك فنجال قبل تلعب", "لا تنسى تمشّي الكورة على الجدار، ترتد وتكسر أكثر" } },
            new Person { id = "coffee", sprite = "town/coffee", name = "أبو خالد", job = "القهوجي",
                tips = new[] { "دلّتي ما تبرد، والحارة ما تنام", "الرمية الطويلة تكسر صفّين، جرّبها", "من يشرب قهوتي يصوّب أحسن، أكيد" } },
            new Person { id = "goat", sprite = "goat/calm", name = "العنز", job = "ألد الخصوم",
                tips = new[] { "مااااع... (تبيلك التمر كله)", "كل ما تخطّي، أقرب للتمر", "ما راح أرحم ولا تمرة!" } },
        };

        public static Person Find(string id)
        {
            foreach (var f in People) if (f.id == id) return f;
            return People[0];
        }
    }
}
