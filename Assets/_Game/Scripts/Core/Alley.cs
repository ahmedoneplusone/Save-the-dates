using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// «حارتي» (update 1.7): your own alley, built up with dates. Each piece you buy stays in the scene, so the dates
    /// you pile up after the level path have somewhere to go. Pieces are placed at fixed spots and drawn with the town
    /// art the game already ships; nothing here is sold for money.
    /// </summary>
    public static class Alley
    {
        public sealed class Piece
        {
            public int bit;          // its place in Profile.alleyBuilt
            public string id;
            public string sprite;     // under Art/town
            public string name;       // Arabic; Loc.T gives the English
            public int price;         // dates
            public float x, y, h;     // in the 320 x 196 alley scene: the foot point (x,y) and the drawn height h
        }

        /// <summary>The pieces, cheapest first, so the alley fills from the ground up.</summary>
        public static readonly IReadOnlyList<Piece> Pieces = new[]
        {
            new Piece { bit = 0, id = "mat",      sprite = "town/date_mat",   name = "مجلس الحارة", price = 150,  x = 150, y = 184, h = 30 },
            new Piece { bit = 1, id = "palm",     sprite = "town/palm_small", name = "نخلة",        price = 250,  x = 42,  y = 182, h = 70 },
            new Piece { bit = 2, id = "house1",   sprite = "town/house_1",    name = "بيت الطين",   price = 400,  x = 92,  y = 152, h = 64 },
            new Piece { bit = 3, id = "lantern",  sprite = "town/lantern",    name = "فانوس",       price = 300,  x = 236, y = 118, h = 44 },
            new Piece { bit = 4, id = "house2",   sprite = "town/house_2",    name = "بيت الجيران",  price = 550,  x = 236, y = 152, h = 60 },
            new Piece { bit = 5, id = "fire",     sprite = "town/campfire",   name = "نار الكشتة",  price = 350,  x = 158, y = 185, h = 34 },
            new Piece { bit = 6, id = "cat",      sprite = "town/cat1",       name = "قط الحارة",   price = 200,  x = 196, y = 185, h = 26 },
            new Piece { bit = 7, id = "tower",    sprite = "town/tower",      name = "برج طيني",    price = 700,  x = 286, y = 152, h = 74 },
            new Piece { bit = 8, id = "goat",     sprite = "town/goat1",      name = "عنز أليفة",   price = 450,  x = 112, y = 185, h = 32 },
            new Piece { bit = 9, id = "balloon",  sprite = "town/balloon1",   name = "بالون",       price = 600,  x = 64,  y = 74,  h = 46 },
        };

        public const int OpenAfter = 10;      // after the player has some dates to spend

        public static bool Open(Profile p) => Progress.HighestBeaten(p) >= OpenAfter;
        public static bool Owns(Profile p, Piece piece) => (p.alleyBuilt & (1 << piece.bit)) != 0;
        public static int Built(Profile p)
        {
            int n = 0;
            foreach (var pc in Pieces) if (Owns(p, pc)) n++;
            return n;
        }
        public static bool AllBuilt(Profile p) => Built(p) == Pieces.Count;

        /// <summary>Buys a piece with dates. Returns false if it is already up or the player is short.</summary>
        public static bool Buy(Profile p, Piece piece)
        {
            if (Owns(p, piece) || !Progress.Spend(p, piece.price)) return false;
            p.alleyBuilt |= 1 << piece.bit;
            return true;
        }
    }
}
