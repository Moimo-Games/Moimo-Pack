using System;

namespace Moimo.Attribute
{
    [AttributeUsage(AttributeTargets.Field)]
    public class PickFromSceneAttribute : System.Attribute
    {
        public PickFromSceneAttribute(
            bool showToggle = false,
            string name = "",
            string color = "#555555",
            bool defaultShowHandles = false,
            string handleColor = "white")
        {
            Label = name;
            ShowToggle = showToggle;
            DefaultShowHandles = !showToggle || defaultShowHandles;
            LabelColor = color;
            HandleColor = handleColor;
        }

        public PickFromSceneAttribute(
            string label,
            bool showToggle = false,
            bool defaultShowHandles = false,
            string handleColor = "white",
            string color = "#555555") : this(showToggle, label, color, defaultShowHandles, handleColor)
        {
        }

        public PickFromSceneAttribute(string label, string boxColor, bool toggle = false) : this(toggle, label, boxColor)
        {
        }

        public string Label { get; }
        public bool ShowToggle { get; }
        public bool DefaultShowHandles { get; }
        public string LabelColor { get; }
        public string HandleColor { get; }
    }
}
