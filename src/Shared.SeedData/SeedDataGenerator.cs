using Shared.SeedData.Models;

namespace Shared.SeedData;

/// <summary>
/// Builds a deterministic, relationally-consistent <see cref="SeedDataSet"/> for a firm flavor.
/// Determinism (fixed RNG seed per firm) makes the data reproducible and testable.
/// Every cross-reference is created by selecting from already-materialized entities,
/// so referential integrity holds by construction.
/// </summary>
public static class SeedDataGenerator
{
    private static readonly string[] FirstNames =
    [
        "James", "Mary", "Robert", "Patricia", "Michael", "Jennifer", "William", "Linda",
        "David", "Elizabeth", "Richard", "Barbara", "Joseph", "Susan", "Thomas", "Jessica",
        "Charles", "Sarah", "Christopher", "Karen", "Daniel", "Nancy", "Matthew", "Lisa",
        "Anthony", "Margaret", "Mark", "Sandra", "Donald", "Ashley", "Steven", "Kimberly",
        "Paul", "Emily", "Andrew", "Donna", "Joshua", "Michelle", "Kenneth", "Carol",
        "Kevin", "Amanda", "Brian", "Dorothy", "George", "Melissa", "Edward", "Deborah",
        "Ronald", "Stephanie", "Timothy", "Rebecca", "Jason", "Sharon", "Jeffrey", "Laura"
    ];

    private static readonly string[] LastNames =
    [
        "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis",
        "Rodriguez", "Martinez", "Hernandez", "Lopez", "Gonzalez", "Wilson", "Anderson", "Thomas",
        "Taylor", "Moore", "Jackson", "Martin", "Lee", "Perez", "Thompson", "White",
        "Harris", "Sanchez", "Clark", "Ramirez", "Lewis", "Robinson", "Walker", "Young",
        "Allen", "King", "Wright", "Scott", "Torres", "Nguyen", "Hill", "Flores",
        "Green", "Adams", "Nelson", "Baker", "Hall", "Rivera", "Campbell", "Mitchell",
        "Carter", "Roberts", "Gomez", "Phillips", "Evans", "Turner", "Diaz", "Parker"
    ];

    private static readonly string[] CompanyRoots =
    [
        "Meridian", "Summit", "Vertex", "Keystone", "Harborview", "Ironwood", "Northstar",
        "Bluepeak", "Cascade", "Pinnacle", "Granite", "Silverline", "Evergreen", "Redwood",
        "Atlas", "Beacon", "Crestline", "Dynamo", "Equinox", "Fairmont"
    ];

    private static readonly string[] CompanySuffixes =
    [
        "Holdings", "Industries", "Partners", "Group", "Capital", "Logistics",
        "Manufacturing", "Technologies", "Pharmaceuticals", "Energy", "Retail Co", "Foods"
    ];

    private static readonly string[] Industries =
    [
        "Manufacturing", "Technology", "Healthcare", "Financial Services", "Energy",
        "Retail", "Real Estate", "Logistics", "Pharmaceuticals", "Media"
    ];

    private const int ClientCount = 12;
    private const int MatterCount = 20;
    private const int WeeksPerMatter = 8;
    private const int TimekeepersPerMatter = 5;

    public static SeedDataSet Generate(FirmType firmType)
    {
        var profile = FirmProfile.For(firmType);
        // Distinct, fixed seed per firm so each flavor is reproducible but different.
        var rng = new Random(firmType == FirmType.Legal ? 1001 : 2002);

        var people = new List<SeedPerson>();
        var groups = new List<SeedPracticeGroup>();

        BuildGroupsAndPeople(profile, rng, people, groups);
        var clients = BuildClients(rng);
        var matters = BuildMatters(profile, rng, people, groups, clients);
        var timeEntries = BuildTimeEntries(profile, rng, people, groups, matters);
        var invoices = BuildInvoices(rng, people, matters, timeEntries);

        return new SeedDataSet
        {
            FirmType = firmType,
            FirmDisplayName = profile.DisplayName,
            EngagementNoun = profile.EngagementNoun,
            People = people,
            PracticeGroups = groups,
            Clients = clients,
            Matters = matters,
            TimeEntries = timeEntries,
            Invoices = invoices
        };
    }

