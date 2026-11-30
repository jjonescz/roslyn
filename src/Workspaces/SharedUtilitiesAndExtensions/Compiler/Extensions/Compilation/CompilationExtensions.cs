// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.PooledObjects;
using Microsoft.CodeAnalysis.Shared.Extensions;
using Microsoft.CodeAnalysis.Shared.Utilities;
using Roslyn.Utilities;

namespace Microsoft.CodeAnalysis;

internal static class CompilationExtensions
{
    public static ImmutableArray<Compilation> GetReferencedCompilations(this Compilation compilation)
    {
        var builder = ArrayBuilder<Compilation>.GetInstance();

        foreach (var reference in compilation.References.OfType<CompilationReference>())
        {
            builder.Add(reference.Compilation);
        }

        var previous = compilation.ScriptCompilationInfo?.PreviousScriptCompilation;
        while (previous != null)
        {
            builder.Add(previous);
            previous = previous.ScriptCompilationInfo?.PreviousScriptCompilation;
        }

        return builder.ToImmutableAndFree();
    }

    public static ImmutableArray<IAssemblySymbol> GetReferencedAssemblySymbols(this Compilation compilation, bool excludePreviousSubmissions = false)
    {
        // The first module of every assembly is its source module and the source
        // module always has the list of all referenced assemblies.
        var referencedAssemblySymbols = compilation.Assembly.Modules.First().ReferencedAssemblySymbols;

        if (excludePreviousSubmissions)
        {
            return referencedAssemblySymbols;
        }

        // Do a quick check first to avoid unnecessary allocations in case this is not a script compilation.
        var previous = compilation.ScriptCompilationInfo?.PreviousScriptCompilation;
        if (previous is null)
        {
            return referencedAssemblySymbols;
        }

        var builder = ArrayBuilder<IAssemblySymbol>.GetInstance();
        builder.AddRange(referencedAssemblySymbols);

        while (previous != null)
        {
            builder.Add(previous.Assembly);
            previous = previous.ScriptCompilationInfo?.PreviousScriptCompilation;
        }

        return builder.ToImmutableAndFree();
    }

