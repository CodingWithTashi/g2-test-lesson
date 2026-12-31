using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace G2.Core
{
    public enum Severity { Minor, Major, Critical }

    public sealed class FaultDef
    {
        public string Code = "", Category = "", Basis = "";
        public Severity Severity;
    }

    /// <summary>Every number and mistake used in scoring, read from rules.json. A missing id is an error, never a silent default.</summary>
    public sealed class RuleSet
    {
        readonly JObject _rules;
        readonly Dictionary<string, FaultDef> _faults = new Dictionary<string, FaultDef>();
        /// <summary>Ids that code has read. Tests compare this with the used_in_scoring flags.</summary>
        public readonly HashSet<string> Read = new HashSet<string>();

        public RuleSet(string json)
        {
            var root = JObject.Parse(json);
            _rules = (JObject)root["rules"];
            foreach (var p in ((JObject)root["faults"]).Properties())
                _faults[p.Name] = new FaultDef
                {
                    Code = p.Name,
                    Category = (string)p.Value["category"],
                    Basis = (string)p.Value["basis"],
                    Severity = (Severity)Enum.Parse(typeof(Severity), (string)p.Value["severity"], true)
                };
        }

        public IEnumerable<FaultDef> Faults => _faults.Values;
        public FaultDef Fault(string code) => _faults.TryGetValue(code, out var f) ? f : throw new KeyNotFoundException("rules.json has no fault '" + code + "'");
        public double Num(string id) => Value(id).Value<double>();
        /// <summary>Upper end of a [low, high] range.</summary>
        public double High(string id) => Value(id)[1].Value<double>();

        JToken Value(string id)
        {
            var r = _rules[id] ?? throw new KeyNotFoundException("rules.json has no rule '" + id + "'");
            Read.Add(id);
            return r["value"];
        }
    }
}
