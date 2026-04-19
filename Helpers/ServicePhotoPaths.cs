using System;
using System.Collections.Generic;
using System.IO;
using ekz.Data;

namespace ekz.Helpers;

public static class ServicePhotoPaths
{
    /// <summary>
    /// 
    /// </summary>
    private static readonly Dictionary<string, string[]> aliasesByServiceName =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Аниме кастом"] =
            [
                "anime.png", "anime.jpg", "аниме.png", "кастом_аниме.png", "custom_anime.jpg", "1.png"
            ],
            ["Новогодний косплей"] =
            [
                "newyear.png", "ny.jpg", "новый_год.png", "ded_moroz.jpg", "2.png"
            ],
            ["Хэллоуин монстр"] =
            [
                "halloween.png", "hw.jpg", "хэллоуин.png", "monster.jpg", "3.png"
            ],
            ["Киберпанк имплант"] =
            [
                "cyberpunk.png", "cyber.jpg", "киберпанк.png", "neon.jpg", "4.png"
            ],
            ["Нуар детектив"] =
            [
                "noir.png", "detective.jpg", "нуар.png", "film_noir.jpg", "5.png"
            ]
        };

    /// <summary>
    /// 
    /// </summary>
    public static string? tryResolveForService(Service service)
    {
        var byId = tryResolvePath(service.Id);
        if (byId != null)
        {
            return byId;
        }

        if (!aliasesByServiceName.TryGetValue(service.Name, out var names))
        {
            return null;
        }

        foreach (var name in names)
        {
            var path = Path.Combine(resourcesFolder(), name);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    /// <summary>
    /// 
    /// </summary>
    public static string? tryResolvePath(int serviceId)
    {
        foreach (var ext in new[] { "png", "jpg", "jpeg", "webp", "gif" })
        {
            var path = Path.Combine(resourcesFolder(), $"service_{serviceId}.{ext}");
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    private static string resourcesFolder()
    {
        return Path.Combine(System.AppContext.BaseDirectory, "Ресурсы");
    }
}
