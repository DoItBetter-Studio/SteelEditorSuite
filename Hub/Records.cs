using System.Collections.Generic;

namespace SteelEditorSuite.Hub
{
	public sealed record Config(ProjectSection Project, Dictionary<string, ToolSection> Tools, HubSection Hub, EnvironmentSection Environment, MetadataSection Meta);

	public sealed record ProjectSection(string Name, string Version, string Engine);

	public sealed record ToolSection(string Version, string Repo, string Binary);

	public sealed record HubSection(bool ShowMapper, bool ShowEcho, bool ShowForge, bool ShowPigment, bool ShowAtlas, bool ShowBuild, bool ShowDataPipeline, bool GroupTools, string DefaultView);

	public sealed record EnvironmentSection(bool RequiresWsl, bool RequiresLinuxToolchain, bool RequiresDamascusSdk);

	public sealed record MetadataSection(string Author, string Description);
}
