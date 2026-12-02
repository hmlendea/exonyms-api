using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace ExonymsAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class SourceFileConventionTests
    {
        private static readonly string RepositoryRoot = FindRepositoryRoot();
        private static readonly string ProductionFolder = Path.Combine(RepositoryRoot, "ExonymsAPI");
        private static readonly string[] SourcePaths =
            Directory
                .GetFiles(ProductionFolder, "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                    && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)
                    && !Path.GetFileName(path).EndsWith(".g.cs"))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

        private static string SourceText(string path)
            => File.ReadAllText(path);

        [Test]
        public void GivenProductionSources_WhenEnumerated_ThenAtLeastOneFileExists()
        {
            Assert.That(SourcePaths, Is.Not.Empty, "No production sources were found.");
        }

        [Test]
        [TestCaseSource(nameof(SourcePaths))]
        public void GivenSourceFile_WhenCheckingOneTypePerFile_ThenExactlyOneTypeIsDeclared(string path)
        {
            var tree = CSharpSyntaxTree.ParseText(SourceText(path));
            int typeCount = tree.GetRoot()
                .DescendantNodes()
                .OfType<TypeDeclarationSyntax>()
                .Count();

            Assert.That(typeCount, Is.EqualTo(1),
                $"The file {GetRelativePath(path)} declares {typeCount} types; exactly one type per file is required.");
        }

        [Test]
        [TestCaseSource(nameof(SourcePaths))]
        public void GivenSourceFile_WhenCheckingFilenameMatch_ThenFilenameStemMatchesTypeName(string path)
        {
            var tree = CSharpSyntaxTree.ParseText(SourceText(path));
            var type = tree.GetRoot()
                .DescendantNodes()
                .OfType<TypeDeclarationSyntax>()
                .SingleOrDefault();

            string expected = Path.GetFileNameWithoutExtension(path);
            string actual = type is null ? string.Empty : type.Identifier.ValueText;

            Assert.That(expected, Is.EqualTo(actual),
                $"The file {GetRelativePath(path)} is named {expected} but its type is named {actual}.");
        }

        [Test]
        [TestCaseSource(nameof(SourcePaths))]
        public void GivenSourceFile_WhenCheckingNamespace_ThenBlockNamespaceIsUsed(string path)
        {
            var sourceText = SourceText(path);
            var tree = CSharpSyntaxTree.ParseText(sourceText);

            Assert.That(
                tree.GetRoot().DescendantNodes().OfType<NamespaceDeclarationSyntax>().Any(),
                Is.True,
                $"The file {GetRelativePath(path)} uses a file-scoped namespace; a block namespace is required.");

            AssertNoFileScopedNamespaceMarker(sourceText, path);
        }

        [Test]
        [TestCaseSource(nameof(SourcePaths))]
        public void GivenSourceFile_WhenCheckingNamespaceFolder_ThenNamespaceMirrorsFolders(string path)
        {
            var tree = CSharpSyntaxTree.ParseText(SourceText(path));
            var ns = tree.GetRoot().DescendantNodes().OfType<NamespaceDeclarationSyntax>().SingleOrDefault();

            if (ns is null)
            {
                Assert.Ignore($"The file {GetRelativePath(path)} declares no namespace.");
            }

            string relativeFolder = GetRelativeFolder(path);
            string expected = relativeFolder.Length == 0 ? "ExonymsAPI"
                : "ExonymsAPI." + relativeFolder.Replace(Path.DirectorySeparatorChar, '.');

            Assert.That(ns.Name.ToString(), Is.EqualTo(expected),
                $"The file {GetRelativePath(path)} declares namespace {ns.Name} but its folder implies {expected}.");
        }

        [Test]
        [TestCaseSource(nameof(SourcePaths))]
        public void GivenSourceFile_WhenCheckingUsings_ThenUsingsAreAboveNamespaceGroupedAndOrdered(string path)
        {
            string[] lines = SourceText(path).Split('\n');
            int lastUsing = -1;
            int namespaceLine = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].TrimStart();
                if (trimmed.StartsWith("using "))
                {
                    lastUsing = i;
                }
                else if (trimmed.StartsWith("namespace ") && lastUsing >= 0)
                {
                    namespaceLine = i;
                    break;
                }
            }

            Assert.That(lastUsing, Is.GreaterThanOrEqualTo(0), $"The file {GetRelativePath(path)} has no using directives.");
            Assert.That(namespaceLine, Is.GreaterThan(lastUsing),
                $"The file {GetRelativePath(path)} declares a namespace before its using directives.");

            string[] usings = lines
                .Take(lastUsing + 1)
                .Select(l => l.Trim())
                .Where(l => l.StartsWith("using ") && l.EndsWith(";"))
                .Select(l => l["using".Length..].TrimEnd().TrimEnd(';').Trim())
                .ToArray();

            int[] groupIndex = usings.Select(ClassifyUsingGroup).ToArray();
            for (int i = 1; i < groupIndex.Length; i++)
            {
                Assert.That(groupIndex[i], Is.GreaterThanOrEqualTo(groupIndex[i - 1]),
                    $"The file {GetRelativePath(path)} has using directives out of group order around {usings[i]}.");
            }

            for (int g = 0; g <= 3; g++)
            {
                string[] group = usings.Where((_, i) => groupIndex[i] == g).ToArray();
                Assert.That(group, Is.Ordered, StringComparer.Ordinal,
                    $"The file {GetRelativePath(path)} has unordered using directives in group {g}.");
            }
        }

        [Test]
        [TestCaseSource(nameof(SourcePaths))]
        public void GivenSourceFile_WhenCheckingLayout_ThenExactlyOneBlankLineBeforeNamespace(string path)
        {
            string[] lines = SourceText(path).Split('\n');
            int lastUsing = lines.Length - 1;
            int namespaceLine = -1;

            for (int i = lines.Length - 1; i >= 0; i--)
            {
                if (lines[i].TrimStart().StartsWith("using "))
                {
                    lastUsing = i;
                    break;
                }
            }

            for (int i = lastUsing + 1; i < lines.Length; i++)
            {
                if (lines[i].TrimStart().StartsWith("namespace "))
                {
                    namespaceLine = i;
                    break;
                }
            }

            Assert.That(namespaceLine, Is.GreaterThan(lastUsing + 1),
                $"The file {GetRelativePath(path)} declares its namespace immediately after the last using.");

            int blankBetween = 0;
            for (int i = lastUsing + 1; i < namespaceLine; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    blankBetween++;
                }
                else
                {
                    Assert.Fail($"The file {GetRelativePath(path)} contains non-whitespace text between its last using and its namespace.");
                }
            }

            Assert.That(blankBetween, Is.EqualTo(1),
                $"The file {GetRelativePath(path)} has {blankBetween} blank lines between its last using and its namespace; exactly one is required.");
        }

        [Test]
        public void GivenNonStaticClasses_WhenCheckingInterfacePairing_ThenColocatedInterfacesExist()
        {
            var compilation = CSharpCompilation.Create(
                "architecture-check",
                SourcePaths.Select(path => CSharpSyntaxTree.ParseText(SourceText(path))),
                references: new[]
                {
                    MetadataReference.CreateFromFile(typeof(object).Assembly.Location)
                });

            foreach (string path in SourcePaths)
            {
                var tree = CSharpSyntaxTree.ParseText(SourceText(path));
                var model = compilation.GetSemanticModel(tree);

                foreach (var classDecl in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    var symbol = model.GetDeclaredSymbol(classDecl);
                    if (symbol is null || symbol.IsStatic)
                    {
                        continue;
                    }

                    bool hasPublicInstanceMethod = classDecl.Members.OfType<MethodDeclarationSyntax>()
                        .Any(m => m.Modifiers.Any(SyntaxKind.PublicKeyword) && !m.Modifiers.Any(SyntaxKind.StaticKeyword));
                    if (!hasPublicInstanceMethod)
                    {
                        continue;
                    }

                    string expectedInterface = "I" + symbol.Name;
                    string expectedMetadataName = symbol.ContainingNamespace.ToDisplayString() + "." + expectedInterface;

                    Assert.That(
                        compilation.GetTypesByMetadataName(expectedMetadataName).Any(),
                        Is.True,
                        $"The class {symbol} in {GetRelativePath(path)} has public instance methods but no colocated interface {expectedInterface}.");
                }
            }
        }

        [Test]
        public void GivenClasses_WhenCheckingSealing_ThenNonStaticClassesAreSealed()
        {
            foreach (string path in SourcePaths)
            {
                var tree = CSharpSyntaxTree.ParseText(SourceText(path));

                foreach (var classDecl in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool isStatic = classDecl.Modifiers.Any(SyntaxKind.StaticKeyword);
                    bool isSealed = classDecl.Modifiers.Any(SyntaxKind.SealedKeyword);

                    if (!isStatic && !isSealed)
                    {
                        Assert.Fail($"The file {GetRelativePath(path)} declares a non-static, non-sealed class {classDecl.Identifier.ValueText}.");
                    }
                }
            }
        }

        [Test]
        [TestCaseSource(nameof(SourcePaths))]
        public void GivenSourceFile_WhenCheckingForbiddenSyntax_ThenNoVarNoTernaryNoNullEquality(string path)
        {
            var tree = CSharpSyntaxTree.ParseText(SourceText(path));
            var root = tree.GetRoot();

            Assert.That(root.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Any(id => id.Identifier.ValueText == "var" && id.Parent is VariableDeclarationSyntax),
                Is.False,
                $"The file {GetRelativePath(path)} uses var; explicit types are required.");

            Assert.That(root.DescendantNodes().OfType<ConditionalExpressionSyntax>().Any(),
                Is.False,
                $"The file {GetRelativePath(path)} uses a ternary expression; if/else is required.");

            string source = SourceText(path);
            Assert.That(source, Does.Not.Contain("== null"),
                $"The file {GetRelativePath(path)} uses == null; is null is required.");
            Assert.That(source, Does.Not.Contain("!= null"),
                $"The file {GetRelativePath(path)} uses != null; is not null is required.");
        }

        private static void AssertNoFileScopedNamespaceMarker(string sourceText, string path)
        {
            foreach (string line in sourceText.Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("namespace ") && trimmed.EndsWith(";"))
                {
                    Assert.Fail($"The file {GetRelativePath(path)} uses a file-scoped namespace declaration.");
                }
            }
        }

        private static int ClassifyUsingGroup(string usingName)
        {
            if (usingName.StartsWith("System."))
            {
                return 0;
            }

            if (usingName.StartsWith("Microsoft."))
            {
                return 1;
            }

            return usingName.StartsWith("ExonymsAPI.") ? 3 : 2;
        }

        private static string GetRelativePath(string path)
            => MakeRelative(path, RepositoryRoot);

        private static string GetRelativeFolder(string path)
        {
            string directory = Path.GetDirectoryName(path)!;
            string relativeDirectory = MakeRelative(directory, ProductionFolder);
            return relativeDirectory;
        }

        private static string MakeRelative(string path, string basePath)
        {
            Uri baseUri = new(basePath.EndsWith(Path.DirectorySeparatorChar.ToString())
                ? basePath
                : basePath + Path.DirectorySeparatorChar);
            Uri pathUri = new(path);
            string relative = baseUri.MakeRelativeUri(pathUri).ToString();
            return relative.Replace('/', Path.DirectorySeparatorChar);
        }

        private static string FindRepositoryRoot()
        {
            string? directory = TestContext.CurrentContext.TestDirectory;
            while (directory is not null && !File.Exists(Path.Combine(directory, "ExonymsAPI.slnx")))
            {
                directory = Path.GetDirectoryName(directory);
            }

            return directory ?? throw new InvalidOperationException("ExonymsAPI.slnx was not found walking up from the test directory.");
        }
    }
}
