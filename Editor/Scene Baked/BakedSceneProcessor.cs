using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Moimo.Editor.BakedScene
{
    public class BakedSceneProcessor
    {
        public enum State
        {
            Idle,
            Opening,
            ApplyingSettings,
            BakingLighting,
            BakingOcclusion,
            BakingReflectionProbes,
            FinishingScene,
            Completed,
            Stopped
        }

        public State CurrentState { get; private set; } = State.Idle;
        public int CurrentIndex { get; private set; }
        public string CurrentSceneName { get; private set; } = "-";
        public float Progress { get; private set; }
        public bool IsRunning => CurrentState != State.Idle && CurrentState != State.Completed && CurrentState != State.Stopped;

        public event Action<string> OnLog;
        public event Action OnProgressChanged;
        public event Action OnFinished;

        private List<string> _scenePaths;
        private BakeOptions _options;
        private EnvironmentSettingsData _envSettings;
        private bool _applyEnv;
        private bool _stopRequested;
        private List<SceneBakeItem> _items;
        private Queue<State> _pendingSteps;

        private int _countDone;
        private int _countFailed;
        private int _countSkipped;

        public void Start(List<string> scenePaths, List<SceneBakeItem> items, BakeOptions options, bool applyEnv, EnvironmentSettingsData envSettings)
        {
            _scenePaths = scenePaths;
            _items = items;
            _options = options;
            _applyEnv = applyEnv;
            _envSettings = envSettings;
            _stopRequested = false;
            CurrentIndex = 0;
            Progress = 0f;
            CurrentState = State.Idle;
            CurrentSceneName = "-";
            _pendingSteps = new Queue<State>();
            _countDone = 0;
            _countFailed = 0;
            _countSkipped = 0;

            EditorApplication.update += Tick;
            Log("=== Bake process started ===");
            if (_options.dryRun)
                Log(">>> DRY RUN MODE: No actual baking will be performed <<<");
        }

        public void RequestStop()
        {
            _stopRequested = true;
            Log("Stop requested...");
        }

        private void Tick()
        {
            if (_stopRequested)
            {
                Finish(false, "Stopped by user");
                return;
            }

            switch (CurrentState)
            {
                case State.Idle:
                    if (CurrentIndex >= _scenePaths.Count)
                    {
                        Finish(true, "All scenes finished");
                        return;
                    }
                    CurrentState = State.Opening;
                    break;

                case State.Opening:
                    OpenScene();
                    break;

                case State.ApplyingSettings:
                    ApplySettings();
                    StartNextPendingStep();
                    break;

                case State.BakingLighting:
                    if (!Lightmapping.isRunning)
                    {
                        Log("  → Lighting finished");
                        StartNextPendingStep();
                    }
                    break;

                case State.BakingOcclusion:
                    if (!StaticOcclusionCulling.isRunning)
                    {
                        Log("  → Occlusion bake finished, validating saved data...");
                        StartNextPendingStep();
                    }
                    break;

                case State.BakingReflectionProbes:
                    BakeReflectionProbes();
                    StartNextPendingStep();
                    break;

                case State.FinishingScene:
                    FinishCurrentScene();
                    break;
            }

            OnProgressChanged?.Invoke();
        }

        private void OpenScene()
        {
            var path = _scenePaths[CurrentIndex];
            CurrentSceneName = Path.GetFileNameWithoutExtension(path);
            SetItemStatus("Processing");

            Progress = (float)CurrentIndex / Mathf.Max(1, _scenePaths.Count) * 100f;
            Log($"[{CurrentIndex + 1}/{_scenePaths.Count}] Opening → {path}");

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Log("  → ERROR: Failed to open scene");
                SetItemStatus("Failed");
                _countFailed++;
                CurrentIndex++;
                CurrentState = State.Idle;
                return;
            }

            UpdateItemData();

            if (_options.skipEmptyStaticScenes && !HasStaticRenderers())
            {
                Log("  → Skipped (no static objects)");
                SetItemStatus("Skipped");
                _countSkipped++;
                CurrentIndex++;
                CurrentState = State.Idle;
                return;
            }

            if (!_options.forceRebake && !_options.dryRun && _options.bakeLighting && !_options.bakeOcclusion && !_options.bakeReflectionProbes && Lightmapping.lightingDataAsset != null)
            {
                Log("  → Skipped (already has lighting data)");
                SetItemStatus("Skipped");
                _countSkipped++;
                CurrentIndex++;
                CurrentState = State.Idle;
                return;
            }

            BuildPendingSteps();
            CurrentState = State.ApplyingSettings;
        }

        private void BuildPendingSteps()
        {
            _pendingSteps.Clear();

            if (!_options.dryRun)
            {
                if (_options.bakeLighting)
                {
                    if (_options.forceRebake || Lightmapping.lightingDataAsset == null)
                        _pendingSteps.Enqueue(State.BakingLighting);
                    else
                        Log("  → Lighting skipped (already has lighting data)");
                }

                if (_options.bakeOcclusion)
                    _pendingSteps.Enqueue(State.BakingOcclusion);

                if (_options.bakeReflectionProbes)
                    _pendingSteps.Enqueue(State.BakingReflectionProbes);
            }

            _pendingSteps.Enqueue(State.FinishingScene);
        }

        private void ApplySettings()
        {
            if (_applyEnv && _envSettings != null)
            {
                string sunLog = _envSettings.ApplyToCurrentScene();
                Log("  → Environment settings applied");
                Log("  → " + sunLog);
            }
        }

        private void StartNextPendingStep()
        {
            if (_pendingSteps.Count == 0)
            {
                CurrentState = State.FinishingScene;
                return;
            }

            var next = _pendingSteps.Dequeue();
            CurrentState = next;

            switch (next)
            {
                case State.BakingLighting:
                    StartLightingBake();
                    break;
                case State.BakingOcclusion:
                    StartOcclusionBake();
                    break;
                case State.BakingReflectionProbes:
                    break;
                case State.FinishingScene:
                    break;
            }
        }

        private void StartLightingBake()
        {
            Log("  → Bake Lighting...");
            if (_options.clearLightingData)
                Lightmapping.Clear();
            if (!Lightmapping.BakeAsync())
                FailCurrentScene("Failed to start lighting bake");
        }

        private void StartOcclusionBake()
        {
            if (!SaveCurrentScene())
            {
                FailCurrentScene("Failed to save scene before occlusion bake");
                return;
            }

            Log("  → Bake Occlusion...");
            if (!StaticOcclusionCulling.GenerateInBackground())
                FailCurrentScene("Failed to start occlusion bake");
        }

        private void BakeReflectionProbes()
        {
            Log("  → Baking Reflection Probes...");
            var probes = Object.FindObjectsOfType<ReflectionProbe>();
            int count = 0;
            foreach (var probe in probes)
            {
                if (probe.mode == UnityEngine.Rendering.ReflectionProbeMode.Baked)
                    count++;
            }
            Log($"  → Found {count} baked reflection probe(s)");
        }

        private void FinishCurrentScene()
        {
            var scenePath = _scenePaths[CurrentIndex];
            bool validateOcclusion = !_options.dryRun && _options.bakeOcclusion;
            bool relocate = !_options.dryRun && !string.IsNullOrWhiteSpace(_options.customOutputFolderName)
                && (_options.bakeLighting || _options.bakeOcclusion || _options.bakeReflectionProbes);

            if (_options.saveAfterBake || validateOcclusion || relocate)
            {
                if (!_options.saveAfterBake)
                    Log("  → Saving scene to preserve baked data references");

                if (!SaveCurrentScene())
                {
                    FailCurrentScene("Failed to save baked scene");
                    return;
                }
            }

            if (validateOcclusion || relocate)
            {
                if (!FinalizeBakedData(scenePath, relocate, validateOcclusion))
                    return;
            }

            UpdateItemData();
            SetItemStatus("Done");
            _countDone++;
            Log($"  → Done: {CurrentSceneName}");

            CurrentIndex++;
            Progress = (float)CurrentIndex / Mathf.Max(1, _scenePaths.Count) * 100f;
            CurrentState = State.Idle;
        }

        private bool SaveCurrentScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != _scenePaths[CurrentIndex])
                return false;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                return false;

            AssetDatabase.SaveAssets();
            return true;
        }

        private bool FinalizeBakedData(string scenePath, bool relocate, bool validateOcclusion)
        {
            long occlusionSize = StaticOcclusionCulling.umbraDataSize;
            string occlusionGuid = null;
            bool moveSucceeded = true;
            bool sceneReopened = false;
            string error = null;

            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

                var occlusionPath = GetBakedDataPath(scenePath, true);
                if (!string.IsNullOrEmpty(occlusionPath))
                    occlusionGuid = AssetDatabase.AssetPathToGUID(occlusionPath);

                if (validateOcclusion && occlusionSize <= 0 && string.IsNullOrEmpty(occlusionGuid))
                    error = "Occlusion bake produced no linked data";
                else if (relocate)
                {
                    moveSucceeded = RelocateBakedData(scenePath);
                    if (moveSucceeded && !string.IsNullOrEmpty(occlusionGuid))
                        moveSucceeded = RelocateOcclusionData(scenePath, occlusionGuid);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            catch (Exception e)
            {
                error = e.Message;
            }
            finally
            {
                try
                {
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    sceneReopened = scene.IsValid() && scene.isLoaded;
                }
                catch (Exception e)
                {
                    error = e.Message;
                }
            }

            if (!sceneReopened)
            {
                FailCurrentScene("Failed to reopen baked scene" + (string.IsNullOrEmpty(error) ? "" : $": {error}"));
                return false;
            }

            UpdateItemData();
            SceneView.RepaintAll();

            if (!string.IsNullOrEmpty(error))
            {
                FailCurrentScene(error);
                return false;
            }

            if (validateOcclusion || occlusionSize > 0 || !string.IsNullOrEmpty(occlusionGuid))
            {
                var currentOcclusionPath = GetBakedDataPath(scenePath, true);
                var currentOcclusionGuid = string.IsNullOrEmpty(currentOcclusionPath)
                    ? null
                    : AssetDatabase.AssetPathToGUID(currentOcclusionPath);

                if (StaticOcclusionCulling.umbraDataSize <= 0 ||
                    (!string.IsNullOrEmpty(occlusionGuid) && occlusionGuid != currentOcclusionGuid))
                {
                    FailCurrentScene("Occlusion data is not linked after reopening the scene");
                    return false;
                }

                Log($"  → Occlusion data linked: {StaticOcclusionCulling.umbraDataSize} bytes");
                if (!string.IsNullOrEmpty(currentOcclusionPath))
                    Log($"  → Occlusion data: {currentOcclusionPath}");
            }

            if (!moveSucceeded)
            {
                FailCurrentScene("Some baked assets could not be moved");
                return false;
            }

            return true;
        }

        private bool RelocateBakedData(string scenePath)
        {
            string parentFolder = Path.GetDirectoryName(scenePath).Replace('\\', '/');
            string currentFolder = parentFolder + "/" + Path.GetFileNameWithoutExtension(scenePath);
            string customName = _options.customOutputFolderName.Trim();

            if (customName == "." || customName == ".." || customName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                customName.Contains("/") || customName.Contains("\\"))
            {
                Log("  → Invalid custom output folder name");
                return false;
            }

            string targetFolder = parentFolder + "/" + customName;
            if (string.Equals(currentFolder, targetFolder, StringComparison.OrdinalIgnoreCase))
                return true;

            if (!AssetDatabase.IsValidFolder(currentFolder))
            {
                Log("  → No new baked data folder to relocate");
                return true;
            }

            if (!AssetDatabase.IsValidFolder(targetFolder))
            {
                string folderGuid = AssetDatabase.AssetPathToGUID(currentFolder);
                string moveResult = AssetDatabase.MoveAsset(currentFolder, targetFolder);
                if (string.IsNullOrEmpty(moveResult))
                {
                    if (AssetDatabase.GUIDToAssetPath(folderGuid) != targetFolder)
                    {
                        Log("  → Failed to verify moved baked data folder");
                        return false;
                    }

                    Log($"  → Baked data moved to folder: {customName}");
                    return true;
                }

                Log($"  → Failed to move baked data folder: {moveResult}");
                AssetDatabase.CreateFolder(parentFolder, customName);
                if (!AssetDatabase.IsValidFolder(targetFolder))
                    return false;
            }

            bool success = true;
            var entries = Directory.GetFileSystemEntries(currentFolder);
            foreach (var entry in entries)
            {
                string source = entry.Replace('\\', '/');
                if (source.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    continue;

                string guid = AssetDatabase.AssetPathToGUID(source);
                if (string.IsNullOrEmpty(guid))
                {
                    Log($"  → Skipped unregistered file: {source}");
                    success = false;
                    continue;
                }

                string dest = AssetDatabase.GenerateUniqueAssetPath(targetFolder + "/" + Path.GetFileName(source));
                string result = AssetDatabase.MoveAsset(source, dest);
                if (!string.IsNullOrEmpty(result) || AssetDatabase.GUIDToAssetPath(guid) != dest)
                {
                    Log($"  → Failed to move {source}: {result}");
                    success = false;
                    continue;
                }

                Log($"  → Moved: {dest}");
            }

            if (success && Directory.GetFileSystemEntries(currentFolder).Length == 0)
            {
                if (!AssetDatabase.DeleteAsset(currentFolder))
                {
                    Log($"  → Could not remove empty folder: {currentFolder}");
                    success = false;
                }
            }

            if (success)
                Log($"  → Baked data moved to folder: {customName}");

            return success;
        }

        private bool RelocateOcclusionData(string scenePath, string guid)
        {
            string source = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(source))
            {
                Log("  → Occlusion asset GUID not found");
                return false;
            }

            string parentFolder = Path.GetDirectoryName(scenePath).Replace('\\', '/');
            string customName = _options.customOutputFolderName.Trim();
            string targetFolder = parentFolder + "/" + customName;
            if (source.StartsWith(targetFolder + "/", StringComparison.OrdinalIgnoreCase))
                return true;

            if (!AssetDatabase.IsValidFolder(targetFolder))
            {
                AssetDatabase.CreateFolder(parentFolder, customName);
                if (!AssetDatabase.IsValidFolder(targetFolder))
                    return false;
            }

            string dest = AssetDatabase.GenerateUniqueAssetPath(targetFolder + "/" + Path.GetFileName(source));
            string result = AssetDatabase.MoveAsset(source, dest);
            if (!string.IsNullOrEmpty(result) || AssetDatabase.GUIDToAssetPath(guid) != dest)
            {
                Log($"  → Failed to move occlusion data: {result}");
                return false;
            }

            Log($"  → Moved: {dest}");
            return true;
        }

        internal static string GetBakedDataPath(string scenePath, bool occlusion)
        {
            var dependencies = AssetDatabase.GetDependencies(scenePath, false);
            foreach (var path in dependencies)
            {
                if (!path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                    continue;

                var type = AssetDatabase.GetMainAssetTypeAtPath(path);
                string name = Path.GetFileNameWithoutExtension(path);
                if (occlusion)
                {
                    if ((type != null && type.Name == "OcclusionCullingData") ||
                        name.StartsWith("OcclusionCullingData", StringComparison.OrdinalIgnoreCase))
                        return path;
                }
                else if ((type != null && type.Name == "LightingDataAsset") ||
                         name.StartsWith("LightingData", StringComparison.OrdinalIgnoreCase))
                {
                    return path;
                }
            }

            return null;
        }

        private void UpdateItemData()
        {
            if (_items != null && CurrentIndex < _items.Count)
            {
                _items[CurrentIndex].hasLightingData = Lightmapping.lightingDataAsset != null;
                _items[CurrentIndex].hasOcclusionData = StaticOcclusionCulling.umbraDataSize > 0;
            }
        }

        private void FailCurrentScene(string message)
        {
            Log($"  → ERROR: {message}");
            SetItemStatus("Failed");
            _countFailed++;
            CurrentIndex++;
            Progress = (float)CurrentIndex / Mathf.Max(1, _scenePaths.Count) * 100f;
            CurrentState = State.Idle;
        }

        private void Finish(bool success, string message)
        {
            EditorApplication.update -= Tick;
            CurrentState = success ? State.Completed : State.Stopped;
            Progress = 100f;

            Log("----------------------------------------");
            Log($"Summary → Done: {_countDone} | Failed: {_countFailed} | Skipped: {_countSkipped}");
            Log($"=== {message} ===");

            OnFinished?.Invoke();
        }

        private void SetItemStatus(string status)
        {
            if (_items != null && CurrentIndex < _items.Count)
                _items[CurrentIndex].status = status;
        }

        private bool HasStaticRenderers()
        {
            var renderers = Object.FindObjectsOfType<Renderer>();
            foreach (var r in renderers)
            {
                if (GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.ContributeGI))
                    return true;
            }
            return false;
        }

        private void Log(string msg)
        {
            OnLog?.Invoke(msg);
        }
    }
}
