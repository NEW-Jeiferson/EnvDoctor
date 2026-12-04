public sealed class CheckTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("envdoctor").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    private sealed class FakeRunner(CommandStatus status, string output = "") : ICommandRunner
    {
        public CommandResult Run(AllowedCommand command) => new(status, output);
    }

    private void Create(string path, string content)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    private IReadOnlyList<Finding> Run(ICheck check)
    {
        var scan = new ProjectScanner(new ConfigFileDetector()).Scan(_root);
        return new RuleEngine([check]).Run(new CheckContext(new PathGuard(_root), scan.Files));
    }

    private static FakeRunner Ok(string output) => new(CommandStatus.Ok, output);

    [Fact]
    public void Reports_sdk_required_by_global_json()
    {
        Create("global.json", """{ "sdk": { "version": "10.0.100" } }""");

        Assert.Equal("NET002", Assert.Single(Run(new ToolVersionChecker(Ok("8.0.404 [x]")))).Id);
        Assert.Empty(Run(new ToolVersionChecker(Ok("10.0.115 [x]"))));
    }

    [Fact]
    public void Reports_target_framework_newer_than_sdk()
    {
        Create("App.csproj", "<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        Assert.Equal("NET003", Assert.Single(Run(new ToolVersionChecker(Ok("8.0.404 [x]")))).Id);
    }

    [Theory]
    [InlineData("10.0.115", "10.0.100", null, true)]
    [InlineData("10.0.200", "10.0.100", null, false)]
    [InlineData("10.0.200", "10.0.100", "latestFeature", true)]
    [InlineData("10.0.101", "10.0.100", "disable", false)]
    [InlineData("11.0.100", "10.0.100", "latestMajor", true)]
    public void Applies_roll_forward(string installed, string wanted, string? policy, bool expected) =>
        Assert.Equal(expected, ToolVersionChecker.Satisfies(Version.Parse(installed), Version.Parse(wanted), policy));

    [Theory]
    [InlineData(">=26", "v24.1.0", "NODE002")]
    [InlineData("^24.0.0", "v24.1.0", null)]
    [InlineData("24.x", "v24.1.0", null)]
    [InlineData(">=18 <21", "v24.1.0", "NODE003")]
    public void Compares_node_engine(string range, string installed, string? expected)
    {
        Create("package.json", $$"""{ "engines": { "node": "{{range}}" } }""");

        Assert.Equal(expected, Run(new ToolVersionChecker(Ok(installed))).SingleOrDefault()?.Id);
    }

    [Fact]
    public void Reports_missing_tool()
    {
        Create("package.json", "{}");

        Assert.Equal("NODE001", Assert.Single(Run(new ToolVersionChecker(new FakeRunner(CommandStatus.NotFound)))).Id);
    }

    [Fact]
    public void Reports_missing_lock_file()
    {
        Create("package.json", """{ "dependencies": { "a": "1.0.0" } }""");

        Assert.Equal("DEP002", Assert.Single(Run(new DependencyValidator())).Id);
    }

    [Fact]
    public void Reports_lock_file_out_of_date()
    {
        Create("package.json", """{ "dependencies": { "a": "2.0.0" } }""");
        Create("package-lock.json", """{ "packages": { "": { "dependencies": { "a": "1.0.0" } } } }""");

        Assert.Equal("DEP004", Assert.Single(Run(new DependencyValidator())).Id);
    }

    [Fact]
    public void Reports_invalid_and_unpinned_files()
    {
        Create("package.json", "{ roto");
        Create("requirements.txt", "flask\nrequests==2.0.0\n# comentario\n");

        Assert.Equal(["DEP001", "DEP005"], Run(new DependencyValidator()).Select(f => f.Id));
    }

    [Fact]
    public void Reviews_dockerfile_and_ignores_build_stages()
    {
        Create("Dockerfile", "FROM node:26 AS build\nFROM build\nFROM nginx:latest\n");

        var finding = Assert.Single(Run(new DockerChecker(Ok("29.0"))));

        Assert.Equal("DOCK004", finding.Id);
        Assert.Contains("nginx:latest", finding.Message);
        Assert.DoesNotContain("build", finding.Message);
    }

    [Fact]
    public void Warns_about_literal_password_without_revealing_it()
    {
        Create("compose.yml", "services:\n  db:\n    environment:\n      POSTGRES_PASSWORD: valor-falso-123\n");

        var finding = Assert.Single(Run(new DockerChecker(Ok("29.0"))));

        Assert.Equal("DOCK005", finding.Id);
        Assert.DoesNotContain("valor-falso-123", finding.ToString());
    }

    [Fact]
    public void Accepts_password_from_variable()
    {
        Create("compose.yml", "      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?Define POSTGRES_PASSWORD}\n");

        Assert.Empty(Run(new DockerChecker(Ok("29.0"))));
    }

    [Fact]
    public void Reports_docker_daemon_not_responding()
    {
        Create("Dockerfile", "FROM nginx:1.29\n");

        Assert.Equal("DOCK002", Assert.Single(Run(new DockerChecker(new FakeRunner(CommandStatus.Failed)))).Id);
    }

    [Fact]
    public void Reads_published_ports()
    {
        const string compose = """
            services:
              web:
                ports:
                  - "127.0.0.1:8080:80"
                  - ${API_PORT:-5080}:8080
                  - "3000"
              db:
                ports:
                - 5432:5432
                environment:
                  - A=1:2
            """;

        Assert.Equal([8080, 5080, 5432], PortChecker.PublishedPorts(compose).Select(p => p));
    }

    [Fact]
    public void Reports_busy_and_repeated_ports()
    {
        Create("compose.yml", "ports:\n  - 8080:80\n  - 8080:81\n");

        var findings = Run(new PortChecker(() => new HashSet<int> { 8080 }));

        Assert.Equal(["PORT001", "PORT002"], findings.Select(f => f.Id));
    }

    [Fact]
    public void Does_not_run_programs_from_the_scanned_folder()
    {
        var name = OperatingSystem.IsWindows() ? "node.exe" : "node";
        Create(name, "");

        Assert.Null(SafeCommandRunner.Resolve("node", _root, _root));
        Assert.Null(SafeCommandRunner.Resolve("node", ".", _root));
    }

    [Fact]
    public void Orders_findings_by_severity()
    {
        var scan = new ScanReport("0.1", "p", DateTimeOffset.UtcNow, [], []);

        var report = ReportBuilder.Build(scan,
            [new Finding("B", Severity.Info, "c", "m"), new Finding("A", Severity.Error, "c", "m")]);

        Assert.Equal(["A", "B"], report.Findings.Select(f => f.Id));
    }
}
