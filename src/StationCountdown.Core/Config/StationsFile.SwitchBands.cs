using StationCountdown.Core.Model;
using StationCountdown.Core.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace StationCountdown.Core.Config;

/// <summary><c>stations.yaml</c> の <c>switchBands</c>（時間帯で駅・方面を切り替えるバンド、#7）の読み書きと検証。</summary>
public static partial class StationsFile
{
    private static List<SwitchBandConfig> ParseSwitchBands(YamlNodeReader r, YamlMappingNode root, HashSet<string> stationIds)
    {
        var result = new List<SwitchBandConfig>();
        if (r.GetSequence(root, "switchBands", required: false) is not { } seq)
            return result;

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in seq.Children)
        {
            if (item is not YamlMappingNode map)
            {
                r.Error(item, "switchBands の要素は「キー: 値」の形で書いてください。");
                continue;
            }

            r.RejectUnknownKeys(map, "id", "name", "rules", "otherwise");

            var idNode = r.GetScalarNode(map, "id", required: true);
            if (idNode is not null && r.Check(idNode, StationRules.CheckId(idNode.Value!))
                && !seenIds.Add(idNode.Value!))
                r.Error(idNode, StationRules.DuplicateSwitchBandId(idNode.Value!));

            var name = GetNotBlank(r, map, "name");
            var rules = ParseSwitchRules(r, map, stationIds);

            string? otherwise = null;
            var otherwiseOk = true;
            if (r.GetScalarNode(map, "otherwise", required: false) is { } otherwiseNode)
            {
                otherwise = otherwiseNode.Value!;
                otherwiseOk = r.Check(otherwiseNode,
                    stationIds.Contains(otherwise) ? null : StationRules.MissingOtherwiseStation(otherwise));
            }

            if (idNode is not null && name is not null && rules is not null && otherwiseOk)
                result.Add(new SwitchBandConfig(idNode.Value!, name, rules, otherwise));
        }
        return result;
    }

    /// <summary>誤りがあれば null。</summary>
    private static List<SwitchRule>? ParseSwitchRules(YamlNodeReader r, YamlMappingNode band, HashSet<string> stationIds)
    {
        if (r.GetSequence(band, "rules", required: true) is not { } seq)
            return null;
        if (seq.Children.Count == 0)
        {
            r.Error(seq, StationRules.EmptySwitchRules);
            return null;
        }

        var result = new List<SwitchRule>();
        var ok = true;
        foreach (var item in seq.Children)
        {
            if (item is not YamlMappingNode map)
            {
                r.Error(item, "rules の要素は { days: [weekday], from: \"05:00\", to: \"11:00\", station: 駅の id } の形で書いてください。");
                ok = false;
                continue;
            }

            r.RejectUnknownKeys(map, "days", "from", "to", "station");

            var days = ParseSwitchDays(r, map);
            var from = ParseTime(r, map, "from");
            var to = ParseTime(r, map, "to");
            var timesOk = from is not null && to is not null && r.Check(map, StationRules.CheckFromTo(from.Value, to.Value));

            var stationNode = r.GetScalarNode(map, "station", required: true);
            var stationOk = stationNode is not null
                && r.Check(stationNode, stationIds.Contains(stationNode.Value!) ? null : StationRules.MissingRuleStation(stationNode.Value!));

            if (days is not null && timesOk && stationOk)
                result.Add(new SwitchRule(days.Value, from!.Value, to!.Value, stationNode!.Value!));
            else
                ok = false;
        }
        return ok ? result : null;
    }

    /// <summary><c>days</c>（省略できる）。省略なら毎日、誤りがあれば null。</summary>
    private static SwitchDays? ParseSwitchDays(YamlNodeReader r, YamlMappingNode rule)
    {
        if (r.GetNode(rule, "days", required: false) is null)
            return SwitchDays.All;
        if (r.GetSequence(rule, "days", required: false) is not { } seq)
            return null;
        if (seq.Children.Count == 0)
        {
            r.Error(seq, StationRules.EmptySwitchDays);
            return null;
        }

        var days = SwitchDays.None;
        var ok = true;
        foreach (var node in r.ScalarItems(seq, "days").ToList())
        {
            if (!StationRules.TryParseSwitchDay(node.Value!, out var day))
            {
                r.Error(node, StationRules.BadSwitchDay(node.Value!));
                ok = false;
            }
            else if ((days & day) != 0)
            {
                r.Error(node, StationRules.DuplicateSwitchDay(node.Value!));
                ok = false;
            }
            else
                days |= day;
        }
        return ok && seq.Children.All(c => c is YamlScalarNode) ? days : null;
    }

    private static TimeOnly? ParseTime(YamlNodeReader r, YamlMappingNode rule, string key)
    {
        if (r.GetScalarNode(rule, key, required: true) is not { } node)
            return null;
        if (StationRules.TryParseTime(node.Value!, out var time))
            return time;

        r.Error(node, StationRules.BadTime(key, node.Value!));
        return null;
    }

    private static void ValidateSwitchBands(StationsDocument doc, Action<string?> check)
    {
        var stationIds = doc.Stations.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var band in doc.SwitchBands)
        {
            var idError = StationRules.CheckId(band.Id);
            check(idError);
            if (idError is null && !seenIds.Add(band.Id))
                check(StationRules.DuplicateSwitchBandId(band.Id));

            check(StationRules.CheckNotBlank("name", band.Name));
            if (band.Rules.Count == 0)
                check(StationRules.EmptySwitchRules);

            foreach (var rule in band.Rules)
            {
                if (rule.Days == SwitchDays.None)
                    check(StationRules.EmptySwitchDays);
                check(StationRules.CheckFromTo(rule.From, rule.To));
                if (!stationIds.Contains(rule.StationId))
                    check(StationRules.MissingRuleStation(rule.StationId));
            }

            if (band.Otherwise is { } otherwise && !stationIds.Contains(otherwise))
                check(StationRules.MissingOtherwiseStation(otherwise));
        }
    }

    private static YamlSequenceNode SerializeSwitchBands(IReadOnlyList<SwitchBandConfig> bands)
    {
        var seq = new YamlSequenceNode();
        foreach (var band in bands)
        {
            var rules = new YamlSequenceNode();
            foreach (var rule in band.Rules)
            {
                var map = new YamlMappingNode { Style = MappingStyle.Flow };
                if (rule.Days != SwitchDays.All)
                    map.Add("days", new YamlSequenceNode(StationRules.SwitchDayNamesOf(rule.Days).Select(n => (YamlNode)Plain(n))) { Style = SequenceStyle.Flow });
                map.Add("from", Quoted(StationRules.FormatTime(rule.From)));
                map.Add("to", Quoted(StationRules.FormatTime(rule.To)));
                map.Add("station", Plain(rule.StationId));
                rules.Add(map);
            }

            var node = new YamlMappingNode
            {
                { "id", Plain(band.Id) },
                { "name", Plain(band.Name) },
                { "rules", rules },
            };
            if (band.Otherwise is { } otherwise)
                node.Add("otherwise", Plain(otherwise));
            seq.Add(node);
        }
        return seq;
    }

    // 05:00 を引用符なしで書くと、YAML 1.1 の読み手には 60 進数（300）に見えることがあるので、時刻は必ず引用符で囲む。
    private static YamlScalarNode Quoted(string value) => new(value) { Style = ScalarStyle.DoubleQuoted };
}
