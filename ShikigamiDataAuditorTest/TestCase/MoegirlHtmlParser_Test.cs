using ShikigamiDataAuditor.External;
using ShikigamiDataAuditor.Model;

namespace ShikigamiDataAuditorTest.TestCase
{
	[TestClass]
	public class MoegirlHtmlParser_Test
	{
		[TestMethod]
		public void ParseStatusTable()
		{
			string html =
				"<table>" +
				"<tr><th>状態</th><th>攻击</th><th>生命</th><th>防御</th><th>速度</th><th>暴击</th></tr>" +
				"<tr><td>40级</td><td>2492</td><td>12532</td><td>538</td><td>115</td><td>8%</td></tr>" +
				"<tr><th>状態</th><th>暴击伤害</th><th>效果命中</th><th>效果抵抗</th></tr>" +
				"<tr><td>觉醒</td><td>150%</td><td>0%</td><td>0%</td></tr>" +
				"</table>";
			MoegirlHtmlParser parser = new MoegirlHtmlParser();

			IReadOnlyList<ShikigamiStatus> actual = parser.Parse(html, "SSR", "不見岳");

			ShikigamiStatus level40 = actual.Single(status => status.StatScope == StatScope.AWAKENED_LEVEL_40);
			ShikigamiStatus awakened = actual.Single(status => status.StatScope == StatScope.AWAKENED);
			Assert.AreEqual(12532, level40.Values[StatType.HP]);
			Assert.AreEqual(8, level40.Values[StatType.CRITICAL_RATE]);
			Assert.AreEqual(150, awakened.Values[StatType.CRITICAL_DAMAGE]);
		}
	}
}
