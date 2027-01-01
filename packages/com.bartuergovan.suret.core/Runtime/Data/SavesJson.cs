using Newtonsoft.Json;
using Suret.Core;

namespace Suret.Data
{
    /// <summary>Saves as text. A field that an older version did not know keeps its first value, so old saves stay readable.</summary>
    public static class SavesJson
    {
        public static string Write(Saves saves) => JsonConvert.SerializeObject(saves, Formatting.Indented, Settings);

        public static Saves Read(string json) => JsonConvert.DeserializeObject<Saves>(json, Settings) ?? new Saves();

        private static JsonSerializerSettings Settings => new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            // Without this a list that starts filled would be read twice: its first value and the saved one after it.
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };
    }
}
