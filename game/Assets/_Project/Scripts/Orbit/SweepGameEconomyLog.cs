using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        void FlushEconomyLog()
        {
            if (botWatch || sim.S.economy == null || sim.S.economy.Count == 0) return;
            try
            {
                string path = Path.Combine(Path.GetDirectoryName(PlayLogPath), "economy.tsv");
                var text = new StringBuilder();
                if (!File.Exists(path)) text.AppendLine("기록시각\t회사\t순번\t판\t궤도\t청구서\t출동누적초\t사건\t금액\t현금\t내용");
                foreach (var e in sim.S.economy)
                    text.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append('\t').Append(e.company).Append('\t').Append(e.seq)
                        .Append('\t').Append(e.run).Append('\t').Append(e.orbit).Append('\t').Append(e.bill)
                        .Append('\t').Append(e.seconds.ToString("F2", CultureInfo.InvariantCulture)).Append('\t').Append(e.kind)
                        .Append('\t').Append(e.amount.ToString("F2", CultureInfo.InvariantCulture)).Append('\t').Append(e.cash.ToString("F2", CultureInfo.InvariantCulture))
                        .Append('\t').Append((e.detail ?? "").Replace('\t', ' ').Replace('\n', ' ')).AppendLine();
                File.AppendAllText(path, text.ToString()); sim.S.economy.Clear();
            }
            catch (Exception ex) { Debug.LogWarning("Economy log: " + ex.Message); }
        }
    }
}
