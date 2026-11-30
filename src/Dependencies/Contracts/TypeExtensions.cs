// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

#nullable enable

using System;

namespace Roslyn.Utilities;

internal static class TypeExtensions
{
    public static string GetRequiredFullName(this Type type)
    {
        var fullName = type.FullName;
        RoslynDebug.Assert(fullName is not null);
        return fullName;
    }
}
