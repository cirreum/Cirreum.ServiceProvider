namespace Cirreum.ServiceProvider.Tests;

using Cirreum.Health;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using OpenTelemetry.Trace;

/// <summary>
/// Unit tests for the service provider registrar's collection-scoped registration
/// guards: duplicate instance keys and duplicate connection strings are rejected
/// within one composition but never across compositions (multiple hosts in one
/// process are isolated), and health checks register per composition rather than
/// once per process.
/// </summary>
public class ServiceProviderRegistrarTests {

	private static readonly IConfiguration EmptyConfiguration =
		new ConfigurationBuilder().Build();

	[Fact]
	public void RegisterInstance_DuplicateKeyInSameCollection_Throws() {
		var services = new ServiceCollection();
		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", "cs-1"), services, EmptyConfiguration);

		var act = () => new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("two", "cs-2"), services, EmptyConfiguration);

		act.Should().Throw<InvalidOperationException>()
			.WithMessage("*alpha*");
	}

	[Fact]
	public void RegisterInstance_SameKeyInFreshCollection_DoesNotThrow() {
		// Two hosts composed in one process must be isolated: the guard is
		// collection-scoped, not process-global.
		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", "cs-1"), new ServiceCollection(), EmptyConfiguration);

		var act = () => new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", "cs-1"), new ServiceCollection(), EmptyConfiguration);

		act.Should().NotThrow();
	}

	[Fact]
	public void RegisterInstance_DuplicateConnectionStringInSameCollection_Throws() {
		var services = new ServiceCollection();
		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", "shared-cs"), services, EmptyConfiguration);

		var act = () => new TestServiceProviderRegistrar()
			.RegisterInstance("beta", CreateInstance("two", "shared-cs"), services, EmptyConfiguration);

		act.Should().Throw<InvalidOperationException>()
			.WithMessage("*connection string*");
	}

	[Fact]
	public void RegisterInstance_SameConnectionStringInFreshCollection_DoesNotThrow() {
		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", "shared-cs"), new ServiceCollection(), EmptyConfiguration);

		var act = () => new TestServiceProviderRegistrar()
			.RegisterInstance("beta", CreateInstance("two", "shared-cs"), new ServiceCollection(), EmptyConfiguration);

		act.Should().NotThrow();
	}

	[Fact]
	public void RegisterInstance_HealthChecksEnabled_RegistersInEveryCollection() {
		// A second host composed in the same process must get its own health-check
		// registration — the dedup is per composition, never silently skipped.
		var first = new ServiceCollection();
		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", "cs-1", healthChecks: true), first, EmptyConfiguration);

		var second = new ServiceCollection();
		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", "cs-1", healthChecks: true), second, EmptyConfiguration);

		HasHealthCheckRegistration(first).Should().BeTrue();
		HasHealthCheckRegistration(second).Should().BeTrue();
	}

	[Fact]
	public void TryAddHealthCheck_DuplicateNameInSameCollection_RegistersOnce() {
		var services = new ServiceCollection();
		var registrar = new TestServiceProviderRegistrar();
		registrar.TryAddHealthCheck(services, CreateHealthCheckRegistration("dup-check"));
		var afterFirst = HealthCheckConfigureDescriptors(services);

		registrar.TryAddHealthCheck(services, CreateHealthCheckRegistration("dup-check"));

		HealthCheckConfigureDescriptors(services).Should().Be(afterFirst);
	}

	[Fact]
	public void RegisterInstance_HealthChecksWithoutOptions_RegistersWithDefaults() {
		var services = new ServiceCollection();
		var settings = CreateInstance("one", "cs-1");
		settings.HealthChecks = true;

		new TestServiceProviderRegistrar().RegisterInstance("alpha", settings, services, EmptyConfiguration);

		var registration = HealthCheckRegistrations(services).Should().ContainSingle().Subject;
		registration.Tags.Should().BeEquivalentTo("none", "testservice");
		registration.FailureStatus.Should().Be(HealthStatus.Unhealthy);
		settings.HealthOptions.Should().NotBeNull();
	}

	[Fact]
	public void RegisterInstance_HealthChecksOff_RegistersNone() {
		var services = new ServiceCollection();
		var settings = CreateInstance("one", "cs-1");
		settings.HealthOptions = new();

		new TestServiceProviderRegistrar().RegisterInstance("alpha", settings, services, EmptyConfiguration);

		HasHealthCheckRegistration(services).Should().BeFalse();
	}

	[Fact]
	public void RegisterInstance_HealthOptions_ReachTheRegistration() {
		var services = new ServiceCollection();
		var settings = CreateInstance("one", "cs-1", healthChecks: true);
		settings.HealthOptions!.IncludeInReadinessCheck = true;
		settings.HealthOptions.FailureStatus = HealthStatus.Degraded;
		settings.HealthOptions.Timeout = TimeSpan.FromSeconds(5);

		new TestServiceProviderRegistrar().RegisterInstance("alpha", settings, services, EmptyConfiguration);

		var registration = HealthCheckRegistrations(services).Should().ContainSingle().Subject;
		registration.Name.Should().Be("cirreum.none.test-service:alpha");
		registration.Tags.Should().Contain(ServiceProviderHealthCheckOptions.ReadinessTag);
		registration.FailureStatus.Should().Be(HealthStatus.Degraded);
		registration.Timeout.Should().Be(TimeSpan.FromSeconds(5));
	}

	[Theory]
	[InlineData("mainDb", "main-db")]
	[InlineData("main-db", "mainDb")]
	public void RegisterInstance_KeysWithTheSameHealthCheckName_EachGetAHealthCheck(string first, string second) {
		var services = new ServiceCollection();
		var registrar = new TestServiceProviderRegistrar();

		registrar.RegisterInstance(first, CreateInstance("one", "cs-1", healthChecks: true), services, EmptyConfiguration);
		registrar.RegisterInstance(second, CreateInstance("two", "cs-2", healthChecks: true), services, EmptyConfiguration);

		HealthCheckRegistrations(services).Select(r => r.Name)
			.Should().Equal("cirreum.none.test-service:main-db", "cirreum.none.test-service:main-db-2");
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void RegisterInstance_BlankConnectionStringEntry_UsesTheInstanceValue(string entry) {
		var settings = CreateInstance("one", "cs-1");

		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", settings, new ServiceCollection(), ConnectionStrings("one", entry));

		settings.ConnectionString.Should().Be("cs-1");
	}

	[Fact]
	public void RegisterInstance_ConnectionStringEntry_WinsOverTheInstanceValue() {
		var settings = CreateInstance("one", "cs-1");

		new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", settings, new ServiceCollection(), ConnectionStrings("one", "from-vault"));

		settings.ConnectionString.Should().Be("from-vault");
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void RegisterInstance_NoConnectionString_NamesTheInstance(string? entry) {
		var act = () => new TestServiceProviderRegistrar()
			.RegisterInstance("alpha", CreateInstance("one", ""), new ServiceCollection(), ConnectionStrings("one", entry));

		act.Should().Throw<InvalidOperationException>().WithMessage("*ConnectionString*alpha*");
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Register_AddsTracingOnlyWhenEnabled(bool tracing) {
		var services = new ServiceCollection();
		var settings = new TestProviderSettings {
			Tracing = tracing,
			Instances = { ["alpha"] = CreateInstance("one", "cs-1") },
		};

		new TestServiceProviderRegistrar().Register(settings, services, EmptyConfiguration);

		services.Any(d => d.ServiceType == typeof(TracerProvider)).Should().Be(tracing);
	}

	[Theory]
	[InlineData("CachedResultTimeout", "300")]
	[InlineData("CachedResultTimeout", "1")]
	[InlineData("Timeout", "5")]
	public void Register_HealthCheckDurationAsPlainNumber_IsRefused(string name, string value) {
		var services = new ServiceCollection();

		var act = () => new TestServiceProviderRegistrar()
			.Register(BindHealthOption(name, value), services, EmptyConfiguration);

		act.Should().Throw<InvalidOperationException>().WithMessage($"*'{name}'*'alpha'*00:01:00*");
		HasHealthCheckRegistration(services).Should().BeFalse();
	}

	[Theory]
	[InlineData("CachedResultTimeout", "0")]
	[InlineData("CachedResultTimeout", null)]
	[InlineData("CachedResultTimeout", "23:59:59")]
	[InlineData("Timeout", "00:00:05")]
	public void Register_HealthCheckDurationUnderADay_IsAccepted(string name, string? value) {
		var services = new ServiceCollection();

		new TestServiceProviderRegistrar().Register(BindHealthOption(name, value), services, EmptyConfiguration);

		HasHealthCheckRegistration(services).Should().BeTrue();
	}

	[Fact]
	public void Register_HealthChecksOff_DurationsAreNotValidated() {
		var act = () => new TestServiceProviderRegistrar()
			.Register(BindHealthOption("Timeout", "5", healthChecks: false), new ServiceCollection(), EmptyConfiguration);

		act.Should().NotThrow();
	}

	private static TestProviderSettings BindHealthOption(string name, string? value, bool healthChecks = true) {
		var configuration = new ConfigurationBuilder().AddInMemoryCollection([
			new("Instances:alpha:Name", "one"),
			new("Instances:alpha:ConnectionString", "cs-1"),
			new("Instances:alpha:HealthChecks", healthChecks.ToString()),
			new($"Instances:alpha:HealthOptions:{name}", value),
		]).Build();
		return configuration.Get<TestProviderSettings>()!;
	}

	private static IConfiguration ConnectionStrings(string name, string? value) {
		var configuration = new ConfigurationManager();
		configuration[$"ConnectionStrings:{name}"] = value;
		return configuration;
	}

	private static ICollection<HealthCheckRegistration> HealthCheckRegistrations(IServiceCollection services) =>
		services.BuildServiceProvider().GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

	private static HealthCheckRegistration CreateHealthCheckRegistration(string name) => new(
		name,
		_ => throw new NotSupportedException("Composition-only test double."),
		failureStatus: null,
		tags: null);

	private static TestInstanceSettings CreateInstance(string name, string connectionString, bool healthChecks = false) => new() {
		Name = name,
		ConnectionString = connectionString,
		HealthChecks = healthChecks,
		HealthOptions = healthChecks ? new ServiceProviderHealthCheckOptions() : null,
	};

	private static bool HasHealthCheckRegistration(IServiceCollection services) =>
		HealthCheckConfigureDescriptors(services) > 0;

	private static int HealthCheckConfigureDescriptors(IServiceCollection services) =>
		services.Count(d => d.ServiceType == typeof(IConfigureOptions<HealthCheckServiceOptions>));

}
