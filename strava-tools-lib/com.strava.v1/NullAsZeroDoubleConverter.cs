using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;

namespace com.strava.v1
{
    public class NullAsZeroDoubleConverter : JsonConverter<double>
    {
        public override double ReadJson(JsonReader reader, Type objectType, double existingValue,
                                     bool hasExistingValue, JsonSerializer serializer)
        {
            // Read the raw token however you need
            JToken token = JToken.Load(reader);

            try
            {
                return token.Value<double>();
            }
            catch (Exception)
            {
                return 0.0;
            }
        }

        public override void WriteJson(JsonWriter writer, double value, JsonSerializer serializer)
        {

        }
    }
}
