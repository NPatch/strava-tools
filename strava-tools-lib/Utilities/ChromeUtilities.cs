using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;

namespace StravaTools.Utilities.Browser
{
    public class ChromeUtilities
    {
        public static string QueryProfileDirectoryFromName(string user_data_dir, string profile_name)
        {
            FileInfo local_state_fi = new FileInfo(Path.Combine(user_data_dir,"Local State"));
            dynamic local_state = JsonConvert.DeserializeObject(File.ReadAllText(local_state_fi.FullName));

            string profile_directory = "";

            dynamic profile = local_state.profile;
            dynamic info_cache = profile.info_cache;
            
            foreach (dynamic item in info_cache)
            {
                dynamic item_value = item.Value;

                if (item_value.name == profile_name)
                {
                    profile_directory = item.Name;
                }
            }

            return profile_directory;
        }

        public static string QueryProfileDirectoryFromName2(string user_data_dir, string profile_name)
        {
            string path = Path.Combine(user_data_dir, "Local State");

            JObject local_state;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var sr = new StreamReader(fs))
            using (var reader = new JsonTextReader(sr))
            {
                local_state = JObject.Load(reader);
            }

            if (local_state.SelectToken("profile.info_cache") is not JObject info_cache)
                return "";

            foreach (var prop in info_cache.Properties())
            {
                if (prop.Value["name"]?.ToString() == profile_name)
                    return prop.Name;
            }

            return "";
        }

        public static string QueryUBlockLitePath2(string user_data_dir, string profile_directory, string extension_id)
        {
            string UBlockVersionPath = "";

            DirectoryInfo profile_path = new DirectoryInfo(Path.Combine(user_data_dir, profile_directory));
            FileInfo preferences_file = profile_path.GetFiles("Secure Preferences", SearchOption.TopDirectoryOnly).FirstOrDefault();
            if (preferences_file != null)
            {
                JObject secure_preferences;
                using (var fs = new FileStream(preferences_file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs))
                using (var reader = new JsonTextReader(sr))
                {
                    secure_preferences = JObject.Load(reader);
                }

                if (secure_preferences.SelectToken($"extensions.settings.{extension_id}") is not JObject extension)
                    return "";

                if (extension != null)
                {
                    UBlockVersionPath = extension.SelectToken("path").ToString();
                }
            }

            return UBlockVersionPath;
        }

        public static string QueryUBlockLitePath(string user_data_dir, string profile_directory, string extension_id)
        {
            string UBlockVersionPath = "";

            DirectoryInfo profile_path = new DirectoryInfo(Path.Combine(user_data_dir, profile_directory));
            FileInfo preferences_file = profile_path.GetFiles("Secure Preferences", SearchOption.TopDirectoryOnly).FirstOrDefault();
            if (preferences_file != null)
            {
                dynamic preferences = JsonConvert.DeserializeObject(File.ReadAllText(preferences_file.FullName));

                dynamic extension = preferences.extensions.settings[extension_id];

                if (extension != null)
                {
                    UBlockVersionPath = extension.path;
                }
            }

            return UBlockVersionPath;
        }
    }
}
