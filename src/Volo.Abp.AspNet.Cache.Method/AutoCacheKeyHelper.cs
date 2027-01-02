using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Volo.Abp.AspNet.Cache.Method;

internal static class AutoCacheKeyHelper
{
    public static string? CreateEntityKey(object?[]? keys)
    {
        if (keys == null || keys.Length == 0)
        {
            return null;
        }

        var builder = new StringBuilder();
        for (var i = 0; i < keys.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(';');
            }

            builder.Append(EncodeKeyPart(keys[i]));
        }

        return builder.ToString();
    }

    private static string EncodeKeyPart(object? value)
    {
        if (value == null)
        {
            return "N";
        }

        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        return text.Length.ToString(CultureInfo.InvariantCulture) + ":" + text;
    }
}
