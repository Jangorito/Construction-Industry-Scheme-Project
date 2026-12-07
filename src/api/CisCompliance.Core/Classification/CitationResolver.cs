using CisCompliance.Core.Models;

namespace CisCompliance.Core.Classification;

// Summary:
// CitationResolver is a static class because its pure calculation.
// The calculation it does is: look for each ruleId in the rulesById
//  dictionary, if it's found, return true and populate the RuleCitation 
//  list with the rule's source info, if not found, return false and
//  populate the RuleCitation list with nulls for the source info.

public static class CitationResolver
{
    public static IReadOnlyList<RuleCitation> Resolve(
        IEnumerable<string> ruleIds, IReadOnlyDictionary<string, RuleDefinition> rulesById)
    {
        var citations = new List<RuleCitation>();
        foreach (var ruleId in ruleIds)
        {
            citations.Add(rulesById.TryGetValue(ruleId, out var rule)
                ? new RuleCitation(ruleId, true, rule.SourceName, rule.SourceTitle, rule.SourceUrl, rule.Verified)
                : new RuleCitation(ruleId, false, null, null, null, null));
        }

        return citations;
    }
}
