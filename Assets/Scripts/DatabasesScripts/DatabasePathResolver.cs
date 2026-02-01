using System;
using System.IO;
using UnityEngine;

namespace DatabasesScripts
{
    /// <summary>
    /// Centralized database path resolution for both Editor and Build
    /// Includes comprehensive logging for debugging
    /// </summary>
    public static class DatabasePathResolver
    {
        private static string cachedDatabasePath = null;
        private static bool isInitialized = false;

        /// <summary>
        /// Get the correct database path for current platform
        /// </summary>
        public static string GetDatabasePath()
        {
            if (isInitialized && !string.IsNullOrEmpty(cachedDatabasePath))
            {
                return cachedDatabasePath;
            }

            try
            {
                Log("=== Database Path Resolution Started ===");
                Log($"Platform: {Application.platform}");
                Log($"Unity Editor: {Application.isEditor}");

#if UNITY_EDITOR
                cachedDatabasePath = ResolveEditorPath();
#else
                cachedDatabasePath = ResolveBuildPath();
#endif

                Log($"Final Database Path: {cachedDatabasePath}");
                Log("=== Database Path Resolution Complete ===");

                isInitialized = true;
                return cachedDatabasePath;
            }
            catch (Exception ex)
            {
                LogError($"Failed to resolve database path: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Get the full connection string with URI prefix
        /// </summary>
        public static string GetConnectionString()
        {
            return "URI=file:" + GetDatabasePath();
        }

        // =====================================================
        // PRIVATE HELPER METHODS
        // =====================================================

        private static string ResolveEditorPath()
        {
            Log("Running in UNITY EDITOR mode");

            // Check Assets folder (root level)
            string assetsPath = Path.Combine(Application.dataPath, "Database.db");
            Log($"Checking Assets folder: {assetsPath}");

            if (File.Exists(assetsPath))
            {
                Log("✓ Database found in Assets folder");
                return assetsPath;
            }

            // Check StreamingAssets folder (recommended location)
            string streamingPath = Path.Combine(Application.streamingAssetsPath, "Database.db");
            Log($"Checking StreamingAssets folder: {streamingPath}");

            if (File.Exists(streamingPath))
            {
                Log("✓ Database found in StreamingAssets folder");
                return streamingPath;
            }

            // Check sound folder (your current location based on screenshot)
            string soundPath = Path.Combine(Application.dataPath, "sound", "Database.db");
            Log($"Checking sound folder: {soundPath}");

            if (File.Exists(soundPath))
            {
                Log("✓ Database found in sound folder");
                LogWarning("⚠️ Database is in 'sound' folder. Consider moving to StreamingAssets for better build support.");
                return soundPath;
            }

            throw new FileNotFoundException(
                "Database.db not found in any of these locations:\n" +
                $"1. {assetsPath}\n" +
                $"2. {streamingPath}\n" +
                $"3. {soundPath}\n\n" +
                "Please move Database.db to Assets/StreamingAssets/ folder"
            );
        }

        private static string ResolveBuildPath()
        {
            Log("Running in BUILD mode");

            string targetPath = Path.Combine(Application.persistentDataPath, "Database.db");
            Log($"Target persistent path: {targetPath}");

            // If database already exists in persistent data, use it
            if (File.Exists(targetPath))
            {
                Log("✓ Database already exists in persistent data");
                return targetPath;
            }

            Log("Database not in persistent data, need to copy from build...");

            // Try to find source in build
            string sourcePath = null;

#if UNITY_ANDROID
            // Android: Database should be in StreamingAssets
            sourcePath = Path.Combine(Application.streamingAssetsPath, "Database.db");
            Log($"Android source path: {sourcePath}");
            
            if (!string.IsNullOrEmpty(sourcePath))
            {
                Log("Copying from Android StreamingAssets...");
                CopyFromAndroidStreamingAssets(targetPath);
                return targetPath;
            }
#elif UNITY_IOS
            // iOS: Database in StreamingAssets
            sourcePath = Path.Combine(Application.streamingAssetsPath, "Database.db");
            Log($"iOS source path: {sourcePath}");
#else
            // Windows/Mac/Linux: Try multiple locations
            string[] possibleSources = new string[]
            {
                Path.Combine(Application.streamingAssetsPath, "Database.db"),
                Path.Combine(Application.dataPath, "Database.db"),
                Path.Combine(Application.dataPath, "sound", "Database.db")
            };

            foreach (string path in possibleSources)
            {
                Log($"Checking: {path}");
                if (File.Exists(path))
                {
                    sourcePath = path;
                    Log($"✓ Found at: {path}");
                    break;
                }
            }
#endif

            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                throw new FileNotFoundException(
                    "Database.db not found in build!\n" +
                    $"Searched locations: {Application.streamingAssetsPath}, {Application.dataPath}\n\n" +
                    "SOLUTION: Move Database.db to Assets/StreamingAssets/ before building"
                );
            }

            // Copy to persistent data
            Log($"Copying from {sourcePath} to {targetPath}");
            File.Copy(sourcePath, targetPath, true);
            Log("✓ Database copied successfully");

            return targetPath;
        }

#if UNITY_ANDROID
        private static void CopyFromAndroidStreamingAssets(string targetPath)
        {
            try
            {
                // Android requires WWW to read from StreamingAssets
                string sourcePath = "jar:file://" + Application.dataPath + "!/assets/Database.db";
                Log($"Reading from Android JAR: {sourcePath}");

                WWW www = new WWW(sourcePath);
                while (!www.isDone) { }

                if (!string.IsNullOrEmpty(www.error))
                {
                    throw new Exception($"Failed to load from Android StreamingAssets: {www.error}");
                }

                File.WriteAllBytes(targetPath, www.bytes);
                Log("✓ Android database copied successfully");
            }
            catch (Exception ex)
            {
                throw new Exception($"Android database copy failed: {ex.Message}", ex);
            }
        }
#endif

        // =====================================================
        // LOGGING HELPERS
        // =====================================================

        private static void Log(string message)
        {
            Debug.Log($"[DatabasePath] {message}");
        }

        private static void LogWarning(string message)
        {
            Debug.LogWarning($"[DatabasePath] {message}");
        }

        private static void LogError(string message)
        {
            Debug.LogError($"[DatabasePath] {message}");
        }
    }
}