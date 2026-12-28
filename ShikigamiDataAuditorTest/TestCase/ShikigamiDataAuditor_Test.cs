using ShikigamiDataAuditor.Audit;
using ShikigamiDataAuditor.External;
using ShikigamiDataAuditor.Model;

namespace ShikigamiDataAuditorTest.TestCase
{
	[TestClass]
	public class ShikigamiDataAuditor_Test
	{
		[TestMethod]
		public async Task OfficialMismatchAndStaleReferenceAreReportedSeparately()
		{
			ShikigamiStatus appStatus = createStatus(130);
			OfficialStatChange officialChange = new OfficialStatChange
			{
				EffectiveDate = DateTime.Today.AddDays(-1),
				Rarity = "SSR",
				ShikigamiName = "不見岳",
				StatScope = StatScope.INITIAL,
				StatType = StatType.CRITICAL_DAMAGE,
				NewValue = 150,
				CurrentAppScope = true,
				SourceUrl = "https://example.invalid/official"
			};
			ExternalNameMapEntry nameMapEntry = new ExternalNameMapEntry
			{
				Rarity = "SSR",
				ShikigamiName = "不見岳",
				PageTitle = "test",
				Enabled = true
			};
			IShikigamiStatusSource source = new FixedStatusSource(createStatus(130));
			global::ShikigamiDataAuditor.Audit.ShikigamiDataAuditor auditor =
				new global::ShikigamiDataAuditor.Audit.ShikigamiDataAuditor(
				new OfficialChangeResolver(), new StatScopeMatcher(), new AuditOutcomeResolver(), source);

			AuditRunResult actual = await auditor.AuditAsync(
				new[] { appStatus }, new[] { officialChange }, new[] { nameMapEntry });

			Assert.IsTrue(actual.Results.Any(result => result.Outcome == AuditOutcome.CONFIRMED_MISMATCH));
			Assert.IsTrue(actual.Results.Any(result => result.Outcome == AuditOutcome.SOURCE_STALE));
		}

		private static ShikigamiStatus createStatus(double criticalDamage)
		{
			return new ShikigamiStatus
			{
				Rarity = "SSR",
				Name = "不見岳",
				StatScope = StatScope.AWAKENED_LEVEL_40,
				Values = new Dictionary<StatType, double>
				{
					{ StatType.CRITICAL_DAMAGE, criticalDamage }
				}
			};
		}

		private class FixedStatusSource : IShikigamiStatusSource
		{
			private readonly ShikigamiStatus mStatus;

			public FixedStatusSource(ShikigamiStatus status)
			{
				mStatus = status;
			}

			public Task<ExternalStatusResult> GetStatusAsync(ExternalNameMapEntry nameMapEntry)
			{
				return Task.FromResult(new ExternalStatusResult
				{
					Statuses = new[] { mStatus },
					FetchedAt = DateTime.UtcNow,
					SourceUrl = "https://example.invalid/reference",
					Succeeded = true
				});
			}
		}
	}
}
