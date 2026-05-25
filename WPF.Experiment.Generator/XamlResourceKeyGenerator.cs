using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace WPF.Experiment.Generator
{
    [Generator]
    public sealed class XamlResourceKeyGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            // 查找带有 [XamlResourceKey] 的 static partial class
            var classes = context.SyntaxProvider
                .CreateSyntaxProvider(
                    predicate: static (node, _) =>
                        node is ClassDeclarationSyntax cds &&
                        cds.AttributeLists.Count > 0,

                    transform: static (ctx, _) =>
                    {
                        var cds = (ClassDeclarationSyntax)ctx.Node;

                        // 必须是 static class
                        if (!cds.Modifiers.Any(SyntaxKind.StaticKeyword))
                            return null;

                        var symbol = ctx.SemanticModel.GetDeclaredSymbol(cds) as INamedTypeSymbol;
                        if (symbol == null)
                            return null;

                        var attr = symbol.GetAttributes().FirstOrDefault(a =>
                            a.AttributeClass?.Name is
                                "XamlResourceKeyAttribute" or
                                "XamlResourceKey");

                        if (attr == null)
                            return null;

                        var files = ImmutableArray.CreateBuilder<string>();

                        if (attr.ConstructorArguments.Length > 0)
                        {
                            var arg = attr.ConstructorArguments[0];

                            if (arg.Kind == TypedConstantKind.Array)
                            {
                                foreach (var item in arg.Values)
                                {
                                    if (item.Value is string s && !string.IsNullOrWhiteSpace(s))
                                    {
                                        files.Add(NormalizePath(s));
                                    }
                                }
                            }
                            else if (arg.Value is string s)
                            {
                                files.Add(NormalizePath(s));
                            }
                        }

                        if (files.Count == 0)
                            return null;

                        return new ClassInfo(
                            Namespace: symbol.ContainingNamespace.IsGlobalNamespace
                                ? null
                                : symbol.ContainingNamespace.ToDisplayString(),

                            Name: symbol.Name,

                            Files: files.ToImmutable());
                    })
                .Where(static x => x is not null)!;

            // 获取 AdditionalFiles
            var additionalFiles = context.AdditionalTextsProvider
                .Where(static file =>
                    file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase));

            // 收集 AdditionalFiles
            var collectedFiles = additionalFiles.Collect();

            // 组合
            var combined = classes.Combine(collectedFiles);

            context.RegisterSourceOutput(combined, static (spc, source) =>
            {
                var classInfo = source.Left!;
                var additionalTexts = source.Right;

                var keys = new Dictionary<string, string>(StringComparer.Ordinal);

                foreach (var wantedFile in classInfo.Files)
                {
                    AdditionalText? matchedFile = null;

                    foreach (var file in additionalTexts)
                    {
                        var path = NormalizePath(file.Path);

                        // 支持：
                        // Resources\Lang.xaml
                        // Lang.xaml
                        if (path.EndsWith(wantedFile, StringComparison.OrdinalIgnoreCase) ||
                            Path.GetFileName(path)
                                .Equals(Path.GetFileName(wantedFile), StringComparison.OrdinalIgnoreCase))
                        {
                            matchedFile = file;
                            break;
                        }
                    }

                    if (matchedFile == null)
                    {
                        spc.ReportDiagnostic(Diagnostic.Create(
                            MissingFileDescriptor,
                            Location.None,
                            wantedFile));

                        continue;
                    }

                    var text = matchedFile.GetText()?.ToString();

                    if (string.IsNullOrWhiteSpace(text))
                        continue;

                    try
                    {
                        var document = XDocument.Parse(text);

                        foreach (var element in document.Descendants())
                        {
                            foreach (var attr in element.Attributes())
                            {
                                // 匹配:
                                // x:Key
                                // Key
                                if (attr.Name.LocalName is not ("Key" or "x:Key"))
                                    continue;

                                var value = attr.Value.Trim();

                                if (string.IsNullOrWhiteSpace(value))
                                    continue;

                                var propertyName = SanitizeIdentifier(value);

                                var uniqueName = propertyName;
                                var suffix = 1;

                                while (keys.ContainsKey(uniqueName))
                                {
                                    uniqueName = $"{propertyName}_{suffix++}";
                                }

                                keys[uniqueName] = value;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        spc.ReportDiagnostic(Diagnostic.Create(
                            ParseErrorDescriptor,
                            Location.None,
                            matchedFile.Path,
                            ex.Message));
                    }
                }

                if (keys.Count == 0)
                {
                    spc.ReportDiagnostic(Diagnostic.Create(
                        NoKeysDescriptor,
                        Location.None,
                        classInfo.Name));

                    return;
                }

                var sb = new StringBuilder();

                sb.AppendLine("// <auto-generated/>");
                sb.AppendLine("#nullable enable");

                if (!string.IsNullOrWhiteSpace(classInfo.Namespace))
                {
                    sb.AppendLine($"namespace {classInfo.Namespace};");
                    sb.AppendLine();
                }

                sb.AppendLine($"public static partial class {classInfo.Name}");
                sb.AppendLine("{");

                foreach (var kv in keys.OrderBy(k => k.Key))
                {
                    sb.AppendLine(
                        $"    public const string {kv.Key} = @\"{kv.Value}\";");
                }

                sb.AppendLine("}");

                var hintName =
                    $"{classInfo.Namespace}.{classInfo.Name}.g.cs";

                spc.AddSource(
                    hintName,
                    SourceText.From(sb.ToString(), Encoding.UTF8));
            });
        }

        private static string NormalizePath(string path)
        {
            return path.Replace('/', '\\');
        }

        private static string SanitizeIdentifier(string key)
        {
            var sb = new StringBuilder();

            for (var i = 0; i < key.Length; i++)
            {
                var c = key[i];

                if (i == 0)
                {
                    if (char.IsLetter(c) || c == '_')
                    {
                        sb.Append(c);
                    }
                    else
                    {
                        sb.Append('_');

                        if (char.IsLetterOrDigit(c))
                            sb.Append(c);
                    }

                    continue;
                }

                if (char.IsLetterOrDigit(c) || c == '_')
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('_');
                }
            }

            if (sb.Length == 0)
                return "_";

            return sb.ToString();
        }

        private sealed record ClassInfo(
            string? Namespace,
            string Name,
            ImmutableArray<string> Files);

        #region Diagnostics

        private static readonly DiagnosticDescriptor MissingFileDescriptor =
            new(
                id: "XRK001",
                title: "XAML file not found",
                messageFormat: "Cannot find XAML AdditionalFile: {0}",
                category: "XamlResourceKeyGenerator",
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor ParseErrorDescriptor =
            new(
                id: "XRK002",
                title: "XAML parse error",
                messageFormat: "Failed to parse XAML file '{0}': {1}",
                category: "XamlResourceKeyGenerator",
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor NoKeysDescriptor =
            new(
                id: "XRK003",
                title: "No keys found",
                messageFormat: "No x:Key found for class '{0}'",
                category: "XamlResourceKeyGenerator",
                DiagnosticSeverity.Info,
                isEnabledByDefault: true);

        #endregion
    }
}
