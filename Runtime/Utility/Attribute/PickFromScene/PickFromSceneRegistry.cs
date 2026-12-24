#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace Moimo.Attribute
{
    internal interface IPickFromSceneDrawer
    {
        PropertyTree Tree { get; }
        InspectorProperty SceneProperty { get; }
        EditorWindow Window { get; }
        bool IsActive();
        void DrawSceneHandles(SceneView sceneView);
    }

    internal static class PickFromSceneRegistry
    {
        private static readonly List<WeakReference<IPickFromSceneDrawer>> ActiveDrawers = new List<WeakReference<IPickFromSceneDrawer>>();
        private static readonly HashSet<EditorWindow> Windows = new HashSet<EditorWindow>();
        private static bool registered;
        private static double nextUpdate;
        private static int revision;
        private static int dragRevision;
        private static int dragControl;
        private static SceneView dragScene;

        public static void Register(IPickFromSceneDrawer drawer)
        {
            for (int i = ActiveDrawers.Count - 1; i >= 0; i--)
            {
                if (!ActiveDrawers[i].TryGetTarget(out var other))
                {
                    ActiveDrawers.RemoveAt(i);
                    revision++;
                    continue;
                }

                if (ReferenceEquals(other, drawer)) return;

                if (ReferenceEquals(other.Tree, drawer.Tree) &&
                    ReferenceEquals(other.SceneProperty, drawer.SceneProperty))
                {
                    ActiveDrawers.RemoveAt(i);
                    revision++;
                }
            }

            ActiveDrawers.Add(new WeakReference<IPickFromSceneDrawer>(drawer));
            revision++;
            SceneView.RepaintAll();

            if (registered) return;

            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.update += Update;
            Undo.undoRedoPerformed += Clear;
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            registered = true;
            nextUpdate = 0;
        }

        public static void Unregister(IPickFromSceneDrawer drawer)
        {
            RemoveWhere(other => ReferenceEquals(other, drawer));
        }

        public static void Unregister(PropertyTree tree)
        {
            RemoveWhere(other => ReferenceEquals(other.Tree, tree));
        }

        private static void RemoveWhere(Predicate<IPickFromSceneDrawer> predicate)
        {
            bool changed = false;

            for (int i = ActiveDrawers.Count - 1; i >= 0; i--)
            {
                if (ActiveDrawers[i].TryGetTarget(out var drawer) && !predicate(drawer)) continue;

                ActiveDrawers.RemoveAt(i);
                revision++;
                changed = true;
            }

            UnsubscribeIfEmpty();
            if (changed) SceneView.RepaintAll();
        }

        private static void Update()
        {
            if (EditorApplication.timeSinceStartup < nextUpdate) return;
            nextUpdate = EditorApplication.timeSinceStartup + 0.25;

            RemoveWhere(drawer => !drawer.IsActive());

            Windows.Clear();
            bool repaintAll = false;

            foreach (var reference in ActiveDrawers)
            {
                if (!reference.TryGetTarget(out var drawer)) continue;

                if (drawer.Window != null)
                    Windows.Add(drawer.Window);
                else
                    repaintAll = true;
            }

            foreach (var window in Windows)
                window.Repaint();

            Windows.Clear();

            if (repaintAll)
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

            if (dragScene != null && dragRevision != revision)
                dragScene.Repaint();

            UnsubscribeIfEmpty();
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            RemoveWhere(drawer => !drawer.IsActive());
            ValidateDrag(sceneView);

            var drawers = ActiveDrawers.ToArray();
            foreach (var reference in drawers)
            {
                if (!reference.TryGetTarget(out var drawer)) continue;
                if (!drawer.IsActive()) continue;

                try
                {
                    int previousControl = GUIUtility.hotControl;
                    drawer.DrawSceneHandles(sceneView);

                    if (previousControl == 0 && GUIUtility.hotControl != 0)
                    {
                        dragScene = sceneView;
                        dragControl = GUIUtility.hotControl;
                        dragRevision = revision;
                    }

                    ValidateDrag(sceneView);
                }
                catch (ExitGUIException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    Unregister(drawer);
                    Debug.LogException(exception);
                }
            }

            UnsubscribeIfEmpty();
        }

        private static void ValidateDrag(SceneView sceneView)
        {
            if (dragScene != sceneView) return;

            if (GUIUtility.hotControl == dragControl && dragRevision != revision)
                GUIUtility.hotControl = 0;

            if (GUIUtility.hotControl != dragControl)
            {
                dragScene = null;
                dragControl = 0;
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            Clear();
        }

        private static void Clear()
        {
            ActiveDrawers.Clear();
            Windows.Clear();
            revision++;
            dragScene = null;
            dragControl = 0;
            UnsubscribeIfEmpty();
            SceneView.RepaintAll();
        }

        private static void UnsubscribeIfEmpty()
        {
            if (ActiveDrawers.Count != 0 || dragScene != null || !registered) return;

            SceneView.duringSceneGui -= OnSceneGUI;
            EditorApplication.update -= Update;
            Undo.undoRedoPerformed -= Clear;
            AssemblyReloadEvents.beforeAssemblyReload -= Clear;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            registered = false;
        }
    }
}

#endif