    public static INamedTypeSymbol? ArgumentExceptionType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ArgumentException).GetRequiredFullName());

    public static INamedTypeSymbol? ArgumentNullExceptionType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ArgumentNullException).GetRequiredFullName());

    public static INamedTypeSymbol? ArgumentOutOfRangeExceptionType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ArgumentOutOfRangeException).GetRequiredFullName());

    public static INamedTypeSymbol? ArrayType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Array).GetRequiredFullName());

    public static INamedTypeSymbol? AttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Attribute).GetRequiredFullName());

    public static INamedTypeSymbol? BlockingCollectionOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(BlockingCollection<>).GetRequiredFullName());

    public static INamedTypeSymbol? CollectionOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Collection<>).GetRequiredFullName());

    public static INamedTypeSymbol? ExceptionType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Exception).GetRequiredFullName());

    public static INamedTypeSymbol? DebuggerDisplayAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(System.Diagnostics.DebuggerDisplayAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? StructLayoutAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(StructLayoutAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? InlineArrayAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.InlineArrayAttribute");

    public static INamedTypeSymbol? DesignerCategoryAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.ComponentModel.DesignerCategoryAttribute");

    public static INamedTypeSymbol? DesignerGeneratedAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("Microsoft.VisualBasic.CompilerServices.DesignerGeneratedAttribute");

    public static INamedTypeSymbol? HideModuleNameAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName("Microsoft.VisualBasic.HideModuleNameAttribute");

    public static INamedTypeSymbol? ThreadStaticAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ThreadStaticAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? FormattableStringType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(FormattableString).GetRequiredFullName());

    public static INamedTypeSymbol? IFormattableType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(IFormattable).GetRequiredFullName());

    public static INamedTypeSymbol? EventArgsType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(EventArgs).GetRequiredFullName());

    public static INamedTypeSymbol? NotImplementedExceptionType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(NotImplementedException).GetRequiredFullName());

    public static INamedTypeSymbol? EqualityComparerOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(EqualityComparer<>).GetRequiredFullName());

    public static INamedTypeSymbol? ActionType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Action).GetRequiredFullName());

    public static INamedTypeSymbol? ExpressionOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Linq.Expressions.Expression`1");

    public static INamedTypeSymbol? EditorBrowsableAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(EditorBrowsableAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? EditorBrowsableStateType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(EditorBrowsableState).GetRequiredFullName());

    public static INamedTypeSymbol? TaskType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Task).GetRequiredFullName());

    public static INamedTypeSymbol? TaskOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Task<>).GetRequiredFullName());

    public static INamedTypeSymbol? ValueTaskType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask");

    public static INamedTypeSymbol? ValueTaskOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask`1");

    public static INamedTypeSymbol? ICollectionOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ICollection<>).GetRequiredFullName());

    public static INamedTypeSymbol? IEnumerableType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(System.Collections.IEnumerable).GetRequiredFullName());

    public static INamedTypeSymbol? IEnumerableOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(IEnumerable<>).GetRequiredFullName());

    public static INamedTypeSymbol? IEnumeratorOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(IEnumerator<>).GetRequiredFullName());

    public static INamedTypeSymbol? IListOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(IList<>).GetRequiredFullName());

    public static INamedTypeSymbol? IReadOnlyListOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(IReadOnlyList<>).GetRequiredFullName());

    public static INamedTypeSymbol? ISetOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ISet<>).GetRequiredFullName());

    public static INamedTypeSymbol? IReadOnlySetOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(IReadOnlySet<>).GetRequiredFullName());

    public static INamedTypeSymbol? IAsyncEnumerableOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Collections.Generic.IAsyncEnumerable`1");

    public static INamedTypeSymbol? IAsyncEnumeratorOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Collections.Generic.IAsyncEnumerator`1");

    public static INamedTypeSymbol? ImmutableArrayOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ImmutableArray<>).GetRequiredFullName());

    public static INamedTypeSymbol? SerializableAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(SerializableAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? CoClassType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(CoClassAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? ComAliasNameAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ComAliasNameAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? SuppressMessageAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(SuppressMessageAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? TupleElementNamesAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(TupleElementNamesAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? NativeIntegerAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.NativeIntegerAttribute");

    public static INamedTypeSymbol? DynamicAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(DynamicAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? LazyOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Lazy<>).GetRequiredFullName());

    public static INamedTypeSymbol? ISerializableType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ISerializable).GetRequiredFullName());

    public static INamedTypeSymbol? SerializationInfoType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(SerializationInfo).GetRequiredFullName());

    public static INamedTypeSymbol? StreamingContextType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(StreamingContext).GetRequiredFullName());

    public static INamedTypeSymbol? OnDeserializingAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(OnDeserializingAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? OnDeserializedAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(OnDeserializedAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? OnSerializingAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(OnSerializingAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? OnSerializedAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(OnSerializedAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? ComRegisterFunctionAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ComRegisterFunctionAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? ComUnregisterFunctionAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ComUnregisterFunctionAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? ConditionalAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ConditionalAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? ObsoleteAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ObsoleteAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? SystemCompositionImportingConstructorAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Composition.ImportingConstructorAttribute");

    public static INamedTypeSymbol? SystemComponentModelCompositionImportingConstructorAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.ComponentModel.Composition.ImportingConstructorAttribute");

    public static INamedTypeSymbol? SystemIDisposableType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(IDisposable).GetRequiredFullName());

    public static INamedTypeSymbol? NotNullAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(NotNullAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? MaybeNullAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(MaybeNullAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? MaybeNullWhenAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(MaybeNullWhenAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? AllowNullAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(AllowNullAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? DisallowNullAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(DisallowNullAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? DataMemberAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(DataMemberAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? DataContractAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(DataContractAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? AsyncMethodBuilderAttribute(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.AsyncMethodBuilderAttribute");

    public static INamedTypeSymbol? CancellationTokenType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(CancellationToken).GetRequiredFullName());

    public static INamedTypeSymbol? ValueTupleType(this Compilation compilation, int arity)
        => compilation.GetTypeByMetadataName($"System.ValueTuple`{arity}");

    public static INamedTypeSymbol? ListOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(List<>).GetRequiredFullName());

    public static INamedTypeSymbol? ReadOnlySpanOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(ReadOnlySpan<>).GetRequiredFullName());

    public static INamedTypeSymbol? SpanOfTType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(Span<>).GetRequiredFullName());

    public static INamedTypeSymbol? InterpolatedStringHandlerAttributeType(this Compilation compilation)
        => compilation.GetTypeByMetadataName(typeof(InterpolatedStringHandlerAttribute).GetRequiredFullName());

    public static INamedTypeSymbol? DateOnlyType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.DateOnly");

    public static INamedTypeSymbol? TimeOnlyType(this Compilation compilation)
        => compilation.GetTypeByMetadataName("System.TimeOnly");

    /// <summary>
    /// Gets a type by its metadata name to use for code analysis within a <see cref="Compilation"/>. This method
    /// attempts to find the "best" symbol to use for code analysis, which is the symbol matching the first of the
    /// following rules.
    ///
    /// <list type="number">
    ///   <item><description>
    ///     If only one type with the given name is found within the compilation and its referenced assemblies, that
    ///     type is returned regardless of accessibility.
    ///   </description></item>
    ///   <item><description>
    ///     If the current <paramref name="compilation"/> defines the symbol, that symbol is returned.
    ///   </description></item>
    ///   <item><description>
    ///     If exactly one referenced assembly defines the symbol in a manner that makes it visible to the current
    ///     <paramref name="compilation"/>, that symbol is returned.
    ///   </description></item>
    ///   <item><description>
    ///     Otherwise, this method returns <see langword="null"/>.
    ///   </description></item>
    /// </list>
    /// </summary>
    /// <param name="compilation">The <see cref="Compilation"/> to consider for analysis.</param>
    /// <param name="fullyQualifiedMetadataName">The fully-qualified metadata type name to find.</param>
    /// <returns>The symbol to use for code analysis; otherwise, <see langword="null"/>.</returns>
    public static INamedTypeSymbol? GetBestTypeByMetadataName(this Compilation compilation, string fullyQualifiedMetadataName)
    {
        INamedTypeSymbol? type = null;

        foreach (var currentType in compilation.GetTypesByMetadataName(fullyQualifiedMetadataName))
        {
            if (ReferenceEquals(currentType.ContainingAssembly, compilation.Assembly))
            {
                Debug.Assert(type is null);
                return currentType;
            }

            switch (currentType.GetResultantVisibility())
            {
                case SymbolVisibility.Public:
                case SymbolVisibility.Internal when currentType.ContainingAssembly.GivesAccessTo(compilation.Assembly):
                    break;

                default:
                    continue;
            }

            if (type is object)
            {
                // Multiple visible types with the same metadata name are present
                return null;
            }

            type = currentType;
        }

        return type;
    }

    /// <summary>
    /// Gets implicit method, that wraps top-level statements.
    /// </summary>
    public static IMethodSymbol? GetTopLevelStatementsMethod(this Compilation compilation)
    {
        foreach (var candidateTopLevelType in compilation.SourceModule.GlobalNamespace.GetTypeMembers(WellKnownMemberNames.TopLevelStatementsEntryPointTypeName, arity: 0))
        {
            foreach (var candidateMember in candidateTopLevelType.GetMembers(WellKnownMemberNames.TopLevelStatementsEntryPointMethodName))
            {
                if (candidateMember is IMethodSymbol method)
                    return method;
            }
        }

        return null;
    }

    public static INamedTypeSymbol? TryGetCallingConventionSymbol(this Compilation compilation, string callingConvention)
        => compilation.GetBestTypeByMetadataName($"System.Runtime.CompilerServices.CallConv{callingConvention}");
}
