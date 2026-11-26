using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StravaTools;
using System;

namespace com.strava.v1
{
    public class LocalDateTimeStringConverter : JsonConverter<string>
    {
        public override string ReadJson(JsonReader reader, Type objectType, string existingValue,
                                     bool hasExistingValue, JsonSerializer serializer)
        {
            // Read the raw token however you need
            JToken token = JToken.Load(reader);
            string raw_dt_seconds = token.Value<string>();
            long.TryParse(raw_dt_seconds, out long total_seconds);
            DateTime dt_local = CommonUtilities.GetTimestamp(total_seconds);
            return dt_local.ToString("dd/MM/yyyy hh:mm");
        }

        public override void WriteJson(JsonWriter writer, string value, JsonSerializer serializer)
        {

        }
    }
}
