// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Razor;

namespace Microsoft.CodeAnalysis.Remote.Razor.Tooltip;

internal static class TypeNameStringResolver
{
    private static readonly Dictionary<string, string> s_primitiveDisplayTypeNameLookups = new(StringComparer.Ordinal)
    {
        [typeof(byte).FullName.AssumeNotNull()] = "byte",
        [typeof(sbyte).FullName.AssumeNotNull()] = "sbyte",
        [typeof(int).FullName.AssumeNotNull()] = "int",
        [typeof(uint).FullName.AssumeNotNull()] = "uint",
        [typeof(short).FullName.AssumeNotNull()] = "short",
        [typeof(ushort).FullName.AssumeNotNull()] = "ushort",
        [typeof(long).FullName.AssumeNotNull()] = "long",
        [typeof(ulong).FullName.AssumeNotNull()] = "ulong",
        [typeof(float).FullName.AssumeNotNull()] = "float",
        [typeof(double).FullName.AssumeNotNull()] = "double",
        [typeof(char).FullName.AssumeNotNull()] = "char",
        [typeof(bool).FullName.AssumeNotNull()] = "bool",
        [typeof(object).FullName.AssumeNotNull()] = "object",
        [typeof(string).FullName.AssumeNotNull()] = "string",
        [typeof(decimal).FullName.AssumeNotNull()] = "decimal",
    };

    public static bool TryGetSimpleName(string typeName, [NotNullWhen(returnValue: true)] out string? resolvedName)
    {
        if (typeName is null)
        {
            throw new ArgumentNullException(nameof(typeName));
        }

        if (s_primitiveDisplayTypeNameLookups.TryGetValue(typeName, out var simpleName))
        {
            resolvedName = simpleName;
            return true;
        }

        resolvedName = null;
        return false;
    }
}
