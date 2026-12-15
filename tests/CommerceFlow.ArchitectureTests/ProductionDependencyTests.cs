using System.Reflection;
using System.Xml.Linq;

namespace CommerceFlow.ArchitectureTests;

/// <summary>
/// Fails when a project reference crosses a boundary from the solution structure.
/// The suite reads both the project files and the compiled assembly references.
/// </summary>
public sealed class ProductionDependencyTests
{
    private static readonly string[] ServiceAreas =
    [
        "Catalogue",
        "Ordering",
        "Inventory",
        "Payment",
        "Fulfilment",
        "Notification",
        "Gateway",
        "Simulations",
    ];

    private static readonly string[] ForbiddenFrameworkPrefixes =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "WolverineFx",
        "Npgsql",
        "Yarp",
        "RabbitMQ",
    ];

    [Fact]
    public void This_suite_references_every_production_project()
    {
        var production = ProductionProjects()
            .Select(CanonicalPath)
            .ToArray();
        var referenced = ProjectReferences(ArchitectureSuiteProject())
            .Select(CanonicalPath)
            .ToArray();

        referenced.Should().BeEquivalentTo(production);
    }

    [Fact]
    public void Domain_projects_stay_free_of_host_and_infrastructure_frameworks()
    {
        var domainProjects = ProductionProjects().Where(IsDomainProject).ToArray();
        domainProjects.Should().NotBeEmpty();

        foreach (var project in domainProjects)
        {
            SdkOf(project).Should().Be("Microsoft.NET.Sdk");
            PackageReferences(project).Should().BeEmpty($"{project} is a domain project");

            foreach (var reference in ProjectReferences(project))
            {
                Path.GetFileName(reference).Should().Be(
                    "CommerceFlow.BuildingBlocks.csproj",
                    $"{project} may reference building blocks only");
            }

            var assembly = LoadCopiedAssembly(project);
            var referencedNames = assembly.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .OfType<string>()
                .ToArray();

            referencedNames.Should().NotContain(
                name => IsForbiddenFramework(name),
                $"{Path.GetFileNameWithoutExtension(project)} referenced a host or infrastructure assembly");
        }
    }

    [Fact]
    public void Building_blocks_do_not_reference_a_service_or_a_framework()
    {
        var project = ProductionProjects().Single(path =>
            Path.GetFileName(path).Equals("CommerceFlow.BuildingBlocks.csproj", StringComparison.OrdinalIgnoreCase));

        SdkOf(project).Should().Be("Microsoft.NET.Sdk");
        PackageReferences(project).Should().BeEmpty();
        ProjectReferences(project).Should().BeEmpty();

        var referencedNames = LoadCopiedAssembly(project)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .OfType<string>()
            .ToArray();

        referencedNames.Should().NotContain(name => name.StartsWith("CommerceFlow.", StringComparison.Ordinal));
        referencedNames.Should().NotContain(name => IsForbiddenFramework(name));

        var typeNames = LoadCopiedAssembly(project).GetTypes().Select(type => type.Name).ToArray();
        typeNames.Should().NotContain(["Money", "Sku", "Order", "Product", "Cart"]);
    }

    [Fact]
    public void Only_api_hosts_use_the_web_sdk()
    {
        foreach (var project in ProductionProjects())
        {
            var sdk = SdkOf(project);
            if (Path.GetFileName(project).EndsWith(".Api.csproj", StringComparison.OrdinalIgnoreCase))
            {
                sdk.Should().Be("Microsoft.NET.Sdk.Web", Path.GetFileName(project));
                continue;
            }

            sdk.Should().Be("Microsoft.NET.Sdk", Path.GetFileName(project));
        }
    }

    [Fact]
    public void A_service_does_not_reference_another_service()
    {
        foreach (var project in ProductionProjects())
        {
            var owner = AreaOf(project);
            if (owner is null || !ServiceAreas.Contains(owner, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var reference in ProjectReferences(project))
            {
                var referencedArea = AreaOf(reference);
                if (referencedArea is null || !ServiceAreas.Contains(referencedArea, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                referencedArea.Should().Be(
                    owner,
                    $"{Path.GetFileName(project)} references {Path.GetFileName(reference)}");
            }
        }
    }

    [Fact]
    public void Inner_layers_do_not_reference_outer_layers()
    {
        foreach (var project in ProductionProjects())
        {
            var fileName = Path.GetFileName(project);
            foreach (var reference in ProjectReferences(project))
            {
                var referencedName = Path.GetFileName(reference);
                if (fileName.Contains(".Domain", StringComparison.Ordinal))
                {
                    referencedName.Should().Be("CommerceFlow.BuildingBlocks.csproj");
                }
                else if (fileName.Contains(".Application", StringComparison.Ordinal))
                {
                    ReferencedNameIsAllowed(
                        referencedName,
                        ".Domain.csproj",
                        "CommerceFlow.BuildingBlocks.csproj",
                        "CommerceFlow.Contracts.");
                }
                else if (fileName.Contains(".Infrastructure", StringComparison.Ordinal))
                {
                    ReferencedNameIsAllowed(
                        referencedName,
                        ".Application.csproj",
                        ".Domain.csproj",
                        "CommerceFlow.BuildingBlocks.csproj");
                }
                else if (fileName.EndsWith(".Api.csproj", StringComparison.OrdinalIgnoreCase))
                {
                    ReferencedNameIsAllowed(referencedName, ".Application.csproj", ".Infrastructure.csproj");
                }
            }
        }
    }

    [Fact]
    public void Gateway_does_not_reference_a_domain_assembly()
    {
        var gatewayProjects = ProductionProjects()
            .Where(project => string.Equals(AreaOf(project), "Gateway", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (gatewayProjects.Length == 0)
        {
            Assert.Skip("The gateway project is not part of Milestone 0.");
        }

        foreach (var project in gatewayProjects)
        {
            foreach (var reference in ProjectReferences(project))
            {
                Path.GetFileName(reference).Should().NotContain(
                    ".Domain",
                    $"{Path.GetFileName(project)} must not reference a domain assembly");
            }
        }
    }

    [Fact]
    public void Module_boundaries_hold_when_those_projects_exist()
    {
        AssertDoesNotReference(
            "CommerceFlow.Ordering.Story.csproj",
            "CommerceFlow.Ordering.Orders.Domain.csproj");
        AssertDoesNotReference(
            "CommerceFlow.Ordering.Cart.Domain.csproj",
            "CommerceFlow.Ordering.Orders.Domain.csproj");
        AssertDoesNotReference(
            "CommerceFlow.Fulfilment.Shipments.Domain.csproj",
            "CommerceFlow.Fulfilment.Returns.Domain.csproj");
    }

    private static void AssertDoesNotReference(string projectFileName, string forbiddenFileName)
    {
        var project = ProductionProjects().SingleOrDefault(path =>
            Path.GetFileName(path).Equals(projectFileName, StringComparison.OrdinalIgnoreCase));
        if (project is null)
        {
            return;
        }

        var referencedNames = ProjectReferences(project).Select(Path.GetFileName).ToArray();
        referencedNames.Should().NotContain(forbiddenFileName);
    }

    private static void ReferencedNameIsAllowed(string referencedName, params string[] allowedFragments)
    {
        allowedFragments.Any(fragment => referencedName.Contains(fragment, StringComparison.Ordinal))
            .Should()
            .BeTrue($"{referencedName} is not an allowed reference ({string.Join(", ", allowedFragments)})");
    }

    private static Assembly LoadCopiedAssembly(string projectPath)
    {
        var assemblyName = Path.GetFileNameWithoutExtension(projectPath);
        var dllPath = Path.Combine(AppContext.BaseDirectory, assemblyName + ".dll");
        File.Exists(dllPath).Should().BeTrue($"expected {dllPath} because this suite references the project");
        return Assembly.LoadFrom(dllPath);
    }

    private static bool IsDomainProject(string projectPath) =>
        Path.GetFileName(projectPath).Contains(".Domain", StringComparison.Ordinal);

    private static bool IsForbiddenFramework(string assemblyName) =>
        ForbiddenFrameworkPrefixes.Any(prefix =>
            assemblyName.Equals(prefix, StringComparison.OrdinalIgnoreCase)
            || assemblyName.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> ProductionProjects()
    {
        var src = Path.Combine(RepositoryRoot(), "src");
        return Directory.EnumerateFiles(src, "*.csproj", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
    }

    private static string ArchitectureSuiteProject() =>
        Path.Combine(RepositoryRoot(), "tests", "CommerceFlow.ArchitectureTests", "CommerceFlow.ArchitectureTests.csproj");

    private static string? AreaOf(string projectPath)
    {
        var src = Path.Combine(RepositoryRoot(), "src");
        var relative = Path.GetRelativePath(src, CanonicalPath(projectPath));
        if (relative.StartsWith("..", StringComparison.Ordinal))
        {
            return null;
        }

        var separator = relative.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]);
        return separator < 0 ? relative : relative[..separator];
    }

    private static string SdkOf(string projectPath)
    {
        var document = XDocument.Load(projectPath);
        return document.Root?.Attribute("Sdk")?.Value
            ?? throw new InvalidOperationException($"{projectPath} has no Sdk attribute.");
    }

    private static IReadOnlyList<string> PackageReferences(string projectPath) =>
        Includes(projectPath, "PackageReference");

    private static IReadOnlyList<string> ProjectReferences(string projectPath)
    {
        var directory = Path.GetDirectoryName(projectPath)
            ?? throw new InvalidOperationException($"No directory for {projectPath}.");

        return Includes(projectPath, "ProjectReference")
            .Select(include =>
            {
                include.Should().NotContain("$(", $"{projectPath} uses a relative project reference so this suite can see it");
                return CanonicalPath(Path.Combine(directory, include));
            })
            .ToArray();
    }

    private static IReadOnlyList<string> Includes(string projectPath, string elementName)
    {
        var document = XDocument.Load(projectPath);
        return document
            .Descendants()
            .Where(element => element.Name.LocalName == elementName)
            .Select(element => element.Attribute("Include")?.Value)
            .OfType<string>()
            .ToArray();
    }

    /// <summary>
    /// Resolves a project path from either operating system.
    /// A csproj stores Windows separators. On Linux <c>\</c> is not a directory separator,
    /// so <see cref="Path.GetFullPath(string)"/> would leave <c>..</c> in the path.
    /// </summary>
    private static string CanonicalPath(string path)
    {
        var separatorsNormalized = path.Replace('\\', '/');
        return Path.GetFullPath(separatorsNormalized);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The repository root was not found from the test output directory.");
    }
}
