using Newtonsoft.Json;

namespace Moimo.Cloud
{
    public class UserEntry
    {
        [JsonProperty("id")]
        public string id;

        [JsonProperty("player_name")]
        public string playerName;
    }
}