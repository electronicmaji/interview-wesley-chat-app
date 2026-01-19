#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace ChatApp.Utilities
{
    /// <summary>
    /// Utility class for resolving file paths in different deployment contexts (development vs installed).
    /// </summary>
    public static class PathHelper
    {
        /// <summary>
        /// Gets the base directory where the application is running from.
        /// </summary>
        public static string GetAppBaseDirectory()
        {
            return AppContext.BaseDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
        }

        /// <summary>
        /// Gets the directory containing the executing assembly.
        /// </summary>
        public static string? GetAssemblyDirectory()
        {
            try
            {
                var assemblyLocation = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(assemblyLocation))
                    return null;
                
                return Path.GetDirectoryName(assemblyLocation);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Finds the project root directory by traversing up from the current location.
        /// Looks for common markers like .git, .sln, or App/backend structure.
        /// </summary>
        public static string? FindProjectRoot()
        {
            // Start from various possible starting points
            var startDirs = new[]
            {
                GetAppBaseDirectory(),
                GetAssemblyDirectory(),
                Directory.GetCurrentDirectory()
            };

            foreach (var startDir in startDirs)
            {
                if (string.IsNullOrEmpty(startDir))
                    continue;

                var current = new DirectoryInfo(startDir);
                while (current != null && current.Exists)
                {
                    // Check for project markers
                    if (current.GetFiles("*.sln").Length > 0 ||
                        current.GetDirectories(".git").Length > 0 ||
                        (current.GetDirectories("App").Length > 0 && current.GetDirectories("backend").Length > 0))
                    {
                        return current.FullName;
                    }
                    current = current.Parent;
                }
            }

            return null;
        }

        /// <summary>
        /// Resolves a file path using multiple strategies (app base, assembly dir, project root).
        /// </summary>
        /// <param name="relativePath">Relative path from base directory (e.g., "Assets\\app-icon.ico")</param>
        /// <param name="projectRelativePath">Optional path relative to project root (e.g., "App\\Assets\\app-icon.ico")</param>
        /// <returns>First existing file path found, or null if not found</returns>
        public static string? ResolveFilePath(string relativePath, string? projectRelativePath = null)
        {
            var possiblePaths = new List<string>();

            // Strategy 1: App base directory
            var appBase = GetAppBaseDirectory();
            if (!string.IsNullOrEmpty(appBase))
            {
                possiblePaths.Add(Path.Combine(appBase, relativePath));
            }

            // Strategy 2: Assembly directory
            var assemblyDir = GetAssemblyDirectory();
            if (!string.IsNullOrEmpty(assemblyDir))
            {
                possiblePaths.Add(Path.Combine(assemblyDir, relativePath));
            }

            // Strategy 3: Current directory
            possiblePaths.Add(Path.Combine(Directory.GetCurrentDirectory(), relativePath));

            // Strategy 4: Project root (for development)
            if (!string.IsNullOrEmpty(projectRelativePath))
            {
                var projectRoot = FindProjectRoot();
                if (!string.IsNullOrEmpty(projectRoot))
                {
                    possiblePaths.Add(Path.Combine(projectRoot, projectRelativePath));
                }
            }

            // Try each path
            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        /// <summary>
        /// Resolves a directory path using multiple strategies.
        /// </summary>
        /// <param name="relativePath">Relative path from base directory (e.g., "backend")</param>
        /// <param name="projectRelativePath">Optional path relative to project root (e.g., "backend")</param>
        /// <returns>First existing directory path found, or null if not found</returns>
        public static string? ResolveDirectoryPath(string relativePath, string? projectRelativePath = null)
        {
            var possiblePaths = new List<string>();

            // Strategy 1: App base directory
            var appBase = GetAppBaseDirectory();
            if (!string.IsNullOrEmpty(appBase))
            {
                possiblePaths.Add(Path.Combine(appBase, relativePath));
            }

            // Strategy 2: Assembly directory
            var assemblyDir = GetAssemblyDirectory();
            if (!string.IsNullOrEmpty(assemblyDir))
            {
                possiblePaths.Add(Path.Combine(assemblyDir, relativePath));
            }

            // Strategy 3: Current directory
            possiblePaths.Add(Path.Combine(Directory.GetCurrentDirectory(), relativePath));

            // Strategy 4: Project root (for development)
            if (!string.IsNullOrEmpty(projectRelativePath))
            {
                var projectRoot = FindProjectRoot();
                if (!string.IsNullOrEmpty(projectRoot))
                {
                    possiblePaths.Add(Path.Combine(projectRoot, projectRelativePath));
                }
            }

            // Try each path
            foreach (var path in possiblePaths)
            {
                if (Directory.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }
    }
}
