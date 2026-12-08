// [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// The shipped Field Journal discoveries (Resources/Cases) are the six from the design doc. DiscoveryWatcher
// unlocks them by id, so a missing or renamed id would make a discovery silently impossible to unlock.
public class CaseAssetTests
{
    static readonly string[] DocIds = { "OG01", "OG02", "OG03", "PP01", "PP02", "PP03" };

    [Test]
    public void Cases_AreTheSixDocDiscoveriesWithText()
    {
        var cases = Resources.LoadAll<InvestigationCase>("Cases");
        var ids = new HashSet<string>();
        foreach (var c in cases)
        {
            Assert.IsTrue(ids.Add(c.Key), $"duplicate case id '{c.Key}'");
            Assert.IsFalse(string.IsNullOrWhiteSpace(c.title), $"{c.name} has no title");
            Assert.IsFalse(string.IsNullOrWhiteSpace(c.hint), $"{c.name} has no hint");
            Assert.IsFalse(string.IsNullOrWhiteSpace(c.explanation), $"{c.name} has no explanation");
        }
        CollectionAssert.AreEquivalent(DocIds, ids);
    }
}
// [AI-GENERATED END]
