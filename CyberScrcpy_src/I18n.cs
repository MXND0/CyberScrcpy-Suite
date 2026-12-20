using System;

namespace CyberScrcpy
{
    public static class I18n
    {
        public static string CurrentLang = "es";

        public static bool IsEnglish
        {
            get { return string.Equals(CurrentLang, "en", StringComparison.OrdinalIgnoreCase); }
        }

        public static string T(string es, string en)
        {
            return IsEnglish ? en : es;
        }
    }
}
