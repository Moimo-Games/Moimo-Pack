using System;
using Moimo.Modules;
using UnityEngine;

namespace Moimo.Utility
{
    public static class NumberExtensions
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

        public static string ToShortNumber(this int number)
        {
            return FormatInternal(number);
        }

        public static string ToShortNumber(this float number)
        {
            return FormatInternal(number);
        }

        public static string ToShortNumber(this long number)
        {
            return FormatInternal(number);
        }

        public static string ToShortNumber(this double number)
        {
            return FormatInternal(number);
        }

        public static string ToShortDistance(this int meter)
        {
            return FormatDistance(meter);
        }

        public static string ToShortDistance(this float meter)
        {
            return FormatDistance(meter);
        }

        public static string ToShortDistance(this long meter)
        {
            return FormatDistance(meter);
        }

        public static string ToShortDistance(this double meter)
        {
            return FormatDistance(meter);
        }

        private static string FormatInternal(double number)
        {
            if (number == 0) return "0";

            var _isNegative = number < 0;
            var _abs = Math.Abs(number);
            var _isIndonesian = language == "id";

            var _unit = "";
            var _scaled = _abs;

            if (_abs >= 1_000_000_000_000)
            {
                _scaled = _abs / 1_000_000_000_000;
                _unit = "T";
            }
            else if (_abs >= 1_000_000_000)
            {
                _scaled = _abs / 1_000_000_000;
                _unit = _isIndonesian ? "M" : "B";
            }
            else if (_abs >= 100_000 && _isIndonesian)
            {
                _scaled = _abs / 1_000_000;
                _unit = "jt";
            }
            else if (_abs >= 1_000_000)
            {
                _scaled = _abs / 1_000_000;
                _unit = _isIndonesian ? "jt" : "M";
            }
            else if (_abs >= 1_000)
            {
                _scaled = _abs / 1_000;
                _unit = _isIndonesian ? "rb" : "K";
            }
            else
            {
                return (_isNegative ? "-" : "") + _abs.ToString("0");
            }

            var _numStr = _scaled.ToString(
                "0.#",
                System.Globalization.CultureInfo.InvariantCulture
            );

            if (_isIndonesian)
                _numStr = _numStr.Replace(".", ",");

            return (_isNegative ? "-" : "") + _numStr + _unit;
        }

        private static string FormatDistance(double meter)
        {
            if (meter == 0) return "0m";

            var _isNegative = meter < 0;
            var _abs = Math.Abs(meter);
            var _km = _abs / 1000.0;
            var _isIndonesian = language == "id";

            var _unit = "m";
            var _scaled = _abs;

            if (_km > 500_000_000_000)
            {
                _scaled = _km / 1_000_000_000_000;
                _unit = "Tkm";
            }
            else if (_km > 500_000_000)
            {
                _scaled = _km / 1_000_000_000;
                _unit = _isIndonesian ? "Mkm" : "Bkm";
            }
            else if (_km > 500_000)
            {
                _scaled = _km / 1_000_000;
                _unit = _isIndonesian ? "jt km" : "Mkm";
            }
            else if (_km > 500)
            {
                _scaled = _km / 1_000;
                _unit = _isIndonesian ? "rb km" : "Kkm";
            }
            else if (_abs > 500)
            {
                _scaled = _km;
                _unit = "km";
            }

            var _numStr = _scaled.ToString(
                "0.#",
                System.Globalization.CultureInfo.InvariantCulture
            );

            if (_isIndonesian)
                _numStr = _numStr.Replace(".", ",");

            return (_isNegative ? "-" : "") + _numStr + _unit;
        }
    }
}