    private static void BuildGroupsAndPeople(
        FirmProfile profile, Random rng, List<SeedPerson> people, List<SeedPracticeGroup> groups)
    {
        var personSeq = 0;
        var usedNames = new HashSet<string>();

        for (var g = 0; g < profile.GroupNames.Count; g++)
        {
            var groupId = $"G{g + 1:00}";
            var memberIds = new List<string>();
            string? groupManagerId = null;
            var partnerIds = new List<string>();

            for (var rankIndex = 0; rankIndex < profile.Titles.Count; rankIndex++)
            {
                var level = profile.Titles[rankIndex];
                var headcount = profile.GroupComposition[rankIndex];

                for (var n = 0; n < headcount; n++)
                {
                    personSeq++;
                    var personId = $"P{personSeq:000}";
                    var (first, last) = UniqueName(rng, usedNames);
                    var email = $"{first.ToLowerInvariant()}.{last.ToLowerInvariant()}{personSeq}@{profile.EmailDomain}";
                    var billRate = RoundTo5(rng.Next((int)level.MinBillRate, (int)level.MaxBillRate + 1));

                    // First partner in a group manages the group; everyone non-partner reports to a partner.
                    string? managerId = level.Rank == 1
                        ? (groupManagerId is null ? null : groupManagerId)
                        : partnerIds.Count > 0 ? partnerIds[rng.Next(partnerIds.Count)] : groupManagerId;

                    people.Add(new SeedPerson
                    {
                        Id = personId,
                        FirstName = first,
                        LastName = last,
                        Email = email,
                        Title = level.Name,
                        TitleRank = level.Rank,
                        PracticeGroupId = groupId,
                        ManagerId = managerId,
                        HourlyBillRate = billRate,
                        AnnualSalary = level.AnnualSalary,
                        Phone = $"555-{rng.Next(100, 1000):000}-{rng.Next(0, 10000):0000}"
                    });

                    memberIds.Add(personId);
                    if (level.Rank == 1)
                    {
                        partnerIds.Add(personId);
                        groupManagerId ??= personId;
                    }
                }
            }

            groups.Add(new SeedPracticeGroup
            {
                Id = groupId,
                Name = profile.GroupNames[g],
                ManagerPersonId = groupManagerId!,
                CostCenterCode = $"CC-{g + 1:000}",
                MemberPersonIds = memberIds
            });
        }
    }

    private static List<SeedClient> BuildClients(Random rng)
    {
        var clients = new List<SeedClient>();
        var usedNames = new HashSet<string>();

        for (var i = 0; i < ClientCount; i++)
        {
            string name;
            do
            {
                var root = CompanyRoots[rng.Next(CompanyRoots.Length)];
                var suffix = CompanySuffixes[rng.Next(CompanySuffixes.Length)];
                name = $"{root} {suffix}";
            }
            while (!usedNames.Add(name));

            var contactFirst = FirstNames[rng.Next(FirstNames.Length)];
            var contactLast = LastNames[rng.Next(LastNames.Length)];
            var slug = name.ToLowerInvariant().Replace(" ", "").Replace("/", "");

            clients.Add(new SeedClient
            {
                Id = $"C{i + 1:000}",
                Name = name,
                Industry = Industries[rng.Next(Industries.Length)],
                PrimaryContactName = $"{contactFirst} {contactLast}",
                PrimaryContactEmail = $"{contactFirst.ToLowerInvariant()}.{contactLast.ToLowerInvariant()}@{slug}.com"
            });
        }

        return clients;
    }

    private static List<SeedMatter> BuildMatters(
        FirmProfile profile, Random rng,
        List<SeedPerson> people, List<SeedPracticeGroup> groups, List<SeedClient> clients)
    {
        var matters = new List<SeedMatter>();
        var statuses = new[] { MatterStatus.Active, MatterStatus.Active, MatterStatus.OnHold, MatterStatus.Closed };

        for (var i = 0; i < MatterCount; i++)
        {
            var group = groups[rng.Next(groups.Count)];
            var client = clients[rng.Next(clients.Count)];

            // Responsible partner must be a partner (rank 1) within the matter's practice group.
            var partners = people.Where(p => p.PracticeGroupId == group.Id && p.IsPartner).ToList();
            var partner = partners[rng.Next(partners.Count)];

            var prefix = profile.MatterPrefixes[rng.Next(profile.MatterPrefixes.Count)];
            var opened = new DateOnly(2025, 1, 1).AddDays(rng.Next(0, 120));

            matters.Add(new SeedMatter
            {
                Id = $"M{i + 1:000}",
                Name = $"{prefix} {client.Name}",
                ClientId = client.Id,
                ResponsiblePartnerPersonId = partner.Id,
                PracticeGroupId = group.Id,
                Status = statuses[rng.Next(statuses.Length)],
                BudgetHours = RoundTo5(rng.Next(120, 600)),
                OpenedDate = opened
            });
        }

        return matters;
    }

