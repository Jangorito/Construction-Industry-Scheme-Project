namespace CisCompliance.Infrastructure.Rules;


// Summary:
// The settings for where the two rules files are located, filled from the
// Rules section of the appsettings.json file. Read by FileRulesRepository

public sealed class RulesRepositoryOptions
{
    public string RulesMarkdownPath { get; set; } = string.Empty;
    public string RulesIndexPath { get; set; } = string.Empty;
}
