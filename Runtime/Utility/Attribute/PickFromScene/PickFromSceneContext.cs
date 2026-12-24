#if UNITY_EDITOR

using System;
using System.Runtime.CompilerServices;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Moimo.Attribute
{
    public static class PickFromSceneContext
    {
        private class Context
        {
            public Object owner;
            public Func<string> label;
            public Func<bool> isActive;
            public Action onChanged;
        }

        private static readonly ConditionalWeakTable<PropertyTree, Context> Contexts = new ConditionalWeakTable<PropertyTree, Context>();

        public static void Bind(PropertyTree tree, Object owner, Func<string> label = null, Func<bool> isActive = null, Action onChanged = null)
        {
            if (tree == null) return;

            Contexts.Remove(tree);
            Contexts.Add(tree, new Context
            {
                owner = owner,
                label = label,
                isActive = isActive,
                onChanged = onChanged
            });
        }

        public static void Unbind(PropertyTree tree)
        {
            if (tree == null) return;

            PickFromSceneRegistry.Unregister(tree);
            Contexts.Remove(tree);
        }

        internal static bool IsActive(PropertyTree tree)
        {
            if (!Contexts.TryGetValue(tree, out var context)) return true;
            if (!ReferenceEquals(context.owner, null) && context.owner == null) return false;
            return context.isActive == null || context.isActive();
        }

        internal static string GetLabel(PropertyTree tree)
        {
            if (Contexts.TryGetValue(tree, out var context))
            {
                var label = context.label?.Invoke();
                if (!string.IsNullOrEmpty(label)) return label;

                if (context.owner != null) return context.owner.name;
            }

            if (tree.WeakTargets.Count == 0) return "";
            if (tree.WeakTargets.Count > 1) return $"{tree.TargetType.Name} ({tree.WeakTargets.Count})";

            var target = tree.WeakTargets[0];
            if (target is Object obj) return obj != null ? obj.name : "";
            return target?.GetType().Name ?? "";
        }

        internal static void RecordUndo(InspectorProperty property, bool fromScene)
        {
            if (Contexts.TryGetValue(property.Tree, out var context) && context.owner != null)
            {
                Undo.RegisterCompleteObjectUndo(context.owner, $"Edit {property.NiceName}");
            }
            else if (fromScene)
            {
                foreach (var target in property.Tree.WeakTargets)
                {
                    if (!(target is Object obj) || obj == null) continue;

                    property.RecordForUndo($"Edit {property.NiceName}", true);
                    break;
                }
            }
        }

        internal static void NotifyChanged(PropertyTree tree)
        {
            if (!Contexts.TryGetValue(tree, out var context)) return;

            if (context.owner != null)
            {
                EditorUtility.SetDirty(context.owner);

                if (context.owner is Component component && component.gameObject.scene.IsValid())
                    EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
                else if (context.owner is GameObject gameObject && gameObject.scene.IsValid())
                    EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }

            context.onChanged?.Invoke();
        }
    }
}

#endif
