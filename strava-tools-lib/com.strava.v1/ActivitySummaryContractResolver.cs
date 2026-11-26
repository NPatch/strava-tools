using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Reflection;

namespace com.strava.v1
{
    public class ActivitySummaryContractResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            var prop = base.CreateProperty(member, memberSerialization);

            // PropertyName is the JSON key after any [JsonProperty] renaming
            if (prop.PropertyName == "moving_time"
                || prop.PropertyName == "elapsed_time")
            {
                prop.PropertyName += "_raw";
            }

            if (prop.PropertyName == "suffer_score" && prop.PropertyType == typeof(System.Double))
                prop.Converter = new NullAsZeroDoubleConverter();

            if (prop.PropertyName == "start_date_local")
            {
                prop.PropertyName = "start_date_local_raw";
                prop.Converter = new LocalDateTimeStringConverter();
            }

            if (prop.PropertyName == "distance")
            {
                prop.PropertyName = "distance_raw";
            }

            return prop;
        }
    }
}
