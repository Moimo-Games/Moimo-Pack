using Moimo.Modules;
using UnityEngine;

namespace Moimo.Utility
{
    public static class DateTimeExtensions
    {
        private static PackStorage storage;
        private static string language
        {
            get
            {
                storage ??= STORAGE.Get<PackStorage>();

                if (storage != null && !string.IsNullOrEmpty(storage.language))
                    return storage.language;

                return "en";
            }
        }

        /// <summary>
        /// MM:SS → 02:35
        /// </summary>
        public static string ToMinuteSecond(this float time)
        {
            time = Mathf.Max(time, 0f);

            var _minutes = Mathf.FloorToInt(time / 60f);
            var _seconds = Mathf.FloorToInt(time % 60f);

            return $"{_minutes:00}:{_seconds:00}";
        }

        /// <summary>
        /// MM:SS → 02:35
        /// </summary>
        public static string ToMinuteSecond(this int time)
        {
            time = Mathf.Max(time, 0);

            var _minutes = time / 60;
            var _seconds = time % 60;

            return $"{_minutes:00}:{_seconds:00}";
        }

        /// <summary>
        /// HH:MM → 01:25
        /// </summary>
        public static string ToHourMinute(this float time)
        {
            time = Mathf.Max(time, 0f);

            var _hours = Mathf.FloorToInt(time / 3600f);
            var _minutes = Mathf.FloorToInt((time % 3600f) / 60f);

            return $"{_hours:00}:{_minutes:00}";
        }

        /// <summary>
        /// HH:MM → 01:25
        /// </summary>
        public static string ToHourMinute(this int time)
        {
            time = Mathf.Max(time, 0);

            var _hours = time / 3600;
            var _minutes = (time % 3600) / 60;

            return $"{_hours:00}:{_minutes:00}";
        }

        /// <summary>
        /// HH:MM:SS → 01:25:42
        /// </summary>
        public static string ToHourMinuteSecond(this float time)
        {
            time = Mathf.Max(time, 0f);

            var _hours = Mathf.FloorToInt(time / 3600f);
            var _minutes = Mathf.FloorToInt((time % 3600f) / 60f);
            var _seconds = Mathf.FloorToInt(time % 60f);

            return $"{_hours:00}:{_minutes:00}:{_seconds:00}";
        }

        /// <summary>
        /// HH:MM:SS → 01:25:42
        /// </summary>
        public static string ToHourMinuteSecond(this int time)
        {
            time = Mathf.Max(time, 0);

            var _hours = time / 3600;
            var _minutes = (time % 3600) / 60;
            var _seconds = time % 60;

            return $"{_hours:00}:{_minutes:00}:{_seconds:00}";
        }

        /// <summary>
        /// MM only → 05
        /// </summary>
        public static int ToMinutes(this float time)
        {
            return Mathf.FloorToInt(Mathf.Max(time, 0f) / 60f);
        }

        /// <summary>
        /// MM only → 05
        /// </summary>
        public static int ToMinutes(this int time)
        {
            return Mathf.Max(time, 0) / 60;
        }

        /// <summary>
        /// SS only → 42
        /// </summary>
        public static int ToSeconds(this float time)
        {
            return Mathf.FloorToInt(Mathf.Max(time, 0f));
        }

        /// <summary>
        /// SS only → 42
        /// </summary>
        public static int ToSeconds(this int time)
        {
            return Mathf.Max(time, 0);
        }

        /// <summary>
        /// Stopwatch style → 2m 35s / 2m 35d
        /// </summary>
        public static string ToStopwatch(this float time)
        {
            time = Mathf.Max(time, 0f);

            var _minutes = Mathf.FloorToInt(time / 60f);
            var _seconds = Mathf.FloorToInt(time % 60f);

            bool isIndonesian = language == "id";
            string mUnit = isIndonesian ? "m" : "m";
            string sUnit = isIndonesian ? "d" : "s";

            return _minutes > 0
                ? $"{_minutes}{mUnit} {_seconds}{sUnit}"
                : $"{_seconds}{sUnit}";
        }

        /// <summary>
        /// Stopwatch style → 2m 35s / 2m 35d
        /// </summary>
        public static string ToStopwatch(this int time)
        {
            time = Mathf.Max(time, 0);

            var _minutes = time / 60;
            var _seconds = time % 60;

            bool isIndonesian = language == "id";
            string mUnit = isIndonesian ? "m" : "m";
            string sUnit = isIndonesian ? "d" : "s";

            return _minutes > 0
                ? $"{_minutes}{mUnit} {_seconds}{sUnit}"
                : $"{_seconds}{sUnit}";
        }
        
        /// <summary>
        /// Short duration → 1m / 2j / 1h / 2,1mg / 3,5bln / 1thn
        /// </summary>
        public static string ToShortDuration(this double seconds)
        {
            return ToShortDurationInternal((float)seconds);
        }

        /// <summary>
        /// Short duration → 1m / 2j / 1h / 2,1mg / 3,5bln / 1thn
        /// </summary>
        public static string ToShortDuration(this float seconds)
        {
            return ToShortDurationInternal(seconds);
        }

        /// <summary>
        /// Short duration → 1m / 2j / 1h / 2,1mg / 3,5bln / 1thn
        /// </summary>
        public static string ToShortDuration(this int seconds)
        {
            return ToShortDurationInternal(seconds);
        }

        private static string ToShortDurationInternal(float seconds)
        {
            seconds = Mathf.Max(seconds, 0f);

            bool isIndonesian = language == "id";

            const float minute = 60f;
            const float hour = 3600f;
            const float day = 86400f;
            const float week = 604800f;
            const float month = 2592000f;
            const float year = 31536000f;

            string unit;
            float value;

            if (seconds >= year)
            {
                value = seconds / year;
                unit = isIndonesian ? "thn" : "y";
            }
            else if (seconds >= month)
            {
                value = seconds / month;
                unit = isIndonesian ? "bln" : "mo";
            }
            else if (seconds >= week)
            {
                value = seconds / week;
                unit = isIndonesian ? "mg" : "w";
            }
            else if (seconds >= day)
            {
                value = seconds / day;
                unit = isIndonesian ? "h" : "d";
            }
            else if (seconds >= hour)
            {
                value = seconds / hour;
                unit = isIndonesian ? "j" : "h";
            }
            else if (seconds >= minute)
            {
                value = seconds / minute;
                unit = isIndonesian ? "m" : "m";
            }
            else
            {
                value = seconds;
                unit = isIndonesian ? "d" : "s";
            }

            string numStr = value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            if (isIndonesian)
                numStr = numStr.Replace(".", ",");

            return numStr + unit;
        }
    }
}