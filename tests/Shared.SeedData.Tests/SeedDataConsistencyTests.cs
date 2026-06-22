using Shared.SeedData;
using Shared.SeedData.Models;

namespace Shared.SeedData.Tests;

/// <summary>
/// Referential-integrity and financial-reconciliation invariants for the generated
/// seed datasets. Every cross-reference must resolve, and aggregated financials must
/// reconcile to their underlying time entries. Runs for both firm flavors.
/// </summary>
public class SeedDataConsistencyTests
{
    public static IEnumerable<object[]> FirmTypes()
    {
        yield return new object[] { FirmType.Legal };
        yield return new object[] { FirmType.Advisory };
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void DataSet_IsNonEmpty(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);

        Assert.NotEmpty(data.People);
        Assert.NotEmpty(data.PracticeGroups);
        Assert.NotEmpty(data.Clients);
        Assert.NotEmpty(data.Matters);
        Assert.NotEmpty(data.TimeEntries);
        Assert.NotEmpty(data.Invoices);
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void AllIds_AreUnique(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);

        AssertUnique(data.People.Select(p => p.Id));
        AssertUnique(data.PracticeGroups.Select(g => g.Id));
        AssertUnique(data.Clients.Select(c => c.Id));
        AssertUnique(data.Matters.Select(m => m.Id));
        AssertUnique(data.TimeEntries.Select(t => t.Id));
        AssertUnique(data.Invoices.Select(i => i.Id));
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void People_ReferenceValidGroupsAndManagers(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);
        var groupIds = data.PracticeGroups.Select(g => g.Id).ToHashSet();
        var personIds = data.People.Select(p => p.Id).ToHashSet();

        foreach (var person in data.People)
        {
            Assert.Contains(person.PracticeGroupId, groupIds);

            if (person.ManagerId is not null)
            {
                Assert.Contains(person.ManagerId, personIds);
                Assert.NotEqual(person.Id, person.ManagerId);
            }
        }
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void PracticeGroups_ReferenceValidManagerAndMembers(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);
        var personsById = data.People.ToDictionary(p => p.Id);

        foreach (var group in data.PracticeGroups)
        {
            Assert.Contains(group.ManagerPersonId, group.MemberPersonIds);
            Assert.True(personsById.ContainsKey(group.ManagerPersonId));

            // The group's manager is a partner (rank 1) with no manager of their own.
            var manager = personsById[group.ManagerPersonId];
            Assert.True(manager.IsPartner);
            Assert.Null(manager.ManagerId);

            foreach (var memberId in group.MemberPersonIds)
            {
                Assert.True(personsById.ContainsKey(memberId));
                Assert.Equal(group.Id, personsById[memberId].PracticeGroupId);
            }
        }
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void Matters_ReferenceValidClientPartnerAndGroup(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);
        var clientIds = data.Clients.Select(c => c.Id).ToHashSet();
        var groupIds = data.PracticeGroups.Select(g => g.Id).ToHashSet();
        var personsById = data.People.ToDictionary(p => p.Id);

        foreach (var matter in data.Matters)
        {
            Assert.Contains(matter.ClientId, clientIds);
            Assert.Contains(matter.PracticeGroupId, groupIds);

            Assert.True(personsById.ContainsKey(matter.ResponsiblePartnerPersonId));
            var partner = personsById[matter.ResponsiblePartnerPersonId];
            Assert.True(partner.IsPartner);
            Assert.Equal(matter.PracticeGroupId, partner.PracticeGroupId);

            Assert.True(matter.BudgetHours > 0);
        }
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void TimeEntries_ReferenceValidPersonAndMatter(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);
        var personIds = data.People.Select(p => p.Id).ToHashSet();
        var mattersById = data.Matters.ToDictionary(m => m.Id);

        foreach (var entry in data.TimeEntries)
        {
            Assert.Contains(entry.PersonId, personIds);
            Assert.True(mattersById.ContainsKey(entry.MatterId));
            Assert.True(entry.Hours > 0);
            Assert.True(entry.BillRate > 0);
            Assert.Equal(Math.Round(entry.Hours * entry.BillRate, 2), entry.Amount);
        }
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void Invoices_ReferenceValidClientMatterAndReconcileToTimeEntries(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);
        var clientIds = data.Clients.Select(c => c.Id).ToHashSet();
        var mattersById = data.Matters.ToDictionary(m => m.Id);
        var personIds = data.People.Select(p => p.Id).ToHashSet();

        foreach (var invoice in data.Invoices)
        {
            Assert.Contains(invoice.ClientId, clientIds);
            Assert.True(mattersById.ContainsKey(invoice.MatterId));

            // Invoice's client must match the matter's client.
            Assert.Equal(mattersById[invoice.MatterId].ClientId, invoice.ClientId);
            Assert.True(invoice.PeriodStart <= invoice.PeriodEnd);
            Assert.NotEmpty(invoice.Lines);

            // Invoice total must equal the sum of its lines.
            var lineSum = Math.Round(invoice.Lines.Sum(l => l.Amount), 2);
            Assert.Equal(lineSum, invoice.Total);

            // Each line must reconcile to the underlying time entries for that
            // person, matter, and billing period.
            foreach (var line in invoice.Lines)
            {
                Assert.Contains(line.PersonId, personIds);

                var matchingEntries = data.TimeEntries.Where(t =>
                    t.PersonId == line.PersonId &&
                    t.MatterId == invoice.MatterId &&
                    t.Date >= invoice.PeriodStart &&
                    t.Date <= invoice.PeriodEnd).ToList();

                Assert.NotEmpty(matchingEntries);
                Assert.Equal(matchingEntries.Sum(t => t.Hours), line.Hours);
                Assert.Equal(Math.Round(matchingEntries.Sum(t => t.Amount), 2), line.Amount);
            }
        }
    }

    [Theory]
    [MemberData(nameof(FirmTypes))]
    public void FirmIdentity_MatchesRequestedFirm(FirmType firm)
    {
        var data = SeedDataProvider.Get(firm);
        Assert.Equal(firm, data.FirmType);
        Assert.False(string.IsNullOrWhiteSpace(data.FirmDisplayName));
        Assert.False(string.IsNullOrWhiteSpace(data.EngagementNoun));
    }

    [Fact]
    public void DifferentFirms_ProduceDistinctData()
    {
        var legal = SeedDataProvider.Get(FirmType.Legal);
        var advisory = SeedDataProvider.Get(FirmType.Advisory);

        Assert.NotEqual(legal.FirmDisplayName, advisory.FirmDisplayName);
        Assert.NotEqual(
            legal.PracticeGroups.Select(g => g.Name).OrderBy(n => n),
            advisory.PracticeGroups.Select(g => g.Name).OrderBy(n => n));
    }

    [Fact]
    public void Get_IsDeterministic_AcrossCalls()
    {
        var first = SeedDataProvider.Get(FirmType.Legal);
        var second = SeedDataProvider.Get(FirmType.Legal);

        Assert.Equal(first.People.Select(p => p.Id), second.People.Select(p => p.Id));
        Assert.Equal(first.Invoices.Sum(i => i.Total), second.Invoices.Sum(i => i.Total));
    }

    private static void AssertUnique<T>(IEnumerable<T> values)
    {
        var list = values.ToList();
        Assert.Equal(list.Count, list.Distinct().Count());
    }
}
