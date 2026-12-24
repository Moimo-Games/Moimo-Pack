#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.OdinInspector.Editor.ValueResolvers;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace Moimo.Attribute
{
    public abstract class PickFromSceneAttributeDrawer<T> : OdinAttributeDrawer<PickFromSceneAttribute, T>, IPickFromSceneDrawer, IDisposable
    {
        private bool showHandles;
        private volatile bool disposed;
        private bool guiEnabled;
        private Color handleColor = Color.white;
        private Color labelColor;
        private GUIStyle labelStyle;
        private ValueResolver<string> nameResolver;
        private string resolvedName;
        private int drawnForUpdateId = -1;
        private double lastDrawTime;
        private EditorWindow window;

        protected GUIStyle buttonStyle;

        PropertyTree IPickFromSceneDrawer.Tree => Property?.Tree;
        InspectorProperty IPickFromSceneDrawer.SceneProperty => Property;
        EditorWindow IPickFromSceneDrawer.Window => window;

        protected override void Initialize()
        {
            showHandles = Attribute.DefaultShowHandles;
            handleColor = ParseColor(Attribute.HandleColor, Color.white);
            labelColor = ParseColor(Attribute.LabelColor, new Color32(85, 85, 85, 255));
            labelColor.a = 1f;

            InitializeName();
        }

        private void InitializeName()
        {
            var name = Attribute.Label?.Trim();
            if (string.IsNullOrEmpty(name)) return;

            if (name.StartsWith("literal:", StringComparison.Ordinal))
            {
                resolvedName = name.Substring("literal:".Length);
                return;
            }

            if (name.StartsWith("$") || name.StartsWith("@"))
            {
                nameResolver = ValueResolver.Get<string>(Property, name);
                return;
            }

            if (IsMemberName(name))
            {
                var resolver = ValueResolver.Get<string>(Property, "$" + name);
                if (!resolver.HasError)
                {
                    nameResolver = resolver;
                    return;
                }
            }

            resolvedName = name;
        }

        private static bool IsMemberName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (!char.IsLetter(name[0]) && name[0] != '_') return false;

            return name.All(c => char.IsLetterOrDigit(c) || c == '_');
        }

        protected sealed override void DrawPropertyLayout(GUIContent content)
        {
            if (disposed) return;

            if (buttonStyle == null)
                buttonStyle = new GUIStyle(GUI.skin.button);

            drawnForUpdateId = Property.Tree.UpdateID;
            lastDrawTime = EditorApplication.timeSinceStartup;
            window = GUIHelper.CurrentWindow;
            guiEnabled = GUI.enabled && ValueEntry.IsEditable;

            if (ReferenceEquals(ValueEntry.SmartValue, null))
            {
                PickFromSceneRegistry.Unregister(this);
                CallNextDrawer(content);
                return;
            }

            RefreshName();

            if (nameResolver != null)
                nameResolver.DrawError();

            using (new EditorGUI.DisabledScope(!guiEnabled))
                DrawInspector(content);

            if (showHandles && guiEnabled)
                PickFromSceneRegistry.Register(this);
            else
                PickFromSceneRegistry.Unregister(this);
        }

        protected abstract void DrawInspector(GUIContent content);
        protected abstract void DrawHandles(SceneView sceneView, T value);
        protected abstract Vector3 GetPosition(T value);
        protected abstract T GetCameraValue(T value, Transform camera);

        protected void DrawButtons()
        {
            var sceneView = SceneView.lastActiveSceneView;

            using (new EditorGUI.DisabledScope(sceneView == null || sceneView.camera == null))
            {
                if (SirenixEditorGUI.IconButton(EditorIcons.Flag, buttonStyle))
                {
                    var camera = sceneView.camera.transform;
                    SetValues(value => GetCameraValue(value, camera), false);
                }
            }

            using (new EditorGUI.DisabledScope(sceneView == null))
            {
                if (SirenixEditorGUI.IconButton(EditorIcons.MagnifyingGlass, buttonStyle))
                    sceneView.Frame(new Bounds(GetPosition(ValueEntry.SmartValue), Vector3.one * 10), false);
            }

            if (Attribute.ShowToggle && SirenixEditorGUI.IconButton(showHandles ? EditorIcons.Checkmark : EditorIcons.X, buttonStyle))
            {
                showHandles = !showHandles;
                SceneView.RepaintAll();
            }
        }

        protected bool HasMixedValues()
        {
            for (int i = 1; i < ValueEntry.ValueCount; i++)
            {
                if (!EqualityComparer<T>.Default.Equals(ValueEntry.Values[0], ValueEntry.Values[i]))
                    return true;
            }

            return false;
        }

        protected void SetValues(Func<T, T> update, bool fromScene)
        {
            if (!guiEnabled || !ValueEntry.IsEditable || !PickFromSceneContext.IsActive(Property.Tree)) return;

            PickFromSceneContext.RecordUndo(Property, fromScene);

            for (int i = 0; i < ValueEntry.ValueCount; i++)
            {
                var value = ValueEntry.Values[i];
                if (ReferenceEquals(value, null)) continue;

                ValueEntry.Values[i] = update(value);
            }

            Property.Tree.ApplyChanges();
            Property.MarkSerializationRootDirty();
            PickFromSceneContext.NotifyChanged(Property.Tree);

            if (!fromScene) GUI.changed = true;

            if (window != null) window.Repaint();
            SceneView.RepaintAll();
        }

        bool IPickFromSceneDrawer.IsActive()
        {
            if (disposed || !showHandles || !guiEnabled) return false;
            if (EditorApplication.timeSinceStartup - lastDrawTime > 2.0) return false;
            if (!ReferenceEquals(window, null) && window == null) return false;

            try
            {
                if (Property == null || Property.Tree == null || ValueEntry == null) return false;
                if (drawnForUpdateId != Property.Tree.UpdateID) return false;
                if (!PickFromSceneContext.IsActive(Property.Tree)) return false;
                if (!Property.IsReachableFromRoot() || !ValueEntry.IsEditable) return false;
                if (ReferenceEquals(ValueEntry.SmartValue, null)) return false;

                foreach (var target in Property.Tree.WeakTargets)
                {
                    if (target is UnityEngine.Object obj && obj == null) return false;
                }

                for (var p = Property; p != null; p = p.Parent)
                {
                    if (p.State == null) continue;
                    if (!p.State.Visible || !p.State.Enabled) return false;
                    if (ReferenceEquals(p, Property)) continue;

                    bool isFoldout = p.GetAttribute<FoldoutGroupAttribute>() != null;
                    bool isCollection = p.ChildResolver is ICollectionResolver;
                    if ((isFoldout || isCollection) && !p.State.Expanded)
                        return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        void IPickFromSceneDrawer.DrawSceneHandles(SceneView sceneView)
        {
            Property.Update(true);
            if (!((IPickFromSceneDrawer)this).IsActive()) return;

            using (new Handles.DrawingScope(handleColor, Matrix4x4.identity))
                DrawHandles(sceneView, ValueEntry.SmartValue);
        }

        private void RefreshName()
        {
            if (nameResolver == null) return;

            var name = nameResolver.GetValue();
            if (nameResolver.HasError)
                name = null;

            if (string.Equals(resolvedName, name, StringComparison.Ordinal)) return;

            resolvedName = name;

            if (showHandles)
                SceneView.RepaintAll();
        }

        protected void DrawLabel(SceneView sceneView, Vector3 position)
        {
            if (Event.current.type != EventType.Repaint || sceneView.camera == null) return;

            var prefix = string.IsNullOrWhiteSpace(resolvedName)
                ? PickFromSceneContext.GetLabel(Property.Tree)
                : resolvedName.Trim();

            var path = ShortPath(Property.Path);
            var label = string.IsNullOrEmpty(prefix) ? path : $"{prefix} / {path}";

            var offset = -sceneView.camera.transform.up * HandleUtility.GetHandleSize(position) * 0.2f;
            var worldPosition = position + offset;
            if (sceneView.camera.WorldToViewportPoint(worldPosition).z <= 0f) return;

            if (labelStyle == null)
                InitializeLabelStyle();

            var content = new GUIContent(label);

            Handles.BeginGUI();

            var previousColor = GUI.color;
            var previousContentColor = GUI.contentColor;
            var previousBackgroundColor = GUI.backgroundColor;

            try
            {
                GUI.color = Color.white;
                GUI.contentColor = Color.white;
                GUI.backgroundColor = Color.white;

                var size = labelStyle.CalcSize(content);
                var point = HandleUtility.WorldToGUIPoint(worldPosition);
                var rect = new Rect(point.x - size.x * 0.5f, point.y, size.x, size.y);

                EditorGUI.DrawRect(rect, labelColor);
                GUI.Label(rect, content, labelStyle);
            }
            finally
            {
                GUI.color = previousColor;
                GUI.contentColor = previousContentColor;
                GUI.backgroundColor = previousBackgroundColor;

                Handles.EndGUI();
            }
        }

        private void InitializeLabelStyle()
        {
            var textColor = GetContrastColor(labelColor);

            labelStyle = new GUIStyle(EditorStyles.label)
            {
                padding = new RectOffset(6, 6, 3, 3),
                alignment = TextAnchor.MiddleCenter,
                fixedWidth = 0,
                fixedHeight = 0,
                wordWrap = false,
                richText = false
            };

            labelStyle.normal.background = null;
            labelStyle.normal.textColor = textColor;
            labelStyle.hover.textColor = textColor;
            labelStyle.active.textColor = textColor;
            labelStyle.focused.textColor = textColor;
        }

        private static Color GetContrastColor(Color color)
        {
            var linear = color.linear;
            float luminance = linear.r * 0.2126f + linear.g * 0.7152f + linear.b * 0.0722f;

            return luminance > 0.179f ? Color.black : Color.white;
        }

        protected static Vector3 Merge(Vector3 value, Vector3 before, Vector3 after)
        {
            if (before.x != after.x) value.x = after.x;
            if (before.y != after.y) value.y = after.y;
            if (before.z != after.z) value.z = after.z;
            return value;
        }

        private static string ShortPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;

            var parts = path.Split('.');
            var filtered = parts
                .Where(p => !string.IsNullOrEmpty(p) && !p.StartsWith("#") && !p.StartsWith("{"))
                .Select(p => p.StartsWith("$") ? $"[{p.Substring(1)}]" : p)
                .ToList();

            if (filtered.Count > 4)
                filtered = filtered.Skip(filtered.Count - 4).ToList();

            return string.Join(".", filtered);
        }

        private static Color ParseColor(string colorStr, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(colorStr)) return fallback;

            colorStr = colorStr.Trim();

            if (!colorStr.StartsWith("#") && (colorStr.Length == 6 || colorStr.Length == 8))
            {
                if (ColorUtility.TryParseHtmlString("#" + colorStr, out var hexNoHash))
                    return hexNoHash;
            }

            if (ColorUtility.TryParseHtmlString(colorStr, out var hex))
                return hex;

            switch (colorStr.ToLowerInvariant())
            {
                case "red": return Color.red;
                case "green": return Color.green;
                case "blue": return Color.blue;
                case "yellow": return Color.yellow;
                case "cyan": return Color.cyan;
                case "magenta": return Color.magenta;
                case "white": return Color.white;
                case "black": return Color.black;
                case "gray":
                case "grey": return Color.gray;
                case "orange": return new Color(1f, 0.5f, 0f);
                case "purple": return new Color(0.5f, 0f, 0.5f);
                case "clear":
                case "transparent": return Color.clear;
                default: return fallback;
            }
        }

        public void Dispose()
        {
            if (disposed) return;

            disposed = true;
            window = null;
        }
    }
}

#endif
