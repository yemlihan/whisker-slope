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
            new[] { "wb_c1", "wb_c2", "wb_c3", "wb_c4", "wb_c5", "wb_c6", "wb_c7", "wb_c8", "wb_c9" }, null, new[] { "wb_s1", "wb_s2", "wb_s3", "wb_s4" }, null
        };
        static readonly string[][] Trees =
        {
            new[] { "wt_c1", "wt_c2", "wt_c3" },
            new[] { "wt_k1", "wt_k2", "wt_k3", "wt_k1" },      // summer mountain: the real Conifers [BOTD] pines
            new[] { "wt_s1", "wt_s2", "wt_s3", "wt_s4", "wt_s5", "wt_s6", "wt_k1", "wt_k2" },   // snow world: snowy pines, conifers as filler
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
            new[] { "ws_sn1", "ws_sn2", "ws_sn3", "ws_sn4", "ws_sn5", "ws_sn2", "ws_sn3" },
            new[] { "wi_w_tub", "wi_w_toilet", "wi_w_sink", "wi_w_cabinet", "wi_w_shower", "wi_w_laundry", "wi_w_bucket", "wi_w_mirror", "wi_toilet", "wi_sink", "wi_tub", "wi_shower", "wi_cabinet", "wi_mirror", "wi_p_tub", "wi_p_toilet", "wi_p_vanity", "wi_p_spray", "wi_k_island", "wi_k_stool", "wi_k_coffee", "wi_k_micro" }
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
