using System;
using System.IO;

namespace ekz.Helpers;

/// <summary>
/// 
/// </summary>
public static class AppResourcePaths
{
    public static string ResourcesDirectory =>
        Path.Combine(AppContext.BaseDirectory, "Ресурсы");

    /// <summary>
    /// 
    /// </summary>
    public static string? tryResolveLogoPath()
    {
        foreach (var relative in new[]
                 {
                     Path.Combine("Ресурсы", "Logo.png"),
                     Path.Combine("Ресурсы", "Logo.ico"),
                     Path.Combine("Ресурсы", "Ресурсы", "Logo.png"),
                     Path.Combine("Ресурсы", "Ресурсы", "Logo.ico"),
                     "Logo.png",
                     "Logo.ico"
                 })
        {
            var path = Path.Combine(AppContext.BaseDirectory, relative);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }
}
