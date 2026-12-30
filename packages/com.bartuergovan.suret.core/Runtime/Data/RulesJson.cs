using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Suret.Core;

namespace Suret.Data
{
    /// <summary>Turns suret-rules.json into <see cref="Rules"/>. The file is written by tools/export_rules.js, not by hand.</summary>
    public static class RulesJson
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false } },
            // A misspelled or forgotten field should stop the build, not become a silent zero.
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        public static Rules Read(string json) => JsonConvert.DeserializeObject<Rules>(json, Settings)!;
    }
}