    private static List<SeedTimeEntry> BuildTimeEntries(
        FirmProfile profile, Random rng,
        List<SeedPerson> people, List<SeedPracticeGroup> groups, List<SeedMatter> matters)
    {
        var entries = new List<SeedTimeEntry>();
        var seq = 0;

        foreach (var matter in matters)
        {
            var partner = people.First(p => p.Id == matter.ResponsiblePartnerPersonId);
            var groupMembers = people.Where(p => p.PracticeGroupId == matter.PracticeGroupId).ToList();

            // Timekeepers always include the responsible partner, plus a deterministic sample of the group.
            var timekeepers = new List<SeedPerson> { partner };
            var others = groupMembers.Where(p => p.Id != partner.Id).OrderBy(_ => rng.Next()).ToList();
            timekeepers.AddRange(others.Take(Math.Min(TimekeepersPerMatter - 1, others.Count)));

            var startMonday = StartOfWeek(matter.OpenedDate);

            for (var week = 0; week < WeeksPerMatter; week++)
            {
                foreach (var person in timekeepers)
                {
                    // ~75% chance a timekeeper logged time in a given week.
                    if (rng.NextDouble() > 0.75) continue;

                    seq++;
                    var dayOffset = rng.Next(0, 5); // Mon-Fri
                    var date = startMonday.AddDays(week * 7 + dayOffset);
                    var hours = Math.Round((decimal)(rng.Next(10, 81) / 10.0), 1); // 1.0 - 8.0 hrs

                    entries.Add(new SeedTimeEntry
                    {
                        Id = $"T{seq:0000}",
                        PersonId = person.Id,
                        MatterId = matter.Id,
                        Date = date,
                        Hours = hours,
                        BillRate = person.HourlyBillRate,
                        Narrative = profile.Narratives[rng.Next(profile.Narratives.Count)]
                    });
                }
            }
        }

        return entries;
    }

    private static List<SeedInvoice> BuildInvoices(
        Random rng, List<SeedPerson> people, List<SeedMatter> matters, List<SeedTimeEntry> timeEntries)
    {
        var invoices = new List<SeedInvoice>();
        var personById = people.ToDictionary(p => p.Id);
        var seq = 0;
        var statuses = new[] { InvoiceStatus.Paid, InvoiceStatus.Sent, InvoiceStatus.Draft };

        foreach (var matter in matters)
        {
            var matterEntries = timeEntries.Where(t => t.MatterId == matter.Id).ToList();
            if (matterEntries.Count == 0) continue;

            // One invoice per calendar month in which time was logged.
            var byMonth = matterEntries
                .GroupBy(t => new { t.Date.Year, t.Date.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month);

            foreach (var month in byMonth)
            {
                var lines = month
                    .GroupBy(t => t.PersonId)
                    .Select(g =>
                    {
                        var person = personById[g.Key];
                        return new SeedInvoiceLine
                        {
                            PersonId = person.Id,
                            PersonName = person.FullName,
                            Hours = Math.Round(g.Sum(t => t.Hours), 1),
                            Rate = person.HourlyBillRate
                        };
                    })
                    .OrderBy(l => l.PersonId)
                    .ToList();

                seq++;
                var periodStart = new DateOnly(month.Key.Year, month.Key.Month, 1);
                var periodEnd = periodStart.AddMonths(1).AddDays(-1);

                invoices.Add(new SeedInvoice
                {
                    Id = $"INV{seq:000}",
                    ClientId = matter.ClientId,
                    MatterId = matter.Id,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                    Status = statuses[rng.Next(statuses.Length)],
                    Lines = lines
                });
            }
        }

        return invoices;
    }

    private static (string First, string Last) UniqueName(Random rng, HashSet<string> used)
    {
        while (true)
        {
            var first = FirstNames[rng.Next(FirstNames.Length)];
            var last = LastNames[rng.Next(LastNames.Length)];
            if (used.Add($"{first} {last}"))
                return (first, last);
        }
    }

    private static decimal RoundTo5(int value) => Math.Round(value / 5m) * 5m;

    private static DateOnly StartOfWeek(DateOnly date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-diff);
    }
}
