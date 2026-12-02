using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using NUnit.Framework;

namespace ExonymsAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class ProjectConventionTests
    {
        private static readonly string RepositoryRoot = FindRepositoryRoot();
        private static readonly string ProductionFolder = Path.Combine(RepositoryRoot, "ExonymsAPI");
        private static readonly string ProductionProject = Path.Combine(ProductionFolder, "ExonymsAPI.csproj");
        private static readonly XDocument ProductionProjectDocument = XDocument.Load(ProductionProject);

        private static readonly string[] DefaultTestFolders =
        [
            Path.Combine(RepositoryRoot, "ExonymsAPI.UnitTests"),
            Path.Combine(RepositoryRoot, "ExonymsAPI.IntegrationTests"),
            Path.Combine(RepositoryRoot, "ExonymsAPI.ArchitectureTests")
        ];

        [Test]
        public void GivenSlxn_WhenCheckingShape_ThenSdkStyleWithoutDeclaration()
        {
            string slxn = Path.Combine(RepositoryRoot, "ExonymsAPI.slxn");
            foreach (string candidate in Directory.GetFiles(RepositoryRoot, "*.slnx"))
            {
                string content = File.ReadAllText(candidate);

                Assert.That(content, Does.Not.StartWith("<?xml"),
                    $"The solution file {GetRelativePath(candidate)} contains an XML declaration.");

                Assert.That(content, Does.StartWith("<Solution>"),
                    $"The solution file {GetRelativePath(candidate)} does not start with <Solution>.");

                Assert.That(content.EndsWith("</Solution>"),
                    $"The solution file {GetRelativePath(candidate)} does not end with </Solution>.");

                XmlDocument document = new();
                document.LoadXml(content);
                Assert.That(document.DocumentElement, Is.Not.Null);
                Assert.That(document.DocumentElement.Attributes.Count, Is.Zero,
                    $"The root element of {GetRelativePath(candidate)} declares attributes.");

                foreach (var projectElement in document.DocumentElement.SelectNodes("/Solution/Project"))
                {
                    var element = (XmlElement)projectElement;
                    var attributes = element.Attributes.Cast<XmlAttribute>().Select(a => a.Name).ToArray();
                    Assert.That(attributes, Is.EquivalentTo(new[] { "Path" }),
                        $"Project element in {GetRelativePath(candidate)} has attributes other than Path.");
                }
            }
        }

        [Test]
        public void GivenProductionProject_WhenCheckingTargetFramework_ThenNet10OrNewer()
        {
            string targetFramework = ProductionProjectDocument
                .Descendants("TargetFramework")
                .Select(element => (string?)element)
                .FirstOrDefault(framework => framework is not null) ?? string.Empty;

            Assert.That(targetFramework, Is.EqualTo("net10.0"),
                $"The production project targets {targetFramework}; net10.0 is required.");
        }

        [Test]
        public void GivenProductionProject_WhenCheckingImplicitUsings_ThenDisabled()
        {
            string value = ProductionProjectDocument
                .Descendants("ImplicitUsings")
                .Select(element => (string?)element)
                .First(value => value is not null) ?? string.Empty;

            Assert.That(value, Is.EqualTo("disable"),
                $"ImplicitUsings is {value}; disable is required.");
        }

        [Test]
        public void GivenProductionProject_WhenCheckingLanguageVersionAndNullable_ThenLatestAndEnabled()
        {
            string langVersion = ProductionProjectDocument
                .Descendants("LangVersion")
                .Select(element => (string?)element)
                .First(value => value is not null) ?? string.Empty;

            string nullable = ProductionProjectDocument
                .Descendants("Nullable")
                .Select(element => (string?)element)
                .First(value => value is not null) ?? string.Empty;

            Assert.That(langVersion, Is.EqualTo("latest"),
                $"LangVersion is {langVersion}; latest is required.");

            Assert.That(nullable, Is.EqualTo("enable"),
                $"Nullable is {nullable}; enable is required.");
        }

        [Test]
        public void GivenProductionProject_WhenCheckingPackageReferences_ThenAlphabeticalAndNoInternalsVisibleTo()
        {
            var packageReferences = ProductionProjectDocument.Descendants("PackageReference")
                .Select(element => (string?)element.Attribute("Include"))
                .Where(name => name is not null)
                .ToArray();

            Assert.That(packageReferences, Is.Ordered, StringComparer.Ordinal,
                "PackageReference elements are not alphabetically ordered.");

            var internalsVisibleTo = ProductionProjectDocument.Descendants()
                .Where(element =>
                    string.Equals(element.Name.LocalName, "InternalsVisibleTo") ||
                    (string.Equals(element.Name.LocalName, "AssemblyAttribute")
                        && ((string?)element.Attribute("Include"))?.Contains(
                            nameof(System.Runtime.CompilerServices.InternalsVisibleToAttribute),
                            StringComparison.Ordinal) is true))
                .ToArray();

            Assert.That(internalsVisibleTo, Is.Empty,
                "The production project declares InternalsVisibleTo.");
        }

        [Test]
        public void GivenProductionReferences_WhenCheckingDeclarations_ThenTestDependenciesAreExcluded()
        {
            var testReferences = ProductionProjectDocument.Descendants()
                .Where(element => element.Name.LocalName is "PackageReference" or "Reference" or "ProjectReference")
                .Select(element => (string?)element.Attribute("Include"))
                .Where(name => name is not null && IsTestReference(name))
                .ToArray();

            Assert.That(testReferences, Is.Empty,
                $"The production project declares test references: {string.Join(", ", testReferences)}.");
        }

        [Test]
        public void GivenTestProjects_WhenCheckingFlags_ThenIsTestProjectAndExcludedFromCoverage()
        {
            foreach (string testFolder in DefaultTestFolders)
            {
                string? csproj = Directory.GetFiles(testFolder, "*.csproj").FirstOrDefault();
                Assert.That(csproj, Is.Not.Null, $"No csproj found in {GetRelativePath(testFolder)}.");

                var document = XDocument.Load(csproj);
                var propertyGroup = document.Descendants("PropertyGroup").FirstOrDefault();

                string isTestProject = propertyGroup?.Element("IsTestProject")?.Value ?? string.Empty;
                string excludeFromCoverage = propertyGroup?.Element("ExcludeFromCodeCoverage")?.Value ?? string.Empty;

                Assert.That(isTestProject, Is.EqualTo("true"),
                    $"The project {GetRelativePath(csproj)} does not set IsTestProject=true.");
                Assert.That(excludeFromCoverage, Is.EqualTo("true"),
                    $"The project {GetRelativePath(csproj)} does not set ExcludeFromCodeCoverage=true.");
            }
        }

        private static bool IsTestReference(string referenceName) =>
            referenceName.Contains("Tests", StringComparison.OrdinalIgnoreCase) ||
            referenceName.Contains("TestPlatform", StringComparison.OrdinalIgnoreCase) ||
            referenceName.Contains("Test.Sdk", StringComparison.OrdinalIgnoreCase) ||
            referenceName.Contains("NUnit", StringComparison.OrdinalIgnoreCase) ||
            referenceName.Contains("xunit", StringComparison.OrdinalIgnoreCase) ||
            referenceName.Contains("Moq", StringComparison.OrdinalIgnoreCase) ||
            referenceName.Contains("ArchUnit", StringComparison.OrdinalIgnoreCase);

        private static string GetRelativePath(string path)
            => MakeRelative(path, RepositoryRoot);

        private static string MakeRelative(string path, string basePath)
        {
            Uri baseUri = new(basePath.EndsWith(Path.DirectorySeparatorChar.ToString())
                ? basePath
                : basePath + Path.DirectorySeparatorChar);
            Uri pathUri = new(path);
            return baseUri.MakeRelativeUri(pathUri).ToString().Replace('/', Path.DirectorySeparatorChar);
        }

        private static string FindRepositoryRoot()
        {
            string? directory = TestContext.CurrentContext.TestDirectory;
            while (directory is not null && !File.Exists(Path.Combine(directory, "ExonymsAPI.slxn")))
            {
                directory = Path.GetDirectoryName(directory);
            }

            return directory ?? throw new InvalidOperationException("ExonymsAPI.slxn was not found walking up from the test directory.");
        }
    }
}
