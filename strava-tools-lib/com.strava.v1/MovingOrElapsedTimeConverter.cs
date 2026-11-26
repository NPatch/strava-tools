using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;

namespace com.strava.v1
{
    public class MovingOrElapsedTimeConverter : JsonConverter<int>
    {
        public override int ReadJson(JsonReader reader, Type objectType, int existingValue,
                                     bool hasExistingValue, JsonSerializer serializer)
        {
            // Read the raw token however you need
            JToken token = JToken.Load(reader);

            string raw_value = token.ToString();
            string[] split_tokens = raw_value.Split(':');

            int hours = 0, minutes = 0, seconds = 0;

            if(split_tokens.Length == 3)
            {
                hours = int.Parse(split_tokens[0]);
                minutes = int.Parse(split_tokens[1]);
                seconds = int.Parse(split_tokens[2]);
            }
            else if(split_tokens.Length == 2)
            {
                minutes = int.Parse(split_tokens[0]);
                seconds = int.Parse(split_tokens[1]);
            }

            seconds += minutes * 60 + hours * 3600;

            return seconds;
        }

        public override void WriteJson(JsonWriter writer, int value, JsonSerializer serializer)
        {

        }
    }
}
