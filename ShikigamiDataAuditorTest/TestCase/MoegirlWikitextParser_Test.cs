using ShikigamiDataAuditor.External;
using ShikigamiDataAuditor.Model;

namespace ShikigamiDataAuditorTest.TestCase
{
	[TestClass]
	public class MoegirlWikitextParser_Test
	{
		[TestMethod]
		public void ParseAwakenedLevel40Values()
		{
			string wikitext = "觉醒 40级 攻击=2492\n觉醒 40级 暴击伤害=150%";
			MoegirlWikitextParser parser = new MoegirlWikitextParser();

			IReadOnlyList<ShikigamiStatus> actual = parser.Parse(wikitext, "SSR", "不見岳");

			Assert.AreEqual(1, actual.Count);
			Assert.AreEqual(StatScope.AWAKENED_LEVEL_40, actual[0].StatScope);
			Assert.AreEqual(2492, actual[0].Values[StatType.ATTACK]);
			Assert.AreEqual(150, actual[0].Values[StatType.CRITICAL_DAMAGE]);
			Assert.IsFalse(actual[0].Values.ContainsKey(StatType.CRITICAL_RATE));
		}

		[TestMethod]
		public void ParseStatusTable()
		{
			string wikitext =
				"{| class=\"wikitable\"\n" +
				"|-\n! 状態 !! 攻击 !! 生命 !! 防御 !! 速度 !! 暴击\n" +
				"|-\n| 40级 || 2492 || 12532 || 538 || 115 || 8%\n" +
				"|-\n! 状態 !! 暴击伤害 !! 效果命中 !! 效果抵抗\n" +
				"|-\n| 觉醒 || 150% || 0% || 0%\n|}";
			MoegirlWikitextParser parser = new MoegirlWikitextParser();

			IReadOnlyList<ShikigamiStatus> actual = parser.Parse(wikitext, "SSR", "不見岳");

			ShikigamiStatus level40 = actual.Single(status => status.StatScope == StatScope.AWAKENED_LEVEL_40);
			ShikigamiStatus awakened = actual.Single(status => status.StatScope == StatScope.AWAKENED);
			Assert.AreEqual(2492, level40.Values[StatType.ATTACK]);
			Assert.AreEqual(115, level40.Values[StatType.SPEED]);
			Assert.AreEqual(150, awakened.Values[StatType.CRITICAL_DAMAGE]);
		}
	}
}
