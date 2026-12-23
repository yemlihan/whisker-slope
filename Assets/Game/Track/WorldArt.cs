using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.Track
{
    /// Which scenery props each world uses. Keys missing from the ArtRegistry are skipped, so the old placeholders still work.
    public static class WorldArt
    {
        static readonly string[][] Buildings =
        {
            new[] { "wb_c1", "wb_c2", "wb_c3", "wb_c4", "wb_c5", "wb_c6", "wb_c7", "wb_c8", "wb_c9" }, null, null, null
        };
        static readonly string[][] Trees =
        {
            new[] { "wt_c1", "wt_c2", "wt_c3" },
            new[] { "wt_k1", "wt_k2", "wt_k3", "wt_k1" },      // summer mountain: the real Conifers [BOTD] pines
            new[] { "wt_k1", "wt_k2", "wt_k3" },
            null
        };
        static readonly string[][] Rocks =
        {
            null,
            new[] { "wr_m1", "wr_m2", "wr_m3", "wr_m4", "wr_m5" },
            new[] { "wr_g1", "wr_g2", "wr_g3", "wr_g4" },
            null
        };
        static readonly string[][] Small =
        {
            null,
            new[] { "wg_1", "wg_2", "wg_3" },
            null,
            new[] { "wi_toilet", "wi_sink", "wi_tub", "wi_shower", "wi_cabinet", "wi_mirror" }
        };

        static readonly Dictionary<string, string[]> cache = new Dictionary<string, string[]>();

        static string[] Valid(string[][] src, string tag, int world)
        {
            string ck = tag + world;
            string[] r;
            if (cache.TryGetValue(ck, out r)) return r;
            List<string> ok = new List<string>();
            string[] a = src[world];
            ArtRegistry reg = Art.Registry;
            if (a != null && reg != null) foreach (string k in a) if (reg.FindProp(k) != null) ok.Add(k);
            r = ok.Count > 0 ? ok.ToArray() : null;
            cache[ck] = r;
            return r;
        }

        public static string[] BuildingsOf(int w) { return Valid(Buildings, "b", w); }
        public static string[] TreesOf(int w) { return Valid(Trees, "t", w); }
        public static string[] RocksOf(int w) { return Valid(Rocks, "r", w); }
        public static string[] SmallOf(int w) { return Valid(Small, "s", w); }
        public static bool Has(int w) { return RocksOf(w) != null || SmallOf(w) != null || BuildingsOf(w) != null; }
    }
}
