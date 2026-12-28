using ShikigamiDataAuditor.Audit;
using ShikigamiDataAuditor.Model;

namespace ShikigamiDataAuditorTest.TestCase
{
	[TestClass]
	public class StatScopeMatcher_Test
	{
		[TestMethod]
		public void InitialCriticalDamageIsComparable()
		{
			StatScopeMatcher matcher = new StatScopeMatcher();

			bool actual = matcher.IsOfficialComparableToApp(new OfficialStatChange
			{
				CurrentAppScope = true,
				StatScope = StatScope.INITIAL,
				StatType = StatType.CRITICAL_DAMAGE
			});

			Assert.IsTrue(actual);
		}

		[TestMethod]
		public void InitialSpeedIsNotComparable()
		{
			StatScopeMatcher matcher = new StatScopeMatcher();

			bool actual = matcher.IsOfficialComparableToApp(new OfficialStatChange
			{
				CurrentAppScope = true,
				StatScope = StatScope.INITIAL,
				StatType = StatType.SPEED
			});

			Assert.IsFalse(actual);
		}

		[TestMethod]
		public void AwakenedLevel40IsComparable()
		{
			StatScopeMatcher matcher = new StatScopeMatcher();

			bool actual = matcher.IsReferenceComparableToApp(StatScope.AWAKENED_LEVEL_40, StatType.ATTACK);

			Assert.IsTrue(actual);
		}
	}
}
